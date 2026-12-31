using TMPro;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>HUD-4: while the launch text is "OUT OF ARC", a line from the nose points to the target.</summary>
    internal sealed class LocatorLine : MonoBehaviour
    {
        // HUD units
        private const float Start = 5f, Length = 7f, Shortest = 1.5f, Width = 0.18f, HeadLength = 1.2f;
        private const float SymbolSpace = 1.4f; // The line ends before the symbol of the target.
        private const float HeadAngle = 150f;   // Degrees
        private const string ObjectName = "NOSim target line";

        private HudLines lines;

        /// <param name="hudPart">The HUD part of the weapon.</param>
        internal static void Draw(MonoBehaviour hudPart, Aircraft aircraft, TextMeshPro launchText)
        {
            bool visible = launchText != null && launchText.enabled && launchText.text == LaunchCue.OutOfArc.Text && GameManager.IsLocalAircraft(aircraft);
            if (!hudPart.TryGetComponent(out LocatorLine line))
            {
                if (!visible) return;
                line = hudPart.gameObject.AddComponent<LocatorLine>();
                line.lines = HudLines.Create(ObjectName, hudPart.transform);
            }
            if (line.lines == null) return;
            line.lines.Begin();
            if (visible) line.DrawTo(TargetSearch.Newest(aircraft), aircraft);
            line.lines.End(launchText != null ? launchText.color : Color.clear);
        }

        private void DrawTo(Unit target, Aircraft aircraft)
        {
            if (target == null || !aircraft.NetworkHQ.TryGetKnownPosition(target, out GlobalPosition known)) return;
            if (!lines.PlaceOfDirection(aircraft.transform.forward, out Vector3 nose)) return;
            Vector3 way = aircraft.transform.InverseTransformPoint(known.ToLocalPosition());
            Vector3 direction = new Vector3(way.x, way.y, 0f).normalized;
            float unit = HudLines.Unit, end = Start + Length;
            if (way.z > 0f && lines.Place(known.ToLocalPosition(), out Vector3 symbol)) end = Mathf.Min(end, (symbol - nose).magnitude / unit - SymbolSpace);
            if (end < Start + Shortest) return;
            Vector3 tip = nose + direction * (end * unit);
            lines.Line(nose + direction * (Start * unit), tip, Width);
            for (int side = -1; side <= 1; side += 2) lines.Line(tip, tip + Quaternion.Euler(0f, 0f, side * HeadAngle) * direction * (HeadLength * unit), Width);
        }
    }
}
