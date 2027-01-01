using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using Rewired;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>Measures the munitions in a hidden game. measure.ps1 starts the game with this plugin. It is not part of the mod.</summary>
    [BepInPlugin(Guid, Name, "0.1.0")]
    public class FiringRangePlugin : BaseUnityPlugin
    {
        public const string Guid = "nosim.firingrange";
        internal const string Name = "NOSim FiringRange";

        // measure.ps1 sets these variables.
        private const string PartVariable = "NOSIM_RANGE_PART", FolderVariable = "NOSIM_RANGE_FOLDER", SitesVariable = "NOSIM_RANGE_SITES";
        private const string WeaponsVariable = "NOSIM_RANGE_WEAPONS", TargetsVariable = "NOSIM_RANGE_TARGETS", DefensesVariable = "NOSIM_RANGE_DEFENSES", MinutesVariable = "NOSIM_RANGE_MINUTES", TogetherVariable = "NOSIM_RANGE_TOGETHER", PicturesVariable = "NOSIM_RANGE_PICTURES", StraightVariable = "NOSIM_RANGE_STRAIGHT", TraceVariable = "NOSIM_RANGE_TRACE";

        private const string ModGuid = "nosim.core", OriginalGame = "original", GameWithMod = "mod";
        private const string MunitionsFile = "munitions.csv", TraceFile = "trace.csv";
        private const float StartTime = 3f;     // Seconds of the mission before the first trial
        private const float Pause = 4f;         // Seconds between two trials at one site
        private const float ReportInterval = 15f;

        private sealed class Lane
        {
            internal Site Site;
            internal Queue<Case> Cases;
            internal Trial Trial;
            internal float NextStart;
        }

        private readonly List<Lane> lanes = new List<Lane>();
        private Results results;
        private float deadline, nextReport;
        private int trials;
        private bool prepared, finished;
        private string part;

        private static string Setting(string variable) => Environment.GetEnvironmentVariable(variable);

        private void Awake()
        {
            part = Setting(PartVariable);
            if (string.IsNullOrEmpty(part))
            {
                enabled = false; // Somebody installed this file in the usual game. It must do nothing there.
                return;
            }
            Trial.TurnAway = string.IsNullOrEmpty(Setting(StraightVariable));
            Referee.KeepApart = string.IsNullOrEmpty(Setting(TogetherVariable));
            new Harmony(Guid).PatchAll(typeof(FiringRangePlugin).Assembly);
            deadline = Time.realtimeSinceStartup + float.Parse(Setting(MinutesVariable)) * 60f;
            AudioListener.volume = 0f;
        }

        private void Update()
        {
            BeQuiet();
            if (finished || GameManager.gameState != GameState.SinglePlayer || !MissionManager.IsRunning || Time.timeSinceLevelLoad < StartTime) return;
            if (!prepared) Prepare();

            bool timeIsOver = Time.realtimeSinceStartup > deadline;
            foreach (Lane lane in lanes) Step(lane, timeIsOver);
            Report();
            if (timeIsOver || lanes.All(l => l.Trial == null && l.Cases.Count == 0)) Finish();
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

        private void Prepare()
        {
            prepared = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Time.captureDeltaTime = 1f / int.Parse(Setting(PicturesVariable)); // The time of the game does not depend on the computer.

            string folder = Setting(FolderVariable);
            string game = Chainloader.PluginInfos.ContainsKey(ModGuid) ? GameWithMod : OriginalGame;
            if (!string.IsNullOrEmpty(Setting(TraceVariable))) Trace.Start(Path.Combine(folder, TraceFile));
            Results.WriteMunitions(Path.Combine(folder, MunitionsFile));

            List<Case> cases = TestPlan.Of(part).Where(c => IsSelected(WeaponsVariable, c.Munition.Weapon) && IsSelected(TargetsVariable, c.TargetName) && IsSelected(DefensesVariable, c.DefenseName)).ToList();
            results = new Results(Path.Combine(folder, $"{game}-{part}.csv"), game, cases[0].ExtraColumns);
            foreach (Site site in Site.Find(int.Parse(Setting(SitesVariable)), part == TestPlan.Ships, cases[0].Munition.Standoff))
                lanes.Add(new Lane { Site = site, Cases = new Queue<Case>(cases.Where(c => !results.Has(c, site))) });
            Logger.LogInfo($"{game}, {part}: {cases.Count} cases, {lanes.Count} sites, {lanes.Sum(l => l.Cases.Count)} trials to do");
        }

        /// <summary>The variable is a list of names. If it is empty, all names are selected.</summary>
        private static bool IsSelected(string variable, string name)
        {
            string list = Setting(variable);
            return string.IsNullOrEmpty(list) || list.Split(',').Contains(name);
        }

        private void Step(Lane lane, bool timeIsOver)
        {
            if (lane.Trial == null)
            {
                if (timeIsOver || lane.Cases.Count == 0 || Time.timeSinceLevelLoad < lane.NextStart) return;
                FactionHQ[] sides = FactionRegistry.GetAllHQs().ToArray();
                lane.Trial = lane.Cases.Dequeue().Start(lane.Site, sides[0], sides[1]);
                return;
            }
            lane.Trial.Step();
            if (!lane.Trial.Finished) return;
            if (lane.Trial.Weapons.Count == 0) Logger.LogWarning($"No launch: {lane.Trial.Case.Key}, site {lane.Site.Number}, {lane.Trial.StateOfAircraft}");
            if (lane.Trial.UnexpectedEnd != null) Logger.LogWarning($"Target destroyed without a hit: {lane.Trial.Case.Key}, site {lane.Site.Number}, {lane.Trial.UnexpectedEnd}");
            results.Write(lane.Trial);
            lane.Trial.Remove();
            lane.Trial = null;
            lane.NextStart = Time.timeSinceLevelLoad + Pause;
            trials++;
        }

        private void Report()
        {
            if (Time.realtimeSinceStartup < nextReport) return;
            nextReport = Time.realtimeSinceStartup + ReportInterval;
            Logger.LogInfo($"{trials} trials done, {lanes.Sum(l => l.Cases.Count)} to do, game time {Time.timeSinceLevelLoad:0} s, real time {Time.realtimeSinceStartup:0} s");
        }

        private void Finish()
        {
            finished = true;
            Logger.LogInfo($"Finished: {trials} trials, {lanes.Sum(l => l.Cases.Count)} to do");
            Application.Quit();
        }
    }
}
