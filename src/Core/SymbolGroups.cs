using System.Collections.Generic;
using NuclearOption.PhysicalHUD;
using Unity.Collections;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Merges the same symbols that are on top of each other on the screen (core.md, "Groups").</summary>
    internal static class SymbolGroups
    {
        private const float Interval = 0.2f;
        private const float SideDistance = 1.7f, UpDistance = 1.3f; // Symbol widths
        private const float Stay = 1.25f;
        private const float OpenSize = 1.6f; // The larger area near the sight. It also prevents that a group divides and comes back again and again.
        private const float HalfScreen = 540f; // The sizes are for a 1080p screen.
        private const int SymbolsPerFrame = 100;

        private static List<Symbol> shown = new List<Symbol>(256), examined = new List<Symbol>(256);
        private static readonly Dictionary<int, List<Symbol>> sameSymbols = new Dictionary<int, List<Symbol>>();
        private static readonly Queue<List<Symbol>> toGroup = new Queue<List<Symbol>>();
        private static readonly Dictionary<int, List<Symbol>> leaders = new Dictionary<int, List<Symbol>>();
        private static float next;
        private static bool invalid, openNearSight;
        private static int markersOfGame = -1;

        internal static int Frame { get; private set; }

        /// <summary>The symbols of the last frame.</summary>
        internal static IReadOnlyList<Symbol> Shown => shown;

        /// <summary>Makes the groups again in the next frame.</summary>
        internal static void Invalidate() => invalid = true;

        /// <summary>The HUD shows this symbol in this frame.</summary>
        internal static void Note(Symbol symbol, Vector3 position)
        {
            symbol.Position = position;
            symbol.Frame = Frame;
            shown.Add(symbol);
        }

        /// <summary>
        /// Uses the symbols of the last frame. Thus it knows all of them before the HUD makes the first marker.
        /// The work has three parts: the positions, the groups and the layout. Each frame does a small quantity of it.
        /// </summary>
        internal static void StartFrame(float now, SightArea? sight)
        {
            Frame = Time.frameCount;
            Camera camera = SceneSingleton<CameraStateManager>.i != null ? SceneSingleton<CameraStateManager>.i.mainCamera : null;
            if (camera != null)
            {
                float up = HalfScreen / PhysicalHUDScaling.UnitIconFactor, side = up * camera.aspect;
                SymbolLayout.StartFrame(camera, side, up);
                bool busy = toGroup.Count > 0 || SymbolLayout.Busy;
                if (invalid || (!busy && now >= next))
                {
                    invalid = false;
                    next = now + Interval;
                    FindUnitsNearSight(sight);
                    FindPositions(camera.projectionMatrix * camera.worldToCameraMatrix, side, up);
                }
                else if (toGroup.Count > 0) MakeGroups();
                else SymbolLayout.Continue();
            }
            shown.Clear();
        }

        /// <summary>CORE-39. The first unit near the sight opens a larger area. Thus the units of a group divide at the same time.</summary>
        private static void FindUnitsNearSight(SightArea? sight)
        {
            float size = openNearSight ? OpenSize : 1f;
            openNearSight = false;
            if (sight.HasValue)
                foreach (Symbol symbol in shown)
                    if (CanDivide(symbol) && sight.Value.IsNear(symbol.Position, size))
                    {
                        openNearSight = true;
                        break;
                    }
            foreach (Symbol symbol in shown)
            {
                bool near = openNearSight && CanDivide(symbol) && sight.Value.IsNear(symbol.Position, OpenSize);
                if (near == symbol.NearSight) continue;
                symbol.NearSight = near;
                symbol.Until = Symbol.Never; // The size changes.
            }
        }

        private static bool CanDivide(Symbol symbol) => symbol.Full && symbol.Mode != FactionMode.Friendly;
        private static void FindPositions(Matrix4x4 view, float side, float up)
        {
            (shown, examined) = (examined, shown);
            foreach (List<Symbol> list in leaders.Values) list.Clear();
            foreach (List<Symbol> list in sameSymbols.Values) list.Clear();
            toGroup.Clear();
            SymbolLayout.Stop();
            bool merge = CorePlugin.MergeSymbols.Value;
            foreach (Symbol symbol in examined)
            {
                if (symbol.Selected || symbol.Hidden || symbol.NearSight || symbol.Lased || !merge) symbol.LeaveGroup();
                else Same(sameSymbols, symbol.Key).Add(symbol);
                Vector3 p = symbol.Position;
                float depth = view.m30 * p.x + view.m31 * p.y + view.m32 * p.z + view.m33;
                symbol.X = (view.m00 * p.x + view.m01 * p.y + view.m02 * p.z + view.m03) / depth * side;
                symbol.Y = (view.m10 * p.x + view.m11 * p.y + view.m12 * p.z + view.m13) / depth * up;
            }
            foreach (List<Symbol> list in sameSymbols.Values) if (list.Count > 0) toGroup.Enqueue(list);
            if (toGroup.Count == 0) SymbolLayout.Begin(examined);
        }

        private static List<Symbol> Same(Dictionary<int, List<Symbol>> lists, int key)
        {
            if (!lists.TryGetValue(key, out List<Symbol> list)) lists[key] = list = new List<Symbol>();
            return list;
        }

        private static void MakeGroups()
        {
            for (int done = 0; done < SymbolsPerFrame && toGroup.Count > 0;)
            {
                List<Symbol> symbols = toGroup.Dequeue();
                done += symbols.Count;
                MakeGroups(symbols);
            }
            if (toGroup.Count == 0) SymbolLayout.Begin(examined);
        }

        private static void MakeGroups(List<Symbol> symbols)
        {
            foreach (Symbol symbol in symbols) symbol.Previous = symbol.Count > 1 ? symbol : symbol.Leader;
            foreach (Symbol symbol in symbols) symbol.LeaveGroup();
            // The old leaders come first. Thus the symbol of a group stays on the same unit.
            foreach (Symbol symbol in symbols) if (symbol.Previous == symbol) Add(symbol);
            // CORE-26: then the units that the pilot did not select before.
            foreach (Symbol symbol in symbols) if (symbol.Previous != symbol && symbol.LastSelected < 0f) Add(symbol);
            foreach (Symbol symbol in symbols) if (symbol.Previous != symbol && symbol.LastSelected >= 0f) Add(symbol);
        }

        private static void Add(Symbol symbol)
        {
            if (symbol.Selected || symbol.Hidden) return;
            Symbol last = symbol.Previous;
            // Most units stay in their group. Then a search is not necessary.
            if (last != null && last != symbol && last.Leader == null && last.Key == symbol.Key && IsNear(symbol, last, symbol.Width * Stay) && last.IsLeaderNow)
            {
                Join(symbol, last);
                return;
            }
            List<Symbol> list = Same(leaders, symbol.Key);
            for (int i = 0; i < list.Count; i++)
            {
                if (!IsNear(symbol, list[i], symbol.Width)) continue;
                Join(symbol, list[i]);
                return;
            }
            symbol.IsLeaderNow = true;
            list.Add(symbol);
        }

        private static bool IsNear(Symbol symbol, Symbol leader, float width)
        {
            float x = symbol.X - leader.X, y = symbol.Y - leader.Y;
            return x < width * SideDistance && x > -width * SideDistance && y < width * UpDistance && y > -width * UpDistance;
        }

        private static void Join(Symbol symbol, Symbol leader)
        {
            symbol.Leader = leader;
            symbol.StopMove();
            leader.Count++;
            if (leader.NumberCarrier == null || symbol.LastSelected < leader.NumberCarrier.LastSelected) leader.NumberCarrier = symbol;
        }

        // ---- Long press of Select ----

        /// <summary>The game selects only units that have a marker. For a long press, we add the units that a group hides.</summary>
        internal static void AddHiddenMarkers()
        {
            PhysicalHUDMarkerManager manager = PhysicalHUDMarkerManager.i;
            Camera camera = SceneSingleton<CameraStateManager>.i != null ? SceneSingleton<CameraStateManager>.i.mainCamera : null;
            if (manager == null || camera == null || !manager.ActiveMarkers.IsCreated) return;
            NativeList<PhysicalHUDMarkerManager.MarkerData> markers = manager.ActiveMarkers;
            markersOfGame = markers.Length;
            foreach (Symbol symbol in shown)
            {
                if (symbol.Leader == null || symbol.Selected || symbol.Leader.NumberCarrier == symbol) continue;
                markers.Add(new PhysicalHUDMarkerManager.MarkerData { persistentId = symbol.Id, screenPos = camera.WorldToScreenPoint(symbol.Position) });
            }
        }

        internal static void RemoveHiddenMarkers()
        {
            if (markersOfGame < 0) return;
            NativeList<PhysicalHUDMarkerManager.MarkerData> markers = PhysicalHUDMarkerManager.i.ActiveMarkers;
            markers.Length = markersOfGame;
            markersOfGame = -1;
        }
    }
}
