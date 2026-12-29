using System.Collections.Generic;
using NuclearOption.MissionEditorScripts;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Selects the nearest target in one direction on the screen (CORE-32 to CORE-38).</summary>
    internal static class TargetKeys
    {
        private const float SamePlace = 3f;         // Pixels
        private const float OtherSymbols = 100000f; // It puts these symbols after all symbols in the direction.

        private static (ControlBinding Binding, Vector2 Direction)[] keys = new (ControlBinding, Vector2)[0];

        internal static void Set(params (ControlBinding, Vector2)[] bindings) => keys = bindings;

        internal static void Update()
        {
            if (ControlBinding.IsWaiting)
            {
                ControlBinding.WaitForControl();
                return;
            }
            if (!Hud.IsPhysical || GameplayUI.GameIsPaused || DynamicMap.mapMaximized || InputFieldChecker.InsideInputField) return;
            foreach ((ControlBinding binding, Vector2 direction) in keys)
                if (binding.IsPressed) Select(direction);
        }

        internal static void Select(Vector2 direction)
        {
            CombatHUD hud = SceneSingleton<CombatHUD>.i;
            Camera camera = SceneSingleton<CameraStateManager>.i != null ? SceneSingleton<CameraStateManager>.i.mainCamera : null;
            if (camera == null || hud == null || hud.aircraft == null || hud.aircraft.disabled) return;

            List<Unit> targets = hud.aircraft.weaponManager.GetTargetList();
            Vector2 start = StartPoint(camera, targets.Count > 0 ? targets[0] : null);
            Symbol nearest = null;
            float shortest = float.MaxValue;
            foreach (Symbol symbol in SymbolGroups.Shown)
            {
                // The leader has the place of its group.
                if (!symbol.Full || symbol.Selected || symbol.Leader != null || symbol.Mode != FactionMode.Enemy) continue;
                if (!TryGetPoint(camera, symbol, out Vector2 point)) continue;
                Vector2 way = point - start;
                float ahead = Vector2.Dot(way, direction), aside = Mathf.Abs(Vector2.Dot(way, Vector2.Perpendicular(direction)));
                if (ahead < SamePlace) continue;
                float distance = ahead + aside; // A symbol that is exactly in the direction comes before one at the side.
                if (aside > ahead) distance += OtherSymbols; // More than 45 degrees from the direction
                if (distance >= shortest) continue;
                shortest = distance;
                nearest = symbol;
            }
            if (nearest == null) return;

            Symbol next = nearest.IsNextToSelect ? nearest : nearest.NumberCarrier;
            if (!UnitRegistry.TryGetUnit(new PersistentID { Id = next.Id }, out Unit unit) || unit == null || unit.disabled) return;
            TargetLimit.MakeSpace(hud.aircraft.weaponManager);
            hud.SelectUnit(unit);
        }

        private static Vector2 StartPoint(Camera camera, Unit last)
        {
            if (last != null)
                foreach (Symbol symbol in SymbolGroups.Shown)
                    if (symbol.Id == last.persistentID.Id && TryGetPoint(camera, symbol, out Vector2 point)) return point;
            return new Vector2(camera.pixelWidth, camera.pixelHeight) / 2f;
        }

        private static bool TryGetPoint(Camera camera, Symbol symbol, out Vector2 point)
        {
            Vector3 position = camera.WorldToScreenPoint(SymbolLayout.CurrentPositionOf(symbol));
            point = position;
            return position.z > 0f && position.x >= 0f && position.y >= 0f && position.x <= camera.pixelWidth && position.y <= camera.pixelHeight;
        }
    }
}