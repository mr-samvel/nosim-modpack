using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Selects the symbol of each unit on the 3D HUD (core.md, section 4).</summary>
    internal static class Symbols
    {
        private const float Hysteresis = 1.05f; // It prevents a symbol that changes again and again at the limit.
        private const float MadeForAir = 0.5f;
        private const float DecisionInterval = 0.2f;
        private const uint Moments = 64;
        private const float OutOfReachAlpha = 0.4f;

        private static readonly Dictionary<UnitDefinition, TypeMark> marks = new Dictionary<UnitDefinition, TypeMark>();
        private static readonly Dictionary<WeaponInfo, bool> structureWeapons = new Dictionary<WeaponInfo, bool>();
        private static readonly Dictionary<uint, Symbol> symbols = new Dictionary<uint, Symbol>();

        private static int frame = -1;
        private static float now;
        private static int version; // A new version makes all decisions invalid.
        private static bool active, locked;
        private static Unit lockTarget;
        private static Aircraft player;
        private static SimAircraft sim;
        private static WeaponStation station;
        private static WeaponRules rules;
        private static SightArea? sight;
        private static GlobalPosition playerPosition;
        private static float attackDistance;
        private static bool attacksStructures;

        /// <summary>True if our symbols replace the icons of the game in this frame.</summary>
        internal static bool Active
        {
            get
            {
                if (frame != Time.frameCount) StartFrame();
                return active;
            }
        }

        /// <summary>CORE-10 and CORE-26: the units that the pilot can select from the HUD.</summary>
        internal static bool CanSelect(Unit unit, bool allOfGroup) =>
            unit != null && symbols.TryGetValue(unit.persistentID.Id, out Symbol symbol) && symbol.Full && (allOfGroup || symbol.IsNextToSelect);

        internal static Aircraft Player => player;

        internal static bool TryGet(Unit unit, out Symbol symbol) => symbols.TryGetValue(unit.persistentID.Id, out symbol);

        private static TypeMark MarkOf(Unit unit)
        {
            UnitDefinition definition = unit.definition;
            if (definition == null) return TypeMark.None;
            if (marks.TryGetValue(definition, out TypeMark mark)) return mark;
            bool madeForAir = definition.roleIdentity.antiAir >= MadeForAir;
            if (unit is Aircraft) mark = TypeMark.Aircraft;
            else if (unit is Ship) mark = TypeMark.Ship;
            else if (definition is VehicleDefinition vehicle)
            {
                switch (vehicle.vehicleType)
                {
                    case VehicleType.AAA:
                    case VehicleType.IR_SAM:
                    case VehicleType.R_SAM: mark = TypeMark.AirDefense; break;
                    case VehicleType.RDR: mark = TypeMark.Radar; break;
                    case VehicleType.UGV: mark = madeForAir ? TypeMark.AirDefense : TypeMark.None; break;
                }
            }
            else if (definition is BuildingDefinition building)
            {
                if (building.buildingType == BuildingType.RDR) mark = TypeMark.Radar;
                else if (building.buildingType == BuildingType.DEF) mark = madeForAir ? TypeMark.AirDefense : TypeMark.None;
                else mark = Blast.TypeOf(unit) == BlastTarget.HardStructure ? TypeMark.HardStructure : TypeMark.Structure;
            }
            marks[definition] = mark;
            return mark;
        }

        /// <summary>Buildings without a symbol: all, except radars and emplacements.</summary>
        private static bool IsPlainBuilding(Unit unit)
        {
            if (unit is Scenery) return true;
            return unit is Building && !UnitTypes.IsEmplacementOrRadar(unit);
        }

        private static void StartFrame()
        {
            frame = Time.frameCount;
            now = Time.unscaledTime;
            CombatHUD hud = SceneSingleton<CombatHUD>.i;
            Aircraft aircraft = hud != null ? hud.aircraft : null;
            active = aircraft != null && aircraft.NetworkHQ != null && aircraft.weaponManager != null && SymbolImages.Available;
            if (!active) return;

            if (aircraft != player)
            {
                player = aircraft;
                sim = SimAircraft.Get(player);
                symbols.Clear();
            }
            WeaponStation current = player.weaponManager.currentWeaponStation;
            if (current != station || sim.Locked != locked || !ReferenceEquals(sim.LockTarget, lockTarget))
            {
                station = current;
                locked = sim.Locked;
                lockTarget = sim.LockTarget;
                version++;
                SymbolGroups.Invalidate();
            }
            rules = Weapons.Get(station);
            sight = rules?.VisibleSight?.Area;
            SymbolGroups.StartFrame(now, sight);
            playerPosition = player.GlobalPosition();
            attacksStructures = AttacksStructures(station);
            float range = station != null && station.WeaponInfo != null ? station.WeaponInfo.targetRequirements.maxRange : 0f;
            attackDistance = Mathf.Clamp(range * CorePlugin.AttackFactor.Value, CorePlugin.AttackMin.Value * Units.MetersPerKilometer, CorePlugin.AttackMax.Value * Units.MetersPerKilometer);
        }

        internal static void Apply(ref PhysicalHUDMarkerManager.MarkerInput marker, Unit unit, bool observed, in GlobalPosition knownPos, FactionMode mode)
        {
            if (!Active) return;
            if (marker.isFlashing == 1 && unit is Missile) return; // An incoming missile keeps the warning icon of the game.

            bool selected = marker.isSelected == 1;
            if (!symbols.TryGetValue(marker.persistentId, out Symbol symbol)) symbols[marker.persistentId] = symbol = new Symbol { Id = marker.persistentId };
            if (now >= symbol.Until || symbol.Version != version || symbol.Selected != selected || symbol.Observed != observed || symbol.Mode != mode)
            {
                if (symbol.Selected != selected) SymbolGroups.Invalidate();
                symbol.Until = NextDecision(marker.persistentId);
                symbol.Version = version;
                symbol.Selected = selected;
                symbol.Observed = observed;
                symbol.Mode = mode;
                symbol.Hidden = symbol.KeepBright = false;
                Decide(symbol, unit, knownPos);
            }
            if (selected)
            {
                symbol.LastSelected = now;
                symbol.StopMove(); // CORE-28
            }

            if (symbol.Hidden)
            {
                marker.drawState = 0;
                return;
            }
            if (!symbol.InCorrectGroup) symbol.LeaveGroup();
            SymbolGroups.Note(symbol, marker.worldPos);

            // The game makes a marker dim 4 seconds after the last detection. We make it dim only for an old position.
            if (symbol.KeepBright) marker.color.w = Mathf.Min(marker.color.w * 2f, 1f);
            marker.iconIndex = symbol.FilledSlice != 0 && sight.HasValue && sight.Value.IsInImpactArea(unit, knownPos.ToLocalPosition()) ? symbol.FilledSlice : symbol.Slice;
            if (selected && rules != null && rules.VisibleSight?.IsOutOfReach(unit) == true) marker.color.w *= OutOfReachAlpha;
            marker.isMinimized = 1; // The game then uses the size in pixels, with no change for distance.
            marker.baseIconSize = symbol.Size;

            Symbol leader = symbol.Leader;
            if (leader == null || selected)
            {
                if (symbol.Full && !selected) marker.worldPos = SymbolLayout.PositionOf(symbol);
                return;
            }
            if (leader.NumberCarrier != symbol || leader.NumberSlice == 0)
            {
                marker.drawState = 0;
                return;
            }
            marker.worldPos = SymbolLayout.NumberPositionOf(leader);
            marker.iconIndex = leader.NumberSlice;
            marker.baseIconSize = SymbolImages.NumberImage;
        }

        /// <summary>Only weapons with much explosive are for structures. With the others, the symbols are only clutter.</summary>
        private static bool AttacksStructures(WeaponStation weapon)
        {
            WeaponInfo info = weapon?.WeaponInfo;
            if (info == null || info.effectiveness.antiSurface <= 0f) return false;
            if (structureWeapons.TryGetValue(info, out bool result)) return result;
            result = info.weaponPrefab != null && info.weaponPrefab.TryGetComponent(out Missile missile) && missile.GetYield() >= CorePlugin.StructureYield.Value;
            return structureWeapons[info] = result;
        }

        /// <summary>Each unit has its own moment in the interval. Thus the decisions do not all occur in the same frame, also after a new version.</summary>
        private static float NextDecision(uint id)
        {
            float offset = DecisionInterval * (id % Moments) / Moments;
            return (Mathf.Floor((now - offset) / DecisionInterval) + 1f) * DecisionInterval + offset;
        }

        private static void Decide(Symbol symbol, Unit unit, GlobalPosition knownPos)
        {
            bool selected = symbol.Selected;
            float distance = FastMath.Distance(knownPos, playerPosition);
            bool friend = symbol.Mode == FactionMode.Friendly;
            // The pilot can attack a neutral unit. If it is selected, it has the same symbols as an enemy unit.
            if (friend || (symbol.Mode != FactionMode.Enemy && !selected))
            {
                if (selected) Set(symbol, Body.SelectedDatalink, TypeMark.None, CorePlugin.WidthSelected.Value);
                else if (friend && unit is Aircraft && distance < CorePlugin.FriendlyAircraft.Value * Units.MetersPerKilometer)
                    Set(symbol, Body.FriendlyAircraft, TypeMark.None, CorePlugin.WidthOwn.Value);
                else if (!friend && IsPlainBuilding(unit)) Hide(symbol);
                else if (unit is Missile) Set(symbol, Body.Missile, TypeMark.None, CorePlugin.WidthMissile.Value);
                else if (friend) Set(symbol, Body.Friend, MarkOf(unit), CorePlugin.WidthFriend.Value);
                else Set(symbol, Body.Small, MarkOf(unit), CorePlugin.WidthSmall.Value);
                return;
            }
            bool structure = IsPlainBuilding(unit), attackable = false;
            if (structure && !selected)
            {
                // CORE-47 and CORE-48
                if (!attacksStructures || unit is Scenery || distance >= attackDistance * (symbol.Hidden ? 1f : Hysteresis))
                {
                    Hide(symbol);
                    return;
                }
                attackable = station.WeaponInfo.armorTierEffectiveness >= unit.definition.armorTier;
            }

            SensorState state = Sensors.GetState(player, unit, symbol.Observed);
            TypeMark mark = MarkOf(unit);
            bool own = state == SensorState.Own || state == SensorState.OwnOld;
            bool old = state == SensorState.OwnOld || state == SensorState.DatalinkOld;
            symbol.KeepBright = !selected && !symbol.Observed && !old;

            bool full = selected || (structure ? attackable : IsFull(unit, distance, state, symbol.Full));
            if (full && symbol.NearSight)
            {
                Set(symbol, own ? (old ? Body.OwnOld : Body.Own) : (old ? Body.DatalinkOld : Body.Datalink), mark, CorePlugin.WidthNearSight.Value);
                if (station.WeaponInfo.armorTierEffectiveness >= unit.definition.armorTier)
                    symbol.FilledSlice = SymbolImages.Slice(own ? Body.FilledOwn : Body.FilledDatalink, mark);
            }
            else if (selected)
            {
                Body body = locked && lockTarget == unit ? Body.Lock
                    : own ? (old ? Body.SelectedOwnOld : Body.SelectedOwn)
                    : (old ? Body.SelectedDatalinkOld : Body.SelectedDatalink);
                Set(symbol, body, mark, CorePlugin.WidthSelected.Value);
            }
            else if (full)
            {
                Body body = own ? (old ? Body.OwnOld : Body.Own) : (old ? Body.DatalinkOld : Body.Datalink);
                Set(symbol, body, mark, own ? CorePlugin.WidthOwn.Value : CorePlugin.WidthDatalink.Value);
            }
            else if (unit is Missile) Set(symbol, Body.Missile, TypeMark.None, CorePlugin.WidthMissile.Value);
            else Set(symbol, Body.Small, mark, CorePlugin.WidthSmall.Value);
        }

        private static bool IsFull(Unit unit, float distance, SensorState state, bool wasFull)
        {
            if (unit is Missile || unit is PilotDismounted) return false;
            float margin = wasFull ? Hysteresis : 1f;
            // It can almost reach you.
            if (distance < unit.GetMaxRangeAntiAir() * CorePlugin.ThreatFactor.Value * margin) return true;
            HUDOptions options = SceneSingleton<HUDOptions>.i;
            if (options != null && options.CheckMaximizeIcon(unit) <= 0f) return false;
            if (unit is Aircraft && state == SensorState.Own) return true;
            // Your weapon can almost reach it.
            return distance < attackDistance * margin && station != null && station.WeaponInfo != null && !station.Cargo
                && station.CalcOpportunityThreat(unit.definition, player).opportunity > 0f;
        }

        private static void Hide(Symbol symbol)
        {
            symbol.Hidden = true;
            symbol.Full = false;
        }

        private static void Set(Symbol symbol, Body body, TypeMark mark, float width)
        {
            symbol.Body = body;
            symbol.Mark = mark;
            symbol.Full = !SymbolImages.IsSmall(body);
            symbol.Slice = SymbolImages.Slice(body, mark);
            symbol.FilledSlice = 0;
            symbol.Width = width;
            symbol.Size = width * (symbol.Full ? SymbolImages.FullScale : SymbolImages.SmallScale);
        }
    }
    [HarmonyPatch(typeof(PhysicalHUDMarkerManager), GameMembers.SetupMarkerForUnit)]
    internal static class ReplaceMarkers
    {
        private static void Postfix(ref PhysicalHUDMarkerManager.MarkerInput __result, Unit unit, bool observed, GlobalPosition knownPos, FactionMode mode) =>
            Symbols.Apply(ref __result, unit, observed, knownPos, mode);
    }

    /// <summary>The game examines the size and the image of its own icon for each unit. We replace that icon, so we do not do this work.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMarkerManager), GameMembers.EvaluateMinimized)]
    internal static class SkipIconChoice
    {
        private static bool Prefix(bool flashing, ref bool __result)
        {
            if (flashing || !Symbols.Active) return true;
            SkipIconImage.Skip = true;
            __result = true;
            return false;
        }
    }

    /// <summary>The game finds the image immediately after it examined the size.</summary>
    [HarmonyPatch(typeof(PhysicalHUDMarkerAtlas), nameof(PhysicalHUDMarkerAtlas.GetSliceIndex))]
    internal static class SkipIconImage
    {
        internal static bool Skip;

        private static bool Prefix(ref int __result)
        {
            if (!Skip) return true;
            Skip = false;
            __result = 0; // Symbols.Apply sets the correct image.
            return false;
        }
    }
}
