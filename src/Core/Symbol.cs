using UnityEngine;

namespace NOSim.Core
{
    /// <summary>The symbol of one unit. The HUD draws hundreds of units in each frame, so we do not decide again each time.</summary>
    internal sealed class Symbol
    {
        internal const float Never = -1f;

        // The decision, and the data that it used
        internal float Until = Never;
        internal int Version;
        internal bool Selected, Observed;
        internal FactionMode Mode;
        internal bool Hidden, Full, KeepBright;
        internal Body Body;
        internal TypeMark Mark;
        internal int Slice;
        internal bool NearSight;  // CORE-39
        internal bool Lased;      // CORE-25
        internal int FilledSlice; // CORE-40: the image in the impact area, or 0
        internal float Width, Size;

        // The last marker on the HUD
        internal uint Id;
        internal int Frame = -1;
        internal Vector3 Position;
        internal float LastSelected = Never;

        // The group. The leader shows the symbol, one other unit shows the number, and the HUD does not show the others.
        internal Symbol Leader, NumberCarrier, Previous;
        internal int Count = 1, NumberSlice;
        internal bool IsLeaderNow; // Only while we make the groups

        // The place on the screen, in pixels of a 1080p screen
        internal float X, Y;
        internal Vector2 Move, WantedMove;

        /// <summary>Symbols with the same key look the same (CORE-22).</summary>
        internal int Key => Slice << 4 | (int)Mode << 1 | (Observed || KeepBright ? 1 : 0);

        private bool InView => Frame >= SymbolGroups.Frame - 1;

        /// <summary>False if this unit or the leader was not in view in the last frame, or if the pilot selected the leader.</summary>
        internal bool InCorrectGroup => InView && (Leader == null || (Leader.InView && !Leader.Selected));

        /// <summary>CORE-26: the unit of the group that the next short press can select. It is the one that the pilot did not select for the longest time.</summary>
        internal bool IsNextToSelect
        {
            get
            {
                Symbol leader = Leader ?? this;
                if (leader.NumberCarrier == null) return true;
                return this == (leader.NumberCarrier.LastSelected < leader.LastSelected ? leader.NumberCarrier : leader);
            }
        }

        internal void LeaveGroup()
        {
            Leader = NumberCarrier = null;
            Count = 1;
            IsLeaderNow = false;
        }

        internal void StopMove() => Move = WantedMove = Vector2.zero;
    }
}
