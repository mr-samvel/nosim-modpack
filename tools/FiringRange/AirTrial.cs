using System.Collections.Generic;
using System.Linq;
using NOSim.Tools;
using UnityEngine;

namespace NOSim.FiringRange
{
    /// <summary>An attack on an aircraft in flight.</summary>
    internal sealed class AirTrial : Trial
    {
        private const float Height = 4000f, Speed = 250f, HelicopterHeight = 1000f, HelicopterSpeed = 50f;
        private const float JammerTime = 8f, TurnTime = 10f; // Seconds before the impact. AI pilots start the jammer at the same time.
        private const float TurnRate = 0.27f;                // Radians per second. This is 7 g at 900 km/h.
        private const float ReactTime = 5f;                  // Seconds before the impact: flares and low power in the matrix
        private const float AimRate = 0.4f;                  // Radians per second, for the launch aircraft
        private const string InfraredThreat = "IR";          // The game uses this name for the seeker type.

        private readonly AirCase test;
        private readonly Aircraft enemy;
        private readonly Rails enemyRails;
        private readonly float launchTime;
        private readonly int flaresAtStart;
        private bool aiFlies;

        private float strongestJamming;
        private int flaresUsed;

        internal override IEnumerable<object> ExtraValues => new object[] { test.Aspect, test.RangePercent, flaresUsed, strongestJamming };

        protected override float ArriveDistance => 20f;
        protected override float Settle => 8f;
        internal override bool UnitsCanShoot => false;

        /// <summary>An aircraft without a wing continues to exist for some time, but the attack was successful.</summary>
        protected override bool TargetIsDown => base.TargetIsDown || enemy.partLookup.Any(p => p == null || p.IsDetached());

        internal AirTrial(AirCase test, Site site, FactionHQ attackers, FactionHQ defenders) : base(test, site, attackers)
        {
            this.test = test;
            launchTime = Now + RunIn;
            bool helicopter = test.Munition.Helicopter;
            Vector3 middle = site.Center + Vector3.up * (helicopter ? HelicopterHeight : Height);
            Vector3 half = site.Forward * (test.Munition.Distance * test.RangePercent / 100f / 2f);
            Vector3 heading = test.Aspect == Aspect.HeadOn ? -site.Forward : test.Aspect == Aspect.Beam ? site.Right : site.Forward;
            float speed = test.TargetIsHelicopter ? HelicopterSpeed : Speed;

            enemy = SpawnAircraft(test.TargetPlane, defenders, middle + half - heading * speed * RunIn, heading, speed);
            TargetUnits.Add(enemy);
            enemyRails = Rails.Attach(enemy, heading, speed);
            flaresAtStart = CountFlares();
            Begin(enemy, middle - half, site.Forward, helicopter ? HelicopterSpeed : Speed);
            if (test.Aspect == Aspect.Beam) Shooter.GetComponent<Rails>().TurnRate = AimRate;
        }

        /// <summary>A target that flies across leaves the nose quickly.</summary>
        protected override Vector3? HeadingFor(Vector3 toTarget) => test.Aspect == Aspect.Beam ? toTarget.normalized : (Vector3?)null;

        protected override bool InLaunchZone(Vector3 toTarget) => Now >= launchTime;

        internal override void Step()
        {
            base.Step();
            if (Finished || TargetIsDown || Now < launchTime) return;
            strongestJamming = Mathf.Max(strongestJamming, enemy.GetECMIntensity());
            flaresUsed = flaresAtStart - CountFlares();
            Armory.RetractGear(enemy);
            Missile threat = Weapons.Where(w => !w.Done && w.Missile != null).Select(w => w.Missile).OrderBy(TimeToImpact).FirstOrDefault();
            switch (test.Defense)
            {
                case AirDefense.AiPilot:
                    if (aiFlies) return;
                    aiFlies = true;
                    enemyRails.GiveControlToPilot();
                    break;
                case AirDefense.Turn:
                    TurnInTime(threat);
                    break;
                case AirDefense.LowPower:
                    ReducePower(threat);
                    break;
                case AirDefense.FlaresLowPower:
                    ReducePower(threat);
                    UseCountermeasures(threat);
                    break;
                case AirDefense.TurnFlaresLowPower:
                    ReducePower(threat);
                    UseCountermeasures(threat);
                    TurnInTime(threat);
                    break;
                case AirDefense.TurnCountermeasures:
                    UseCountermeasures(threat);
                    TurnInTime(threat);
                    break;
                case AirDefense.Countermeasures:
                    UseCountermeasures(threat);
                    break;
            }
        }

        private int CountFlares() => enemy.GetComponentsInChildren<FlareEjector>().Sum(e => e.ammo);

        private float TimeToImpact(Missile missile)
        {
            Vector3 path = enemy.transform.position - missile.transform.position;
            float closing = Vector3.Dot(path.normalized, missile.rb.linearVelocity - enemy.rb.linearVelocity);
            return path.magnitude / Mathf.Max(closing, 1f);
        }

        private void ReducePower(Missile threat)
        {
            if (threat != null && TimeToImpact(threat) < ReactTime) enemyRails.Throttle = 0f;
        }

        private void TurnInTime(Missile threat)
        {
            if (threat != null && TimeToImpact(threat) < TurnTime) TurnAcross(threat);
        }

        private void TurnAcross(Missile missile)
        {
            Vector3 path = enemy.transform.position - missile.transform.position;
            Vector3 across = Vector3.Cross(Vector3.up, path).normalized;
            enemyRails.TurnRate = TurnRate;
            enemyRails.Heading = Vector3.Dot(across, enemyRails.Heading) < 0f ? -across : across;
        }

        private void UseCountermeasures(Missile threat)
        {
            bool active = false;
            if (threat != null)
            {
                string type = enemy.countermeasureManager.ChooseCountermeasure(threat);
                active = type == InfraredThreat ? test.Part != TestPlan.AirMatrix || TimeToImpact(threat) < ReactTime : type.Length > 0 && TimeToImpact(threat) < JammerTime;
            }
            byte? index = enemy.countermeasureManager.activeIndex;
            if (index.HasValue && enemy.countermeasureTrigger != active) enemy.Countermeasures(active, index);
        }
    }
}
