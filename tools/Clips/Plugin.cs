using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using NOSim.Playground;
using Rewired;
using UnityEngine;

namespace NOSim.Clips
{
    /// <summary>Records one clip in a hidden game. record.ps1 starts the game with this plugin. It is not part of the mod.</summary>
    [BepInPlugin(Guid, Name, "0.1.0")]
    [BepInDependency(PlaygroundPlugin.Guid)]
    public class ClipsPlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.clips";
        private const string Name = "NOSim Clips";
        private const string ClipVariable = "NOSIM_CLIP", FolderVariable = "NOSIM_CLIP_FOLDER"; // record.ps1 sets them.
        private const string ModGuid = "nosim.core";
        private const string CaptionFile = "caption.txt"; // For join.py

        private const int GameRate = 60, PictureRate = 15; // For each second of the game
        private const float Preparation = 4f;              // Seconds until the landing gear is in and the weapons are ready
        private const float OneGroup = 2000f;              // Meters
        private const float Ending = 3f;                   // Seconds after the last hit

        private const float LogDelay = 2.5f;               // BepInEx saves its log each two seconds.

        private Clip clip;
        private bool started;

        private void Awake()
        {
            string name = Environment.GetEnvironmentVariable(ClipVariable);
            if (string.IsNullOrEmpty(name))
            {
                enabled = false; // Somebody installed this file in the usual game. It must do nothing there.
                return;
            }
            clip = Clip.Find(name);
            PlaygroundPlugin.Replacement = clip.Scenario;
            new Harmony(Guid).PatchAll(typeof(ClipsPlugin).Assembly);
        }

        private void Update()
        {
            BeQuiet();
            if (started || PlaygroundPlugin.PlayerAircraft == null) return;
            started = true;
            Time.captureFramerate = GameRate; // The time of the game does not depend on the computer.
            StartCoroutine(Run());
        }

        /// <summary>The hidden game makes no sound and ignores the controls of the user.</summary>
        private static void BeQuiet()
        {
            AudioListener.volume = 0f;
            if (!ReInput.isReady) return;
            ReInput.controllers.Keyboard.enabled = false;
            ReInput.controllers.Mouse.enabled = false;
            foreach (Joystick joystick in ReInput.controllers.Joysticks) joystick.enabled = false;
        }

        private IEnumerator Run()
        {
            Pilot pilot = Pilot.Take(PlaygroundPlugin.PlayerAircraft, Chainloader.PluginInfos.ContainsKey(ModGuid));
            pilot.HoldCourse();
            yield return new WaitForSeconds(Preparation);
            List<Unit> watched = new List<Unit>();
            foreach (string type in clip.Parts.Select(p => p.Watched).Distinct())
            {
                List<Unit> all = pilot.Enemies(type); // The map can have more of them at a different place.
                watched.AddRange(all.Where(u => FastMath.InRange(u.transform.position, all[0].transform.position, OneGroup)));
            }
            string folder = Environment.GetEnvironmentVariable(FolderVariable);
            File.WriteAllLines(Path.Combine(folder, CaptionFile), clip.Parts.Select(p => pilot.HasMod ? p.Added : p.Base));
            Recorder recorder = Recorder.Begin(folder, GameRate / PictureRate, pilot, watched.ToArray(), clip);
            yield return clip.Fly(pilot);
            yield return new WaitForSeconds(Ending);
            recorder.End();
            Logger.LogInfo($"Clip {clip.Name}, mod {pilot.HasMod}: {pilot.Launched} weapons, {watched.Count(u => u == null || u.disabled)} of {watched.Count} targets destroyed");
            yield return new WaitForSecondsRealtime(LogDelay);
            Application.Quit();
        }
    }
}