using System.Collections.Generic;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>Moves full symbols that overlap to the side of each other (CORE-27, CORE-28 and CORE-39).</summary>
    internal static class SymbolLayout
    {
        // Pixels on a 1080p screen
        private const float MaximumMove = 45f;
        private const float Space = 2f, NumberSpace = 4f;
        private const float AfterNumber = 8f; // A circle immediately after "3" looks like "30".
        private const float ReturnSpace = 3f;                // A symbol goes back only if its place has this much more space.
        private const float TextWidth = 40f, TextHeight = 16f; // The game writes the name and the distance of a selected target.

        private const float MarkOnTop = 1.85f, MarkBelow = 1.5f; // Half symbol widths
        private const float MoveSpeed = 15f;
        private const int SymbolsPerFrame = 16;

        /// <summary>The area of a symbol with its mark and its number. X and Y are the center of the symbol.</summary>
        private struct Cell
        {
            internal float X, Y, Left, Right, Bottom, Top;

            internal Cell Moved(Vector2 move) => new Cell
            {
                X = X + move.x, Left = Left + move.x, Right = Right + move.x,
                Y = Y + move.y, Bottom = Bottom + move.y, Top = Top + move.y
            };

            internal bool Overlaps(in Cell other, float space) =>
                Left < other.Right + space && Right > other.Left - space && Bottom < other.Top + space && Top > other.Bottom - space;
        }

        private static readonly List<Symbol> toPlace = new List<Symbol>();
        private static readonly List<Cell> placed = new List<Cell>(), near = new List<Cell>();
        private static int nextSymbol;
        private static float moveNow;
        private static Vector3 eye, ahead, sideStep, upStep; // One step is one pixel at a distance of one meter.

        internal static bool Busy => nextSymbol < toPlace.Count;

        internal static void StartFrame(Camera camera, float side, float up)
        {
            Matrix4x4 projection = camera.projectionMatrix;
            Transform transform = camera.transform;
            eye = transform.position;
            ahead = transform.forward;
            sideStep = transform.right / (side * projection.m00);
            upStep = transform.up / (up * projection.m11);
            moveNow = 1f - Mathf.Exp(-MoveSpeed * Time.unscaledDeltaTime);
        }

        // ---- Places in the world, for the markers of the game ----

        internal static Vector3 PositionOf(Symbol symbol)
        {
            if (symbol.Move != symbol.WantedMove) symbol.Move = Vector2.Lerp(symbol.Move, symbol.WantedMove, moveNow);
            return CurrentPositionOf(symbol);
        }

        internal static Vector3 CurrentPositionOf(Symbol symbol)
        {
            return symbol.Move == Vector2.zero ? symbol.Position : Shift(symbol.Position, symbol.Move);
        }

        /// <summary>The number is at the right side of the symbol of the group.</summary>
        internal static Vector3 NumberPositionOf(Symbol leader) =>
            Shift(leader.Position, leader.Move + new Vector2(leader.Width / 2f * SymbolImages.WidthOf(leader.Mark) + NumberSpace + SymbolImages.NumberWidth(leader.Count) / 2f, 0f));

        internal static Vector3 Shift(Vector3 position, Vector2 move) =>
            position + (sideStep * move.x + upStep * move.y) * Vector3.Dot(position - eye, ahead);

        // ---- Layout ----

        internal static void Stop()
        {
            toPlace.Clear();
            nextSymbol = 0;
        }

        internal static void Begin(List<Symbol> symbols)
        {
            Stop();
            placed.Clear();
            for (int order = 0; order <= LastOrder; order++)
                foreach (Symbol symbol in symbols)
                    if (symbol.Full && symbol.Leader == null && OrderOf(symbol) == order) toPlace.Add(symbol);
        }

        private const int LastOrder = 2;

        /// <summary>CORE-28: the first symbols get the accurate places.</summary>
        private static int OrderOf(Symbol symbol)
        {
            if (symbol.Selected || symbol.NearSight) return 0;
            return symbol.Body == Body.Own || symbol.Body == Body.OwnOld || symbol.Body == Body.FriendlyAircraft ? 1 : LastOrder;
        }

        /// <summary>Places some of the symbols in each frame.</summary>
        internal static void Continue()
        {
            for (int i = 0; i < SymbolsPerFrame && Busy; i++) Place(toPlace[nextSymbol++]);
        }

        private static void Place(Symbol symbol)
        {
            symbol.NumberSlice = symbol.Count > 1 ? SymbolImages.NumberSlice(symbol.Count) : 0;
            Cell cell = CellOf(symbol);
            symbol.WantedMove = symbol.Selected || symbol.NearSight ? Vector2.zero : FindMove(symbol, cell);
            placed.Add(cell.Moved(symbol.WantedMove));
        }

        private static Cell CellOf(Symbol symbol)
        {
            float half = symbol.Width / 2f, side = half * SymbolImages.WidthOf(symbol.Mark), right = side, top = half, bottom = half;
            if (symbol.Selected)
            {
                side = right = Mathf.Max(side, TextWidth / 2f);
                top = bottom = half + TextHeight;
            }
            else
            {
                if (symbol.Count > 1) right += NumberSpace + SymbolImages.NumberWidth(symbol.Count) + AfterNumber;
                if (symbol.Mark == TypeMark.Ship) bottom *= MarkBelow;
                else if (symbol.Mark != TypeMark.None && !SymbolImages.IsStructure(symbol.Mark)) top *= MarkOnTop;
            }
            return new Cell { X = symbol.X, Y = symbol.Y, Left = symbol.X - side, Right = symbol.X + right, Bottom = symbol.Y - bottom, Top = symbol.Y + top };
        }

        private static Vector2 FindMove(Symbol symbol, in Cell cell)
        {
            near.Clear();
            for (int i = 0; i < placed.Count; i++)
                if (cell.Overlaps(placed[i], MaximumMove + Space)) near.Add(placed[i]);

            Vector2 last = symbol.WantedMove;
            if (IsFree(cell, last == Vector2.zero ? 0f : ReturnSpace)) return Vector2.zero;
            if (last != Vector2.zero && IsFree(cell.Moved(last), 0f)) return last; // The symbol does not jump from side to side.

            float best = MaximumMove;
            Vector2 move = Vector2.zero;
            for (int i = 0; i < near.Count; i++)
            {
                Cell other = near[i];
                float x = other.X - cell.X, y = other.Y - cell.Y;
                Try(cell, new Vector2(other.Right + Space - cell.Left, y), ref best, ref move);
                Try(cell, new Vector2(other.Left - Space - cell.Right, y), ref best, ref move);
                Try(cell, new Vector2(x, other.Top + Space - cell.Bottom), ref best, ref move);
                Try(cell, new Vector2(x, other.Bottom - Space - cell.Top), ref best, ref move);
            }
            return move;
        }

        private static void Try(in Cell cell, Vector2 move, ref float best, ref Vector2 result)
        {
            float distance = move.magnitude;
            if (distance >= best || !IsFree(cell.Moved(move), 0f)) return;
            best = distance;
            result = move;
        }

        private static bool IsFree(in Cell cell, float space)
        {
            for (int i = 0; i < near.Count; i++) if (cell.Overlaps(near[i], space)) return false;
            return true;
        }
    }
}
