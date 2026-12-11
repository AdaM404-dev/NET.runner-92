using System;
using System.Collections.Generic;
using NetRunner.Player;
using NetRunner.World;
using UnityEngine;

namespace NetRunner.Menu
{
    /// <summary>Adapts the run's existing scene references without introducing a Player to World dependency.</summary>
    internal sealed class HospitalSurvey : ILatchSite
    {
        private readonly FirstPersonController player;
        private readonly HospitalInteraction interaction;
        private readonly StairAccess stairs;
        private readonly HospitalLift lift;
        private readonly LatchRelay relay;
        private readonly HospitalRoomSchedule schedule;
        private readonly List<ILatchSite.Zone> zones = new List<ILatchSite.Zone>();

        public HospitalSurvey(FirstPersonController player, HospitalInteraction interaction, StairAccess stairs,
            HospitalLift lift, LatchRelay relay, HospitalRoomSchedule schedule)
        {
            this.player = player;
            this.interaction = interaction;
            this.stairs = stairs;
            this.lift = lift;
            this.relay = relay;
            this.schedule = schedule;
            if (schedule?.Rooms == null)
            {
                return;
            }

            foreach (HospitalRoomSchedule.Room room in schedule.Rooms)
            {
                Rect[] tiles = Array.ConvertAll(room.Tiles, t => Rect.MinMaxRect(t.X0, t.Z0, t.X1, t.Z1));
                zones.Add(new ILatchSite.Zone(room.Name, room.Floor, tiles));
            }
        }

        public IReadOnlyList<ILatchSite.Zone> Zones => zones;
        public int Highest => stairs ? stairs.Highest : 0;
        public int LiftFloor => lift ? lift.Floor : -1;
        public bool LiftBusy => lift && lift.Busy;
        public bool Linked => relay && relay.Linked;
        public float RelayDistance => relay ? Vector3.Distance(player.transform.position, relay.transform.position) : float.PositiveInfinity;
        public string DoorStatus => interaction.Target is HospitalDoor door ? door.Prompt.Text : null;
        public string TargetName => interaction.Target switch
        {
            HospitalDoor door => door.name,
            HospitalLiftButton _ => "Lift • " + interaction.Target.Prompt.Text,
            LatchRelay _ => "Szervizrelé",
            ReceptionSecurityTerminal _ => "Recepció • CCTV",
            _ => BreachTargets.Alive(interaction.BreachTarget) ? "K-7" : null
        };

        public int At(Vector3 position)
        {
            HospitalRoomSchedule.Room room = schedule?.At(position);
            return room != null ? Array.IndexOf(schedule.Rooms, room) : -1;
        }

        public bool CallLift(int floor) => lift && !lift.PlayerInside && floor >= 0 && floor <= Highest && lift.Request(floor, false);

        public bool UseDoor()
        {
            if (interaction.TargetInView() is not HospitalDoor door || door != interaction.Target as HospitalDoor
                || door.Locked || door.LiftOnly || !door.Prompt.Action.HasValue)
            {
                return false;
            }

            string before = door.Prompt.Text;
            door.Interact(player);
            return door.Prompt.Text != before;
        }
    }
}
