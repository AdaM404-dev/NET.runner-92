using System.Collections;
using System.Linq;
using NetRunner.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NetRunner.World.Tests
{
    /// <summary>
    /// PlayMode tests of the occlusion portals in the hospital's doorways
    /// (#99), on the saved scene. A shut door hides the room behind it like a
    /// wall; its portal opens the moment the door is asked to open, before a
    /// leaf moves, so no room pops in, and closes only once the leaves are
    /// shut again. A door with a see-through leaf has none, because the room
    /// behind it shows through the glass. A closed portal must not hide its
    /// own door: shut leaves stand a little behind it from one side.
    /// </summary>
    public sealed class DoorPortalTests
    {
        private const string HospitalScene = "Hospital_Exploration";
        private const string DoorsPath = "Hospital systems — circulation and patrols/Doors";
        private const int StartupFrames = 3;
        private const int HospitalDoors = 108;
        private const float PartWay = .1f;
        private const float LongerThanAnyDoor = 1f;

        // A surface the camera sees through: HDRP's transparent surface type or alpha clipping.
        private const string SurfaceTypeProperty = "_SurfaceType";
        private const string AlphaClipProperty = "_AlphaCutoffEnable";

        private HospitalDoor[] doors;
        private FirstPersonController player;

        [UnitySetUp]
        public IEnumerator LoadTheHospital()
        {
            yield return SceneManager.LoadSceneAsync(HospitalScene, LoadSceneMode.Single);
            for (int i = 0; i < StartupFrames; i++)
            {
                yield return null;
            }

            doors = GameObject.Find(DoorsPath).GetComponentsInChildren<HospitalDoor>(true);
            player = Object.FindAnyObjectByType<FirstPersonController>();
        }

        [Test]
        public void EveryDoorwayHasAPortalUnlessItsDoorCanBeSeenThrough()
        {
            string[] missing = doors.Where(door => !PortalOf(door) && !IsSeenThrough(door)).Select(door => door.name).ToArray();
            string[] needless = doors.Where(door => PortalOf(door) && IsSeenThrough(door)).Select(door => door.name).ToArray();

            Assert.That(doors, Has.Length.EqualTo(HospitalDoors));
            Assert.That(missing, Is.Empty, "Doors with no portal");
            Assert.That(needless, Is.Empty, "See-through doors that would hide the room behind them");
        }

        [Test]
        public void EveryShutDoorHidesTheRoomBehindIt()
        {
            string[] open = doors.Where(door => PortalOf(door) && PortalOf(door).open).Select(door => door.name).ToArray();

            Assert.That(doors.Any(door => PortalOf(door)), Is.True, "No door has a portal.");
            Assert.That(open, Is.Empty, "Shut doors whose portal is open");
        }

        [Test]
        public void AClosedPortalNeverHidesTheLeavesOfItsOwnDoor()
        {
            string[] culled = doors.Where(door => PortalOf(door))
                .SelectMany(door => door.GetComponentsInChildren<MeshRenderer>(true))
                .Where(leaf => leaf.allowOcclusionWhenDynamic).Select(leaf => leaf.name).ToArray();

            Assert.That(culled, Is.Empty, "Leaves that a closed portal could hide");
        }

        [Test]
        public void AskingADoorToOpenOpensItsPortalBeforeALeafMoves()
        {
            HospitalDoor door = UsableDoor();

            door.Interact(player);

            Assert.That(PortalOf(door).open, Is.True);
            Assert.That(door.IsPosedShut(), Is.True, "A leaf moved before the portal opened.");
        }

        [Test]
        public void AClosingDoorKeepsItsPortalOpenUntilItsLeavesAreShut()
        {
            HospitalDoor door = UsableDoor();
            door.Interact(player);
            door.Advance(LongerThanAnyDoor);

            door.Interact(player);
            door.Advance(PartWay);
            bool openWhileClosing = PortalOf(door).open;
            door.Advance(LongerThanAnyDoor);

            Assert.That(openWhileClosing, Is.True);
            Assert.That(door.Closed, Is.True);
            Assert.That(PortalOf(door).open, Is.False);
        }

        [Test]
        public void ADoorRestoredOpenFromASaveHasItsPortalOpen()
        {
            HospitalDoor door = UsableDoor();

            door.RestoreOpen();

            Assert.That(PortalOf(door).open, Is.True);
        }

        [Test]
        public void ALiftLandingDoorOpensAndClosesItsPortalWithTheLift()
        {
            // The west lift (x < 0) works; the east lift is out of service and stays shut.
            HospitalDoor landing = doors.First(door => door.LiftOnly && door.transform.position.x < 0f && PortalOf(door));

            landing.SetLiftOpen(true);
            bool openForTheLift = PortalOf(landing).open;
            landing.SetLiftOpen(false);
            landing.Advance(LongerThanAnyDoor);

            Assert.That(openForTheLift, Is.True);
            Assert.That(PortalOf(landing).open, Is.False);
        }

        private static OcclusionPortal PortalOf(HospitalDoor door)
        {
            return door.GetComponent<OcclusionPortal>();
        }

        private static bool IsSeenThrough(HospitalDoor door)
        {
            return door.GetComponentsInChildren<MeshRenderer>(true).SelectMany(renderer => renderer.sharedMaterials)
                .Any(material => material && (IsOn(material, SurfaceTypeProperty) || IsOn(material, AlphaClipProperty)));
        }

        private static bool IsOn(Material material, string property)
        {
            return material.HasProperty(property) && material.GetFloat(property) > .5f;
        }

        private HospitalDoor UsableDoor()
        {
            return doors.First(door => !door.LiftOnly && !door.Locked && PortalOf(door));
        }
    }
}
