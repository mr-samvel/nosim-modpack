using System;
using System.Collections.Generic;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOSim.Core
{
    internal enum Body { Datalink, DatalinkOld, Own, OwnOld, SelectedDatalink, SelectedDatalinkOld, SelectedOwn, SelectedOwnOld, FilledDatalink, FilledOwn, Lock, FriendlyAircraft, Small, Friend, Missile, SelectedFriend }

    internal enum TypeMark { None, Aircraft, AirDefense, Radar, Ship, Structure, HardStructure }

    /// <summary>Draws the symbols of core.md (images/core-symbols.svg) and adds them to the images of the 3D HUD.</summary>
    internal static class SymbolImages
    {
        private const int Size = 128;
        private const float Half = 32f; // Half width of a full symbol, in image pixels.

        private const float FriendCross = 48f;

        /// <summary>Image width / symbol width. The space around the symbol is for the type marks.</summary>
        internal const float FullScale = 2f, SmallScale = 4f;

        /// <summary>The image of a number, and the number in it. In pixels on a 1080p screen.</summary>
        internal const float NumberImage = 20f, NumberHeight = 10f;

        private const int MaxNumber = 9, MoreThanMax = MaxNumber + 1; // CORE-23
        private const int NumberKeys = 1024; // The keys of the numbers are after the keys of the symbols.
        private const float DigitWidth = 0.55f, PlusWidth = 0.44f, PlusSpace = 0.28f, NumberLine = 0.14f; // Parts of the number height

        private static readonly Dictionary<int, Sprite> sprites = new Dictionary<int, Sprite>();
        private static readonly Dictionary<int, int> slices = new Dictionary<int, int>();

        /// <summary>False if the HUD does not have our images. Then the icons of the game stay.</summary>
        internal static bool Available => Slice(Body.Small, TypeMark.None) != 0;

        /// <summary>The number of the image in the HUD, or 0 if it is not available.</summary>
        internal static int Slice(Body body, TypeMark mark)
        {
            return SliceOf(Key(body, mark));
        }

        private static int SliceOf(int key)
        {
            if (slices.TryGetValue(key, out int slice)) return slice;
            slice = sprites.TryGetValue(key, out Sprite sprite) ? PhysicalHUDMarkerAtlas.GetSliceIndex(sprite) : 0;
            if (slice != 0) slices[key] = slice;
            return slice;
        }

        // CORE-47: a structure is wider than a vehicle.
        private const float StructureWidth = 1.45f, StructureHeight = 0.9f, RoofHeight = 0.4f;

        internal static bool IsStructure(TypeMark mark) => mark == TypeMark.Structure || mark == TypeMark.HardStructure;

        /// <summary>Compared with the symbol of a vehicle.</summary>
        internal static float WidthOf(TypeMark mark) => IsStructure(mark) ? StructureWidth : 1f;

        internal static float HeightOf(TypeMark mark) => IsStructure(mark) ? StructureHeight : 1f;

        internal static bool IsSmall(Body body) => body == Body.Small || body == Body.Friend || body == Body.Missile;

        /// <summary>The image with the quantity of units in a group.</summary>
        internal static int NumberSlice(int count) => SliceOf(NumberKeys + Mathf.Min(count, MoreThanMax));

        internal static float NumberWidth(int count) => (DigitWidth + NumberLine + (count > MaxNumber ? PlusSpace + PlusWidth : 0f)) * NumberHeight;
        internal static List<Sprite> CreateAll()
        {
            slices.Clear();
            List<Sprite> all = new List<Sprite>();
            foreach (Body body in Enum.GetValues(typeof(Body)))
                foreach (TypeMark mark in Enum.GetValues(typeof(TypeMark)))
                {
                    if ((body == Body.FriendlyAircraft || body == Body.Missile || body == Body.SelectedFriend) && mark != TypeMark.None) continue;
                    all.Add(GetOrCreate(Key(body, mark), $"{body} {mark}", canvas =>
                    {
                        if (IsSmall(body)) DrawSmall(canvas, body, mark);
                        else DrawFull(canvas, body, mark);
                    }));
                }
            for (int count = 2; count <= MoreThanMax; count++)
            {
                int number = count;
                all.Add(GetOrCreate(NumberKeys + number, $"number {number}", canvas => DrawNumber(canvas, number)));
            }
            return all;
        }

        private static int Key(Body body, TypeMark mark) => (int)body * 16 + (int)mark;

        private static Sprite GetOrCreate(int key, string name, Action<Canvas> draw)
        {
            if (!sprites.TryGetValue(key, out Sprite sprite) || sprite == null) sprites[key] = sprite = Create(name, draw);
            return sprite;
        }

        private static Sprite Create(string name, Action<Canvas> draw)
        {
            Canvas canvas = new Canvas();
            draw(canvas);
            Texture2D texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { name = $"NOSim {name}", hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(canvas.Pixels());
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void DrawFull(Canvas c, Body body, TypeMark mark)
        {
            // Smaller symbols need thicker lines in the image to have the same line width on the screen.
            float line;
            switch (body)
            {
                case Body.Datalink:
                case Body.DatalinkOld: line = 9f; break;
                case Body.FilledDatalink:
                case Body.FilledOwn: line = 9f; break;
                case Body.Own:
                case Body.OwnOld:
                case Body.FriendlyAircraft: line = 7f; break;
                default: line = 5.5f; break;
            }
            if (IsStructure(mark) && body != Body.FriendlyAircraft)
            {
                DrawStructure(c, body, mark == TypeMark.HardStructure, line);
                return;
            }
            switch (body)
            {
                case Body.Datalink: c.Circle(0, 0, Half, line); break;
                case Body.DatalinkOld: c.DashedCircle(Half, line); break;
                case Body.Own: c.Square(Half, line); break;
                case Body.OwnOld: c.DashedSquare(Half, line); break;
                case Body.SelectedDatalink: c.Circle(0, 0, Half, line); c.Dot(5.5f); break;
                case Body.SelectedDatalinkOld: c.DashedCircle(Half, line); c.Dot(5.5f); break;
                case Body.SelectedOwn: c.Square(Half, line); c.Dot(5.5f); break;
                case Body.SelectedOwnOld: c.DashedSquare(Half, line); c.Dot(5.5f); break;
                case Body.FilledDatalink: c.Dot(Half + line / 2f); break;
                case Body.FilledOwn: c.Box(0, 0, Half + line / 2f, Half + line / 2f); break;
                case Body.Lock: c.Square(Half, line); c.Circle(0, 0, 19f, line); break;
                case Body.SelectedFriend: // HUD-5
                    c.Square(Half, line);
                    c.Line(-FriendCross, -FriendCross, FriendCross, FriendCross, line);
                    c.Line(-FriendCross, FriendCross, FriendCross, -FriendCross, line);
                    break;
                case Body.FriendlyAircraft: c.HalfCircle(0, -Half / 2, Half, line, true); break;
            }
            switch (mark)
            {
                case TypeMark.Aircraft: c.Line(0, Half, 0, 56, line); break;
                case TypeMark.AirDefense: c.Line(-20, 40, 0, 57, line); c.Line(0, 57, 20, 40, line); break;
                case TypeMark.Radar: c.HalfCircle(0, 58, 17, line, false); break;
                case TypeMark.Ship: c.Line(-22, -45, 22, -45, line); break;
            }
        }

        /// <summary>A wide box. Its ends are round if only the datalink knows it. A hard structure has a thick roof.</summary>
        private static void DrawStructure(Canvas c, Body body, bool hard, float line)
        {
            const float width = Half * StructureWidth, height = Half * StructureHeight;
            bool round = body == Body.Datalink || body == Body.DatalinkOld || body == Body.SelectedDatalink || body == Body.SelectedDatalinkOld || body == Body.FilledDatalink;
            bool old = body == Body.DatalinkOld || body == Body.OwnOld || body == Body.SelectedDatalinkOld || body == Body.SelectedOwnOld;
            bool filled = body == Body.FilledDatalink || body == Body.FilledOwn;
            float corner = round ? height : 0f, roof = hard ? height * (1f - 2f * RoofHeight) : height;
            c.WideBox(width, height, corner, line, old, filled ? -height - line : roof);
            if (body == Body.Lock) c.Circle(0, hard ? -height * 0.4f : 0f, 11f, line);
            else if (body == Body.SelectedDatalink || body == Body.SelectedDatalinkOld || body == Body.SelectedOwn || body == Body.SelectedOwnOld)
                c.Dot(0, hard ? -height * 0.4f : 0f, 5.5f);
        }

        private static void DrawSmall(Canvas c, Body body, TypeMark mark)
        {
            if (IsStructure(mark) && body == Body.Small)
            {
                c.Box(0, 0, 24, 14);
                return;
            }
            switch (body)
            {
                case Body.Missile: c.Dot(16); return;
                case Body.Friend: c.Dome(0, -9, 16); break;
                default: c.Box(0, 0, 16, 12); break;
            }
            switch (mark)
            {
                case TypeMark.Aircraft: c.Box(0, 27, 3.5f, 11); break;
                case TypeMark.AirDefense: c.Triangle(0, 42, 21, 17); break;
                case TypeMark.Radar: c.Bowl(0, 38, 21); break;
                case TypeMark.Ship: c.Box(0, -22, 21, 3.5f); break;
            }
        }

        [Flags]
        private enum Bars { Top = 1, UpperRight = 2, LowerRight = 4, Bottom = 8, LowerLeft = 16, UpperLeft = 32, Middle = 64 }

        private static readonly Dictionary<int, Bars> digits = new Dictionary<int, Bars>
        {
            [2] = Bars.Top | Bars.UpperRight | Bars.Middle | Bars.LowerLeft | Bars.Bottom,
            [3] = Bars.Top | Bars.UpperRight | Bars.Middle | Bars.LowerRight | Bars.Bottom,
            [4] = Bars.UpperLeft | Bars.Middle | Bars.UpperRight | Bars.LowerRight,
            [5] = Bars.Top | Bars.UpperLeft | Bars.Middle | Bars.LowerRight | Bars.Bottom,
            [6] = Bars.Top | Bars.UpperLeft | Bars.Middle | Bars.LowerLeft | Bars.LowerRight | Bars.Bottom,
            [7] = Bars.Top | Bars.UpperRight | Bars.LowerRight,
            [8] = Bars.Top | Bars.UpperLeft | Bars.UpperRight | Bars.Middle | Bars.LowerLeft | Bars.LowerRight | Bars.Bottom,
            [9] = Bars.Top | Bars.UpperLeft | Bars.UpperRight | Bars.Middle | Bars.LowerRight | Bars.Bottom
        };

        private static void DrawNumber(Canvas c, int count)
        {
            float height = Size * NumberHeight / NumberImage, half = height / 2f, line = height * NumberLine;
            float width = height * (DigitWidth + (count > MaxNumber ? PlusSpace + PlusWidth : 0f));
            float left = -width / 2f, right = left + height * DigitWidth;
            Bars bars = digits[Mathf.Min(count, MaxNumber)];
            void Bar(Bars bar, float x1, float y1, float x2, float y2)
            {
                if ((bars & bar) != 0) c.Line(x1, y1, x2, y2, line);
            }
            Bar(Bars.Top, left, half, right, half);
            Bar(Bars.Middle, left, 0, right, 0);
            Bar(Bars.Bottom, left, -half, right, -half);
            Bar(Bars.UpperLeft, left, 0, left, half);
            Bar(Bars.UpperRight, right, 0, right, half);
            Bar(Bars.LowerLeft, left, -half, left, 0);
            Bar(Bars.LowerRight, right, -half, right, 0);
            if (count <= MaxNumber) return;
            float arm = height * PlusWidth / 2f, plus = width / 2f - arm;
            c.Line(plus - arm, 0, plus + arm, 0, line);
            c.Line(plus, -arm, plus, arm, line);
        }
        /// <summary>A small drawing surface. The center is (0,0) and y points up.</summary>
        private class Canvas
        {
            private readonly float[] alpha = new float[Size * Size];

            private void Paint(Func<float, float, float> distance)
            {
                for (int row = 0; row < Size; row++)
                    for (int col = 0; col < Size; col++)
                    {
                        float a = Mathf.Clamp01(0.5f - distance(col - Size / 2f + 0.5f, row - Size / 2f + 0.5f));
                        int i = row * Size + col;
                        if (a > alpha[i]) alpha[i] = a;
                    }
            }

            public void Circle(float cx, float cy, float radius, float line) =>
                Paint((x, y) => Mathf.Abs(Length(x - cx, y - cy) - radius) - line / 2);

            public void DashedCircle(float radius, float line) =>
                Paint((x, y) => Mathf.Repeat(Mathf.Atan2(y, x) * Mathf.Rad2Deg + 15f, 45f) > 30f ? 9f : Mathf.Abs(Length(x, y) - radius) - line / 2);

            public void HalfCircle(float cx, float cy, float radius, float line, bool top) =>
                Paint((x, y) => (top ? y < cy : y > cy) ? 9f : Mathf.Abs(Length(x - cx, y - cy) - radius) - line / 2);

            public void Square(float half, float line) =>
                Paint((x, y) => Mathf.Abs(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - half) - line / 2);

            // The corners and the middle of each side stay. The parts between them are open.
            public void DashedSquare(float half, float line) =>
                Paint((x, y) =>
                {
                    float along = Mathf.Min(Mathf.Abs(x), Mathf.Abs(y));
                    return along > half * 0.28f && along < half * 0.6f ? 9f : Mathf.Abs(Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) - half) - line / 2;
                });

            /// <param name="filledAbove">The box is filled above this height.</param>
            public void WideBox(float width, float height, float corner, float line, bool dashed, float filledAbove) =>
                Paint((x, y) =>
                {
                    float dx = Mathf.Abs(x) - width + corner, dy = Mathf.Abs(y) - height + corner;
                    float edge = Length(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)) + Mathf.Min(Mathf.Max(dx, dy), 0f) - corner;
                    float roof = Mathf.Max(edge - line / 2, filledAbove - y);
                    bool open = dashed && (Mathf.Abs(y) > height * 0.7f ? Mathf.Abs(x) > width * 0.2f && Mathf.Abs(x) < width * 0.55f : Mathf.Abs(y) < height * 0.3f);
                    return Mathf.Min(roof, open ? 9f : Mathf.Abs(edge) - line / 2);
                });

            public void Dot(float radius) => Dot(0, 0, radius);

            public void Dot(float cx, float cy, float radius) => Paint((x, y) => Length(x - cx, y - cy) - radius);

            public void Line(float x1, float y1, float x2, float y2, float line) =>
                Paint((x, y) =>
                {
                    float dx = x2 - x1, dy = y2 - y1;
                    float t = Mathf.Clamp01(((x - x1) * dx + (y - y1) * dy) / (dx * dx + dy * dy));
                    return Length(x - x1 - t * dx, y - y1 - t * dy) - line / 2;
                });

            public void Box(float cx, float cy, float halfWidth, float halfHeight) =>
                Paint((x, y) => Mathf.Max(Mathf.Abs(x - cx) - halfWidth, Mathf.Abs(y - cy) - halfHeight));

            public void Triangle(float cx, float top, float halfWidth, float bottom) =>
                Paint((x, y) =>
                {
                    float height = top - bottom;
                    float side = (Mathf.Abs(x - cx) * height - (top - y) * halfWidth) / Length(height, halfWidth);
                    return Mathf.Max(side, bottom - y);
                });

            public void Dome(float cx, float bottom, float radius) =>
                Paint((x, y) => Mathf.Max(Length(x - cx, y - bottom) - radius, bottom - y));

            public void Bowl(float cx, float top, float radius) =>
                Paint((x, y) => Mathf.Max(Length(x - cx, y - top) - radius, y - top));

            private static float Length(float x, float y) => Mathf.Sqrt(x * x + y * y);

            public Color32[] Pixels()
            {
                Color32[] pixels = new Color32[alpha.Length];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(alpha[i] * 255f + 0.5f));
                return pixels;
            }
        }
    }

    [HarmonyPatch(typeof(PhysicalHUDMarkerAtlas), GameMembers.GetAllSprites)]
    internal static class AddSymbolImages
    {
        private static void Postfix(List<Sprite> __result) => __result.AddRange(SymbolImages.CreateAll());
    }
}
