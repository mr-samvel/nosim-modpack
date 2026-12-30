using NuclearOption.PhysicalHUD;
using UnityEngine;

namespace NOSim.Core
{
    /// <summary>
    /// The sight of a weapon on the 3D HUD. Each module draws its own sight, and Core shows it at the correct moment.
    /// Core also uses it for the symbols and the labels near the sight.
    /// </summary>
    public abstract class WeaponSight : MonoBehaviour
    {
        private static WeaponSight current;

        private WeaponRules rules;
        private bool isReady;
        private int lastFrame = -1000;
        private SightArea? labels;

        protected Aircraft aircraft;
        protected WeaponStation station;

        /// <summary>The sight that the player sees now for this weapon, or null.</summary>
        internal static WeaponSight Of(WeaponRules rules) =>
            current != null && current.rules == rules && Time.frameCount - current.lastFrame <= 1 ? current : null;

        /// <summary>The sight on this part of the HUD. It is made at its first use.</summary>
        public static T On<T>(GameObject hudPart) where T : WeaponSight => hudPart.TryGetComponent(out T sight) ? sight : hudPart.AddComponent<T>();

        internal void Show(Aircraft player, WeaponStation weaponStation, WeaponRules weaponRules)
        {
            if (!isReady) isReady = Create(weaponRules);
            if (!isReady) return;
            aircraft = player;
            station = weaponStation;
            rules = weaponRules;
            current = this;
            lastFrame = Time.frameCount;
            Area = labels = null;
            DrawSight(weaponRules);
        }

        /// <summary>Makes the parts of the sight. Returns false if the HUD is not ready.</summary>
        protected abstract bool Create(WeaponRules weaponRules);

        /// <summary>Called in each frame while the player selects the weapon.</summary>
        protected abstract void DrawSight(WeaponRules weaponRules);

        // ---- For the HUD of Core ----

        /// <summary>CORE-39: null if the units near the sight must stay in groups.</summary>
        internal SightArea? Area { get; private set; }

        /// <summary>The launch text of the sight, for example the reason why the player does not see it.</summary>
        public virtual LaunchCue Cue => LaunchCue.None;

        /// <summary>The symbol of a selected target that the weapon cannot reach now is dim.</summary>
        public virtual bool IsOutOfReach(Unit target) => false;

        /// <summary>CORE-41: the label of a target at this position covers the sight.</summary>
        internal bool IsUnderLabel(Vector3 position) => labels.HasValue && labels.Value.IsNear(position, 1f);

        protected void SetArea(in SightArea area) => Area = area;

        /// <param name="direction">From the aircraft to the center of the sight.</param>
        /// <param name="angle">Degrees from the center.</param>
        protected void HideLabels(Vector3 direction, float angle) => labels = new SightArea(aircraft.transform.position, direction, angle, 0f);

        /// <summary>The angle of a distance on the HUD, in degrees.</summary>
        protected static float AngleOf(float hudUnits) => Mathf.Atan(hudUnits / SceneSingleton<PhysicalHUDRoot>.i.BaseCollimationDistance) * Mathf.Rad2Deg;
    }
}
