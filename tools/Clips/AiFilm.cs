using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using NOSim.Core;
using NOSim.Tools;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NOSim.Clips
{
    /// <summary>Films one AI pilot: a camera behind the aircraft at the top, and a camera at the targets below it.</summary>
    internal sealed class AiFilm : MonoBehaviour
    {
        private const int Width = 640, PilotHeight = 400, TargetHeight = 200, Quality = 95, FastFactor = 8;
        private const float ChaseView = 44f, TargetView = 34f; // Degrees
        private const float BehindInSizes = 1.8f, AboveInSizes = 0.5f, LowestCamera = 4f;
        private const float LookDown = 0.1f, TurnSpeed = 1.2f, CloseDetail = 10f, UnitHeight = 1.5f;
        private const float BeforeLaunch = 500f, AfterBreak = 8f, FilmStart = 9f, LongestFlight = 260f, LastSeconds = 7f; // Meters and seconds
        private const float ClimbStart = 2000f; // As in the helicopter pilot of the mod
        private const int Runs = 2, Directions = 24, MostPictures = 900;
        private const string PictureName = "{0:0000}.jpg", NotesFile = "notes.txt", TitleFile = "title.txt", CaptionFile = "caption.txt"; // For join.py

        // Names of the parts of the Rockets module. The compiler cannot examine them.
        private const string HeloPilot = "HeloRocketPilot", PlanePilot = "RocketPilot", HeloPhase = "phase", PlanePhase = "attack", RunField = "run";
        private const string Approach = "Approach", FirstPairs = "FirstPairs", WatchImpacts = "WatchImpacts", Ripple = "Ripple", Bump = "Bump", Away = "Away", Area = "Area", NextRun = "NextRun";

        private string folder;
        private Aircraft aircraft;
        private Unit[] targets;
        private Camera chase, ground;
        private RenderTexture chaseView, groundView;
        private Texture2D picture;
        private StreamWriter notes;
        private GlobalPosition groundEye;
        private Vector3 direction; // Of the camera behind the aircraft
        private readonly List<Missile> rockets = new List<Missile>();
        private float start, lastLaunch = -1000f, breakTime = -1000f, endTime = float.MaxValue;
        private int count, breaks;
        private bool wasAway;

        internal bool Done { get; private set; }

        internal static AiFilm Begin(string folder, Aircraft aircraft, int interval)
        {
            Directory.CreateDirectory(folder);
            AiFilm film = new GameObject(nameof(AiFilm)).AddComponent<AiFilm>();
            film.folder = folder;
            film.aircraft = aircraft;
            film.start = Time.time;
            film.direction = Flat(aircraft.transform.forward);
            aircraft.onRegisterMissile += film.Launched;
            film.picture = new Texture2D(Width, PilotHeight + TargetHeight, TextureFormat.RGB24, false);
            film.notes = new StreamWriter(Path.Combine(folder, NotesFile));
            film.chase = MakeCamera(ChaseView, PilotHeight, out film.chaseView);
            film.ground = MakeCamera(TargetView, TargetHeight, out film.groundView);
            film.FindTargets();
            AiStyle style = AiStyle.Get(aircraft);
            File.WriteAllText(Path.Combine(folder, TitleFile), $"skill {style.Skill:0.0}   bravery {style.Bravery:0.0}");
            File.WriteAllText(Path.Combine(folder, CaptionFile), string.Empty);
            film.StartCoroutine(film.Record(interval));
            return film;
        }

        private static Camera MakeCamera(float view, int height, out RenderTexture texture)
        {
            Camera camera = new GameObject(nameof(AiFilm)).AddComponent<Camera>();
            camera.CopyFrom(SceneSingleton<CameraStateManager>.i.mainCamera);
            camera.enabled = false;
            camera.targetTexture = texture = new RenderTexture(Width * 2, height * 2, 24);
            camera.fieldOfView = view;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        private void Launched(Missile rocket)
        {
            rockets.Add(rocket);
            lastLaunch = Time.time;
        }

        /// <summary>The group in front of this pilot.</summary>
        private void FindTargets()
        {
            const float group = 400f;
            Unit[] trucks = UnitRegistry.allUnits.Where(u => u != null && !u.disabled && u.definition.unitName == Ground.Truck && u.NetworkHQ != aircraft.NetworkHQ).ToArray();
            Vector3 side = aircraft.transform.right;
            Unit first = trucks.OrderBy(u => Mathf.Abs(Vector3.Dot(u.transform.position - aircraft.transform.position, side)) + (u.transform.position - aircraft.transform.position).magnitude * 0.01f).First();
            targets = trucks.Where(u => (u.transform.position - first.transform.position).magnitude < group).ToArray();
            Vector3 middle = Middle, way = Quaternion.LookRotation(Flat(middle - aircraft.transform.position)) * new Vector3(150f, 45f, -110f);
            groundEye = Enumerable.Range(0, Directions).Select(i => middle + Quaternion.Euler(0f, 360f / Directions * i, 0f) * way)
                .OrderByDescending(p => targets.Count(u => !Physics.Linecast(p, u.transform.position + Vector3.up * UnitHeight, PhysicsLayers.StaticsMask))).First().ToGlobalPosition();
            middlePlace = middle.ToGlobalPosition();
        }

        private GlobalPosition middlePlace;
        private Vector3 Middle => targets.Aggregate(Vector3.zero, (sum, u) => sum + u.transform.position) / targets.Length;
        private static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up).normalized;

        // ---- What the pilot does ----

        private string phase = string.Empty;
        private object run;

        private void ReadPilot()
        {
            Component helo = aircraft.GetComponent(HeloPilot), pilot = helo ?? aircraft.GetComponent(PlanePilot);
            phase = pilot == null ? string.Empty : AccessTools.Field(pilot.GetType(), helo != null ? HeloPhase : PlanePhase).GetValue(pilot).ToString();
            run = pilot == null ? null : AccessTools.Field(pilot.GetType(), RunField).GetValue(pilot);
            bool away = phase == Away || phase == NextRun;
            if (away && !wasAway && lastLaunch > breakTime)
            {
                breakTime = Time.time;
                breaks++;
                if (breaks >= Runs || Plan<bool>("LeavesPlace")) endTime = Time.time + LastSeconds;
            }
            // After the last target or the last rocket, the pilot goes to a different place.
            if (wasAway && !away && (targets.All(u => u == null || u.disabled) || !HasRockets)) endTime = Mathf.Min(endTime, Time.time);
            wasAway = away;
        }

        private bool HasRockets => aircraft.weaponManager.currentWeaponStation is WeaponStation station && station.Ammo > 0 && !station.WeaponInfo.gun;

        private T Plan<T>(string name) => run == null ? default : (T)AccessTools.Property(run.GetType(), name).GetValue(run);

        private float Distance => (middlePlace.ToLocalPosition() - aircraft.transform.position).magnitude;

        private bool IsFast
        {
            get
            {
                if (Time.time - breakTime < AfterBreak || Time.time - lastLaunch < AfterBreak) return false;
                return phase != WatchImpacts && !((phase == Area || phase == FirstPairs || phase == Ripple || phase == Bump) && Distance < Plan<float>("LaunchDistance") + BeforeLaunch);
            }
        }

        private string Work
        {
            get
            {
                if (aircraft.disabled) return "Shot down.";
                bool climbs = aircraft.rb.linearVelocity.y > aircraft.speed * 0.08f;
                int rocketsNow = Plan<int>("RocketsLeft");
                switch (phase)
                {
                    case Approach: return !Plan<bool>("IsBump") && Distance < Plan<float>("LaunchDistance") + ClimbStart ? "Climbs to see the target." : "Flies low to the target.";
                    case FirstPairs: return $"Aims. Launches {Plan<int>("FirstRockets")} rockets first.";
                    case Bump:
                        if (Plan<bool>("Launched")) return $"Launches {Plan<int>("RippleRockets")} rockets.";
                        return Distance < Plan<float>("LaunchDistance") ? "Aims for some seconds only." : Plan<bool>("StaysOutside") ? "Climbs outside the range of the defenses." : "Flies low to the launch point.";
                    case WatchImpacts: return "Watches the impacts and corrects the aim.";
                    case Ripple: return $"Aims and launches {Plan<int>("RippleRockets")} rockets.";
                    case Area:
                        if (Plan<bool>("Launched")) return $"Launches {Plan<int>("RippleRockets")} rockets.";
                        return Distance < Plan<float>("LaunchDistance") + BeforeLaunch ? "Dives and aims." : climbs ? "Climbs for the dive." : "Flies to the target.";
                    case Away:
                    case NextRun: return Plan<bool>("LeavesPlace") ? "Leaves. No second run near this air defense." : "Turns away and selects a new direction.";
                    default: return aircraft.GetMissileWarningSystem().IsWarning() ? "Evades a missile." : "Selects a target.";
                }
            }
        }

        // ---- Pictures ----

        private IEnumerator Record(int interval)
        {
            float waitUntil = start + FilmStart;
            for (int frame = 0; !Done; frame++)
            {
                yield return new WaitForEndOfFrame();
                if (aircraft == null || count >= MostPictures || Time.time > endTime || Time.time - start > LongestFlight) break;
                aircraft.displayDetail = CloseDetail;
                foreach (Unit unit in targets.Concat(rockets)) if (unit != null) unit.displayDetail = CloseDetail;
                if (aircraft.disabled) endTime = Mathf.Min(endTime, Time.time + LastSeconds);
                ReadPilot();
                MoveCamera();
                if (Time.time >= waitUntil && frame % (IsFast ? interval * FastFactor : interval) == 0) Save();
            }
            notes.Dispose();
            Done = true;
        }

        private void MoveCamera()
        {
            bool looksAtTarget = !wasAway || Time.time - breakTime < AfterBreak * 0.6f;
            Vector3 wanted = looksAtTarget ? Flat(middlePlace.ToLocalPosition() - aircraft.transform.position) : Flat(aircraft.rb.linearVelocity);
            direction = Vector3.Slerp(direction, wanted, 1f - Mathf.Exp(-TurnSpeed * Time.deltaTime)).normalized;
            float size = aircraft.maxRadius * 2f;
            Vector3 eye = aircraft.transform.position - direction * (size * BehindInSizes) + Vector3.up * (size * AboveInSizes);
            eye.y = Mathf.Max(eye.y, Land.GroundAt(eye).y + LowestCamera);
            chase.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(direction - Vector3.up * LookDown));
        }

        private void Save()
        {
            chase.Render();
            Copy(chaseView, PilotHeight, TargetHeight);
            Vector3 place = groundEye.ToLocalPosition();
            ground.transform.SetPositionAndRotation(place, Quaternion.LookRotation(middlePlace.ToLocalPosition() - place));
            ground.Render();
            Copy(groundView, TargetHeight, 0);
            File.WriteAllBytes(Path.Combine(folder, string.Format(PictureName, count++)), picture.EncodeToJPG(Quality));
            string state = $"{Distance / Units.MetersPerKilometer:0.0} km   height {aircraft.radarAlt:0} m   {aircraft.weaponManager.currentWeaponStation?.Ammo} rockets left";
            notes.WriteLine(string.Join("|", Time.time - lastLaunch < 0.25f ? 1 : 0, IsFast ? FastFactor : 1, 0, 0, state,
                Places(targets.Where(u => u != null && !u.disabled)), Places(rockets.Where(m => m != null && !m.disabled)), Work));
        }

        private string Places(IEnumerable<Unit> units) => string.Join(";", units
            .Select(u => ground.WorldToViewportPoint(u.transform.position)).Where(p => p.z > 0f)
            .Select(p => $"{Mathf.RoundToInt(p.x * Width)},{Mathf.RoundToInt((1f - p.y) * TargetHeight)}"));

        private void Copy(RenderTexture from, int height, int bottom)
        {
            RenderTexture small = RenderTexture.GetTemporary(Width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(from, small);
            RenderTexture.active = small;
            picture.ReadPixels(new Rect(0, 0, Width, height), 0, bottom);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
        }
    }
}
