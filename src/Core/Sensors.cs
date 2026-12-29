using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace NOSim.Core
{
    public enum SensorState { Own, Datalink, OwnOld, DatalinkOld }

    /// <summary>Source and age of the target data of the player (CORE-1). It only reads the detections of the game.</summary>
    public static class Sensors
    {
        public const float AnyDistance = 1000f; // Magnification for a line of sight test with no limit of distance.

        // The detection and the update of the track do not occur at exactly the same time.
        private const float SameDetection = 0.6f;
        private const float Never = -1000f;
        private const float ViewInterval = 0.5f;
        private const int ViewTestsPerFrame = 4;
        private const uint Groups = 16;

        /// <summary>The last test for a clear view of one target (CORE-20).</summary>
        private sealed class View
        {
            internal bool Clear;
            internal float Next = Never, LastClear = Never;
        }

        private static readonly Dictionary<PersistentID, float> ownDetections = new Dictionary<PersistentID, float>();
        private static readonly Dictionary<PersistentID, View> views = new Dictionary<PersistentID, View>();
        private static Aircraft owner;
        private static int viewFrame, viewTests;

        public static void NoteOwn(Aircraft aircraft, Unit target)
        {
            if (target == null || !GameManager.IsLocalAircraft(aircraft)) return;
            SetOwner(aircraft);
            ownDetections[target.persistentID] = Time.timeSinceLevelLoad;
        }

        public static SensorState GetState(Aircraft player, Unit target, bool observed)
        {
            SetOwner(player);
            float now = Time.timeSinceLevelLoad;
            float own = ownDetections.TryGetValue(target.persistentID, out float time) ? time : Never;
            if (now - own < CorePlugin.OwnSensorTime.Value) return SensorState.Own;
            if (observed) return HasClearView(player, target, now) ? SensorState.Own : SensorState.Datalink;

            if (views.TryGetValue(target.persistentID, out View view)) own = Mathf.Max(own, view.LastClear);
            TrackingInfo track = player.NetworkHQ.GetTrackingData(target.persistentID);
            return track != null && own >= track.lastSpottedTime - SameDetection ? SensorState.OwnOld : SensorState.DatalinkOld;
        }

        private static void SetOwner(Aircraft aircraft)
        {
            if (owner == aircraft) return;
            owner = aircraft;
            ownDetections.Clear();
            views.Clear();
        }

        private static bool HasClearView(Aircraft player, Unit target, float now)
        {
            if (!views.TryGetValue(target.persistentID, out View view)) views[target.persistentID] = view = new View();
            if (now >= view.Next)
            {
                Vector3 eye = player.transform.position;
                bool near = FastMath.InRange(eye, target.transform.position, CorePlugin.ViewDistance.Value * Units.MetersPerKilometer);
                // If there are too many tests in this frame, the last result stays until the next decision of the symbol.
                if (near && !TakeViewTest()) return view.Clear;
                view.Clear = near && target.LineOfSight(eye, AnyDistance);
                // The interval is different for each target. Thus the tests do not all occur in the same frame.
                view.Next = now + ViewInterval * (1f - target.persistentID.Id % Groups / (2f * Groups));
            }
            if (view.Clear) view.LastClear = now;
            return view.Clear;
        }

        private static bool TakeViewTest()
        {
            if (viewFrame != Time.frameCount)
            {
                viewFrame = Time.frameCount;
                viewTests = 0;
            }
            return viewTests++ < ViewTestsPerFrame;
        }
    }
    [HarmonyPatch(typeof(TargetDetector), nameof(TargetDetector.DetectTarget))]
    internal static class NoteOwnDetections
    {
        private static void Postfix(TargetDetector __instance, Unit target)
        {
            if (__instance.GetAttachedUnit() is Aircraft aircraft) Sensors.NoteOwn(aircraft, target);
        }
    }
}
