using System.Globalization;
using System.IO;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>Writes the flight of each weapon to a CSV file, to find out why it misses.</summary>
    internal static class Trace
    {
        private const string Header = "case,site,time_s,distance_m,speed,altitude,mach_target,target_altitude,angle_from_nose,aspect,target_throttle,target_heat,seeker,has_target,engine";
        private const float Interval = 0.5f;

        private static StreamWriter file;

        internal static bool IsOn => file != null;

        internal static void Start(string path)
        {
            file = new StreamWriter(path) { AutoFlush = true };
            file.WriteLine(Header);
        }

        internal static void Write(Trial trial, Trial.Weapon weapon, Unit target)
        {
            if (file == null || target == null || Time.timeSinceLevelLoad < weapon.NextTrace) return;
            weapon.NextTrace = Time.timeSinceLevelLoad + Interval;
            Missile missile = weapon.Missile;
            Vector3 way = target.transform.position - missile.transform.position;
            float heat = target.HasIRSignature() && !target.GetIRSource().flare ? target.GetIRSource().intensity : 0f;
            object[] cells =
            {
                trial.Case.Key, trial.Site.Number, Time.timeSinceLevelLoad - weapon.Launched, way.magnitude, missile.speed, missile.GlobalPosition().y, target.speed, target.GlobalPosition().y,
                Vector3.Angle(way, missile.transform.forward), Vector3.Angle(way, target.transform.forward), (target as Aircraft)?.GetInputs().throttle ?? 0f, heat,
                missile.seekerMode, !missile.targetID.NotValid, missile.EngineOn()
            };
            file.WriteLine(string.Join(",", System.Array.ConvertAll(cells, cell => cell is float number ? number.ToString("0.0#", CultureInfo.InvariantCulture) : cell.ToString())));
        }
    }
}