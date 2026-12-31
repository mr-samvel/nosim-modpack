using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace NOSim.Clips
{
    /// <summary>Saves the pictures of a clip: the view of the pilot at the top, and the view of a second camera at the targets below it.</summary>
    internal sealed class Recorder : MonoBehaviour
    {
        private const int Width = 640, PilotHeight = 400, TargetHeight = 200, Quality = 95;
        private const int LensWidth = 176, LensHeight = 110, LensPixels = 130; // The lens shows this part of the full picture, larger than the clip.
        private const float PilotPart = 0.5f;     // The width of the picture that the clip shows. The HUD is at the center.
        private const float PilotCenter = 0.45f;  // The height of the center of the clip in the picture
        private const float TargetView = 32f;    // Degrees
        private const int Directions = 24;       // Around the targets
        private const float UnitHeight = 1.5f;
        private const float CloseDetail = 10f;   // The game then draws all parts of a unit.
        private const int FastFactor = 4;
        private const string PictureName = "{0:0000}.jpg", NotesFile = "notes.txt";

        private static readonly System.Action<PhysicalHUDMarkerManager> drawMarkers = AccessTools.MethodDelegate<System.Action<PhysicalHUDMarkerManager>>(AccessTools.Method(typeof(PhysicalHUDMarkerManager), "Refresh", new System.Type[0]));

        private string folder;
        private int interval, count;
        private float start;
        private Clip clip;
        private Pilot pilot;
        private Unit[] watched;
        private Camera targetCamera;
        private readonly List<(GlobalPosition Place, Quaternion Rotation)> views = new List<(GlobalPosition, Quaternion)>(); // One for each part of the clip
        private GlobalPosition firstPlace;
        private Texture2D picture;
        private RenderTexture targetView;
        private StreamWriter notes; // For join.py: the trigger, the targets, and the weapons in the second view

        /// <param name="interval">Frames of the game for each saved picture</param>
        internal static Recorder Begin(string folder, int interval, Pilot pilot, Unit[] watched, Clip clip)
        {
            Recorder recorder = new GameObject(nameof(Recorder)).AddComponent<Recorder>();
            recorder.folder = folder;
            recorder.interval = interval;
            recorder.pilot = pilot;
            recorder.watched = watched;
            recorder.clip = clip;
            recorder.start = Time.time;
            recorder.picture = new Texture2D(Width, PilotHeight + TargetHeight, TextureFormat.RGB24, false);
            recorder.notes = new StreamWriter(Path.Combine(folder, NotesFile));
            recorder.MakeCamera();
            foreach (Part part in clip.Parts)
            {
                Unit[] units = watched.Where(u => u.definition.unitName == part.Watched).ToArray();
                recorder.AddView(units, part.CameraPlace);
            }
            recorder.StartCoroutine(recorder.Record());
            return recorder;
        }

        internal void End()
        {
            StopAllCoroutines();
            notes.Dispose();
        }

        private void MakeCamera()
        {
            targetCamera = new GameObject("Target camera").AddComponent<Camera>();
            targetCamera.CopyFrom(SceneSingleton<CameraStateManager>.i.mainCamera);
            targetCamera.enabled = false;
            targetCamera.targetTexture = targetView = new RenderTexture(Width * 2, TargetHeight * 2, 24);
            targetCamera.fieldOfView = TargetView;
            targetCamera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private void AddView(Unit[] units, Vector3 cameraPlace)
        {
            Vector3 middle = pilot.Middle(units), forward = Vector3.ProjectOnPlane(middle - pilot.transform.position, Vector3.up).normalized;
            Vector3 start = Quaternion.LookRotation(forward) * cameraPlace;
            Vector3 eye = Enumerable.Range(0, Directions).Select(i => middle + Quaternion.Euler(0f, 360f / Directions * i, 0f) * start)
                .OrderByDescending(p => units.Count(u => !Physics.Linecast(p, u.transform.position + Vector3.up * UnitHeight, PhysicsLayers.StaticsMask))).First();
            if (views.Count == 0) firstPlace = middle.ToGlobalPosition();
            views.Add((eye.ToGlobalPosition(), Quaternion.LookRotation(middle - eye)));
        }

        private bool IsFast => Time.time - start >= clip.FastFrom && Time.time - start < clip.FastTo;

        private IEnumerator Record()
        {
            for (int frame = 0; ; frame++)
            {
                yield return new WaitForEndOfFrame();
                foreach (Unit unit in watched)
                    if (unit != null) unit.displayDetail = CloseDetail;
                if (frame % (IsFast ? interval * FastFactor : interval) == 0) Save();
            }
        }

        private void Save()
        {
            Camera eyes = SceneSingleton<CameraStateManager>.i.mainCamera;
            DrawScreens(eyes);
            RenderTexture view = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            DrawHud(view);
            RenderTexture before = eyes.targetTexture;
            eyes.targetTexture = view;
            eyes.Render();
            eyes.targetTexture = before;
            float height = PilotPart * view.width / view.height * PilotHeight / Width;
            Copy(view, new Rect((1f - PilotPart) / 2f, PilotCenter - height / 2f, PilotPart, height), PilotHeight, TargetHeight);
            bool lens = clip.HasLens && CopyLens(eyes, view);
            RenderTexture.ReleaseTemporary(view);

            (GlobalPosition place, Quaternion rotation) = views[pilot.Part];
            targetCamera.transform.SetPositionAndRotation(place.ToLocalPosition(), rotation);
            if (clip.CameraFollows && watched[0] != null) targetCamera.transform.rotation = Quaternion.LookRotation((watched[0].transform.position + firstPlace.ToLocalPosition()) / 2f - targetCamera.transform.position); // Between the start of the unit and its place now
            targetCamera.Render();
            Copy(targetView, new Rect(0f, 0f, 1f, 1f), TargetHeight, 0);

            File.WriteAllBytes(Path.Combine(folder, string.Format(PictureName, count++)), picture.EncodeToJPG(Quality));
            notes.WriteLine(string.Join("|", pilot.Trigger ? 1 : 0, IsFast ? FastFactor : 1, pilot.Part, lens ? 1 : 0, Count, Places(watched.Where(u => u != null && !u.disabled)), Places(pilot.InFlight)));
        }

        /// <summary>For a comparison of the pace: seconds, launches, and destroyed targets</summary>
        private string Count => clip.HasCount ? $"{Mathf.FloorToInt(Time.time - start)},{pilot.Launched},{watched.Count(u => u == null || u.disabled)},{watched.Length}" : string.Empty;

        /// <summary>The places of the units in the second view, in pixels from its top left corner.</summary>
        private string Places(IEnumerable<Unit> units) => string.Join(";", units
            .Select(u => targetCamera.WorldToViewportPoint(u.transform.position)).Where(p => p.z > 0f)
            .Select(p => $"{Mathf.RoundToInt(p.x * Width)},{Mathf.RoundToInt((1f - p.y) * TargetHeight)}"));

        /// <summary>The screens in the cockpit show the pictures of their own cameras. A hidden game does not draw them.</summary>
        private static void DrawScreens(Camera eyes)
        {
            Camera hud = SceneSingleton<PhysicalHUDRoot>.i.HUDOverlayCamera;
            foreach (Camera camera in Camera.allCameras.Where(c => c.targetTexture != null && c != hud && c != eyes).OrderBy(c => c.depth))
                if (camera.GetUniversalAdditionalCameraData().renderType == CameraRenderType.Base) camera.Render();
        }

        /// <summary>The game puts the picture of the HUD on the view of the pilot. In a hidden game, it does this upside down, so we turn the HUD first.</summary>
        private static void DrawHud(RenderTexture view)
        {
            PhysicalHUDRoot root = SceneSingleton<PhysicalHUDRoot>.i;
            RenderTexture hud = root.HUDRenderTexture;
            if (hud == null) return;
            RenderTexture.active = hud;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = null;
            drawMarkers(PhysicalHUDMarkerManager.i);
            root.HUDOverlayCamera.Render();
            RenderTexture turned = RenderTexture.GetTemporary(hud.descriptor);
            Graphics.Blit(hud, turned, new Vector2(1f, -1f), new Vector2(0f, 1f));
            Graphics.Blit(turned, hud);
            RenderTexture.ReleaseTemporary(turned);
        }

        /// <summary>The symbol of the selected target, in the top left corner. In the clip itself, it is too small to read.</summary>
        private bool CopyLens(Camera eyes, RenderTexture view)
        {
            Unit target = pilot.Selected;
            if (target == null) return false;
            Vector3 center = eyes.WorldToViewportPoint(target.transform.position);
            if (center.z <= 0f || center.x < 0f || center.x > 1f || center.y < 0f || center.y > 1f) return false;
            Vector2 size = new Vector2((float)LensPixels / view.width, (float)LensPixels * LensHeight / LensWidth / view.height);
            Copy(view, new Rect((Vector2)center - size / 2f, size), LensWidth, LensHeight, 0, TargetHeight + PilotHeight - LensHeight);
            return true;
        }

        private void Copy(RenderTexture from, Rect part, int height, int bottom) => Copy(from, part, Width, height, 0, bottom);

        private void Copy(RenderTexture from, Rect part, int width, int height, int left, int bottom)
        {
            RenderTexture small = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(from, small, part.size, part.position);
            RenderTexture.active = small;
            picture.ReadPixels(new Rect(0, 0, width, height), left, bottom);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(small);
        }
    }
}