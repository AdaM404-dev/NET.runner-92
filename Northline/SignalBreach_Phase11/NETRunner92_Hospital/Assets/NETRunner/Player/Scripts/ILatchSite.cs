using System.Collections.Generic;
using UnityEngine;

namespace NetRunner.Player
{
    /// <summary>Read-only survey and guarded operations supplied by the hospital run.</summary>
    public interface ILatchSite
    {
        public sealed class Zone
        {
            public Zone(string name, int floor, Rect[] tiles)
            {
                Name = name;
                Floor = floor;
                Tiles = tiles;
            }

            public string Name { get; }
            public int Floor { get; }
            public Rect[] Tiles { get; }
        }

        IReadOnlyList<Zone> Zones { get; }
        int At(Vector3 position);
        int Highest { get; }
        int LiftFloor { get; }
        bool LiftBusy { get; }
        bool Linked { get; }
        float RelayDistance { get; }
        bool CallLift(int floor);
        string DoorStatus { get; }
        bool UseDoor();
        string TargetName { get; }
    }
}
