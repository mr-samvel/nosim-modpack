using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using NOSim.Tools;
using NuclearOption.SavedMission;
using UnityEngine;
using GamePlayer = NuclearOption.Networking.Player;

namespace NOSim.Playground
{
    /// <summary>Puts the player into a small test battle. play.ps1 starts the game with this plugin. It is not part of the mod.</summary>
    [BepInPlugin(Guid, Name, "0.1.0")]
    public class PlaygroundPlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.playground";
        private const float UsualSkill = 1f, UsualBravery = 0.5f; // Of the AI pilots in the missions of the game
        private const string Name = "NOSim Playground";
        private const string ScenarioVariable = "NOSIM_SCENARIO"; // play.ps1 sets it: 1 is the first scenario.
        private const string RouteStart = "Unit Spawn";           // The game gives this name to a route that starts immediately.

        private const KeyCode RestartKey = KeyCode.F5, NextKey = KeyCode.F6, PanelKey = KeyCode.F7;
        private const float DatalinkInterval = 1f, LostAfter = 5f;
        private const float RouteLength = 2500f;
        private const float HiddenWidth = 40f; // Meters to each side of a hidden place

        private readonly List<Unit> tracked = new List<Unit>(), trackedAtStart = new List<Unit>();
        private int index;
        private int unitNumber;
        private bool showPanel = true, restarting;
        private float startTime, nextDatalink;
        private GamePlayer preparedFor;
        private FactionHQ friends, enemies;
        private Vector3 center, forward, right;
        private GUIStyle style;

        public static Aircraft PlayerAircraft { get; private set; }
        public static int Count => Scenario.All.Length;

        /// <summary>A battle that is not in the list. The recorder of the clips uses it.</summary>
        internal static Scenario Replacement { get; set; }

        private Scenario Current => Replacement ?? Scenario.All[index];

        private void Awake()
        {
            if (!int.TryParse(Environment.GetEnvironmentVariable(ScenarioVariable), out int number))
            {
                enabled = false; // Somebody installed this file in the usual game. It must do nothing there.
                return;
            }
            index = Mathf.Clamp(number - 1, 0, Scenario.All.Length - 1);
        }

        private void Update()
        {
            if (GameManager.gameState != GameState.SinglePlayer || !MissionManager.IsRunning) return;
            if (!GameManager.GetLocalPlayer(out GamePlayer player)) return;

            // A restart makes a new player object. This also applies to a restart from the menu of the game.
            if (player != preparedFor)
            {
                preparedFor = player;
                restarting = false;
                Prepare(player);
                return;
            }
            if (Input.GetKeyDown(PanelKey)) showPanel = !showPanel;
            if (Input.GetKeyDown(RestartKey)) Restart();
            else if (Input.GetKeyDown(NextKey)) StartNext();
            UpdateDatalink();
        }

        public void StartNext()
        {
            index = (index + 1) % Scenario.All.Length;
            Restart();
        }

        private void Restart()
        {
            if (restarting) return;
            restarting = true;
            MissionManager.RestartMission();
        }

        // ---- Preparation ----

        private void Prepare(GamePlayer player)
        {
            tracked.Clear();
            trackedAtStart.Clear();
            startTime = Time.timeSinceLevelLoad;
            // The game loads its default mission under a name that it cannot find again for a restart.
            MissionManager.CurrentMission.LoadKey = MissionGroup.Default.First();
            nextDatalink = 0f;
            FactionHQ[] sides = FactionRegistry.GetAllHQs().ToArray();
            friends = sides[0];
            enemies = sides[1];
            Scenario scenario = Current;
            FindArea(scenario.Player);

            // If the player has an aircraft in the first second, the game does not show its menus.
            player.SetFaction(friends, true);
            SpawnPlane(player, scenario.Player);
            NetworkSceneSingleton<Spawner>.i.RpcOnGivenAircraftControl(player.Owner);

            foreach (Group group in scenario.Groups) SpawnGroup(group);
            foreach (Plane plane in scenario.Others) SpawnPlane(null, plane);
            Logger.LogInfo($"Scenario {index + 1} '{scenario.Title}': {tracked.Count + trackedAtStart.Count} enemy units");
        }

        /// <summary>Finds an airbase and a direction with a clear view from the start position to the targets.</summary>
        private void FindArea(Plane plane)
        {
            int best = -1;
            foreach (Airbase airbase in FactionRegistry.airbaseLookup.Values)
            {
                if (airbase == null || airbase.center == null) continue;
                Vector3 middle = airbase.center.position;
                for (float bearing = 0f; bearing < 360f; bearing += 15f)
                {
                    Vector3 direction = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
                    int clear = 0;
                    for (float part = 1f; part > 0.2f; part -= 0.2f)
                    {
                        Vector3 eye = middle - direction * plane.Distance * part;
                        eye.y = Mathf.Max(Land.GroundAt(eye).y, middle.y) + plane.Height * Mathf.Max(part, 0.5f);
                        if (!Physics.Linecast(eye, middle + Vector3.up * 5f, PhysicsLayers.StaticsMask)) clear++;
                    }
                    if (clear <= best) continue;
                    best = clear;
                    center = middle;
                    forward = direction;
                }
            }
            right = Vector3.Cross(Vector3.up, forward);
        }

        /// <summary>A flat place on land near the targets that the player cannot see from the start position and from half the distance.</summary>
        private bool FindHiddenPlace(Plane plane, out Vector3 place)
        {
            Vector3 start = center - forward * plane.Distance, middle = center - forward * plane.Distance / 2f;
            start.y = Mathf.Max(Land.GroundAt(start).y, center.y) + plane.Height;
            middle.y = Mathf.Max(Land.GroundAt(middle).y, center.y) + plane.Height;
            for (float distance = 1500f; distance <= 8000f; distance += 250f)
                for (float angle = 0f; angle < 360f; angle += 10f)
                {
                    Vector3 point = center + Quaternion.Euler(0f, angle, 0f) * forward * distance;
                    if (!Land.TryFlatPlace(point, out place)) continue;
                    if (new[] { -HiddenWidth, 0f, HiddenWidth }.All(side => IsHidden(start, middle, point + right * side))) return true;
                }
            place = default;
            return false;
        }

        private static bool IsHidden(Vector3 start, Vector3 middle, Vector3 point)
        {
            Vector3 target = Land.GroundAt(point) + Vector3.up * 6f;
            return Physics.Linecast(start, target, PhysicsLayers.StaticsMask) && Physics.Linecast(middle, target, PhysicsLayers.StaticsMask);
        }

        // ---- Units ----

        private void SpawnGroup(Group group)
        {
            Vector3 origin = center + forward * group.Forward + right * group.Right;
            if (group.Place == Place.BehindHill && !FindHiddenPlace(Current.Player, out origin))
            {
                Logger.LogWarning($"No hidden place for {group.Unit}.");
                return;
            }
            UnitDefinition definition = Armory.FindSurfaceUnit(group.Unit);
            int columns = group.InRow ? 1 : Mathf.CeilToInt(Mathf.Sqrt(group.Count));
            for (int i = 0; i < group.Count; i++)
            {
                Vector3 offset = right * ((i % columns - (columns - 1) / 2f) * group.Spacing) + forward * (i / columns * group.Spacing);
                Unit unit = SpawnUnit(definition, group.Place == Place.BehindHill ? Land.GroundAt(origin + offset) : Land.FlatPlaceNear(origin + offset), group);
                if (group.Owner != Side.Friend) (group.Knowledge == Knowledge.Lost ? trackedAtStart : tracked).Add(unit);
            }
        }

        private Unit SpawnUnit(UnitDefinition definition, Vector3 position, Group group)
        {
            Spawner spawner = NetworkSceneSingleton<Spawner>.i;
            FactionHQ side = group.Owner == Side.Friend ? friends : group.Owner == Side.Enemy ? enemies : null;
            Quaternion rotation = Quaternion.LookRotation(group.Owner == Side.Friend ? forward : -forward);
            string id = NewId();
            if (definition is BuildingDefinition)
                return spawner.SpawnBuilding(definition.unitPrefab, position.ToGlobalPosition(), rotation, side, null, id, false, null);

            GroundVehicle vehicle = spawner.SpawnVehicle(definition.unitPrefab, (position + Vector3.up).ToGlobalPosition(), rotation, Vector3.zero, side, id, 0.7f, !group.Moves, null);
            if (group.Moves)
            {
                Vector3 end = Land.GroundAt(position + forward * RouteLength);
                vehicle.GetMissionWaypoints(new SavedVehicle { waypoints = new List<VehicleWaypoint> { new VehicleWaypoint { position = end.ToGlobalPosition(), objective = RouteStart } } });
            }
            return vehicle;
        }

        private void SpawnPlane(GamePlayer player, Plane plane)
        {
            AircraftDefinition definition = Armory.FindPlane(plane.Type);

            Vector3 position = center - forward * plane.Distance + right * plane.Side;
            position.y = Mathf.Max(Land.GroundAt(position).y, center.y) + plane.Height;
            Vector3 heading = plane.Enemy ? -forward : forward;
            Aircraft aircraft = NetworkSceneSingleton<Spawner>.i.SpawnAircraft(player, definition.unitPrefab, plane.Mixed ? Armory.LoadMixed(definition, plane.Weapons) : Armory.Load(definition, plane.Weapons), 0.8f, default, position.ToGlobalPosition(),
                Quaternion.LookRotation(heading), heading * plane.Speed, null, plane.Enemy ? enemies : friends, NewId(), UsualSkill, UsualBravery);
            if (player != null) PlayerAircraft = aircraft;
            if (plane.Enemy) tracked.Add(aircraft);
            StartCoroutine(MakeReady(aircraft, plane));
        }

        /// <summary>The game extends the landing gear of a new aircraft. The weapons are then on safe. It also selects the gun.</summary>
        private static IEnumerator MakeReady(Aircraft aircraft, Plane plane)
        {
            if (aircraft == PlayerAircraft)
            {
                yield return new WaitForSeconds(0.3f);
                Armory.SelectWeapon(aircraft, plane.MainWeapon);
            }
            for (int i = 0; i < 20 && aircraft != null && !aircraft.disabled; i++)
            {
                yield return new WaitForSeconds(0.3f);
                if (aircraft == null || !aircraft.gearDeployed) continue;
                Armory.RetractGear(aircraft);
                if (aircraft == PlayerAircraft) yield break; // After this, the gear is the job of the player.
            }
        }

        private string NewId() => $"{Name} {++unitNumber}";

        /// <summary>Does the work of scouts: your faction knows the positions of the enemy units.</summary>
        private void UpdateDatalink()
        {
            if (Time.timeSinceLevelLoad < nextDatalink) return;
            nextDatalink = Time.timeSinceLevelLoad + DatalinkInterval;
            Report(tracked);
            if (Time.timeSinceLevelLoad - startTime < LostAfter) Report(trackedAtStart);
        }

        private void Report(List<Unit> units)
        {
            foreach (Unit unit in units)
                if (unit != null && !unit.disabled) friends.RpcUpdateTrackingInfo(unit.persistentID);
        }

        // ---- Text on the screen ----

        private void OnGUI()
        {
            if (!showPanel || preparedFor == null || restarting || GameplayUI.GameIsPaused) return;
            if (style == null) style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, wordWrap = true, richText = true };
            float unit = Screen.height / 1080f;
            style.fontSize = Mathf.RoundToInt(15f * unit);
            style.padding = new RectOffset(10, 10, 8, 8);
            string text = $"<b>{index + 1}/{Scenario.All.Length}  {Current.Title}</b>\n"
                + string.Join("\n", Current.Steps.Select((step, i) => $"{i + 1}. {step}"))
                + $"\n<b>{RestartKey}</b> restart   <b>{NextKey}</b> next scenario   <b>{PanelKey}</b> hide or show this text";
            GUIContent content = new GUIContent(text);
            float width = 400f * unit;
            GUI.Box(new Rect(16f * unit, 60f * unit, width, style.CalcHeight(content, width)), content, style);
        }
    }
}
