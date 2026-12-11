using System.Collections;
using System.IO;
using NetRunner.Core;
using NetRunner.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NetRunner.Menu.Tests
{
    /// <summary>Drive the real LATCH input owner and capture the hospital's physical panel in PlayMode.</summary>
    public sealed class LatchWorkspaceTests
    {
        private const string Output = "Logs/Latch";
        private const float Timeout = 6;
        private Keyboard keyboard;
        private LatchViewmodel latch;
        private FirstPersonController player;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode routing;

        [UnitySetUp]
        public IEnumerator StartHospital()
        {
            background = InputSystem.settings.backgroundBehavior;
            routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            yield return SceneManager.LoadSceneAsync("Hospital_Exploration", LoadSceneMode.Single);
            player = Object.FindAnyObjectByType<FirstPersonController>();
            player.GetComponent<HospitalInteraction>().enabled = false;
            player.enabled = false;
            latch = player.GetComponent<LatchViewmodel>();
            yield return null;
            Assert.That(latch.Workspace, Is.Not.Null);
            yield return Press(Key.Q);
            yield return Reach(LatchPhase.Ready);
        }

        [TearDown]
        public void RestoreInput()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
        }

        [UnityTest]
        public IEnumerator HomeAndEveryLauncherEntryRunOnTheActualDisplay()
        {
            Assert.That(latch.Workspace.Current, Is.EqualTo("lock"));
            yield return Capture("lock");
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("home"));
            yield return Capture("home");
            string[] apps =
            {
                "home", "missions", "map", "scan", "net", "access", "term", "cctv", "mail",
                "files", "intel", "kit", "diag", "env", "tools", "settings", "log"
            };
            for (int i = 0; i < apps.Length; i++)
            {
                yield return Press(Key.Tab);
                if (i > 0)
                {
                    yield return Press(Key.DownArrow);
                }

                yield return Press(Key.Enter);
                Assert.That(latch.Workspace.Current, Is.EqualTo(apps[i]));
                yield return Capture(apps[i]);
            }
        }

        [UnityTest]
        public IEnumerator ScansReachFilesAndSleepPreservesTheCurrentPage()
        {
            yield return Press(Key.Enter);
            yield return Press(Key.F6);
            Assert.That(latch.Workspace.Current, Is.EqualTo("scan"));
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Book.Files[0].Folder, Is.EqualTo("Mérés"));
            yield return Press(Key.F7);
            Assert.That(latch.Workspace.Current, Is.EqualTo("files"));
            yield return Press(Key.R);
            yield return Reach(LatchPhase.Stowed);
            yield return Press(Key.Q);
            yield return Reach(LatchPhase.Ready);
            Assert.That(latch.Workspace.Current, Is.EqualTo("files"));
            yield return Press(Key.Insert);
            Assert.That(latch.Editing, Is.True);
            yield return Press(Key.Q);
            Assert.That(latch.Current, Is.EqualTo(LatchPhase.Ready));
            yield return Press(Key.Escape);
            Assert.That(latch.Editing, Is.False);
        }

        [UnityTest]
        public IEnumerator QuickPanelLauncherSearchAndTheCameraGridRespectTheWorldGrant()
        {
            yield return Press(Key.PageUp);
            Assert.That(latch.MagnifiedSurface, Is.SameAs(latch.GetComponent<LatchScreen>().Surface));
            yield return Press(Key.Enter);
            yield return Press(Key.F1);
            Assert.That(latch.Workspace.Current, Is.EqualTo("quick"));
            yield return Press(Key.End);
            Assert.That(latch.Workspace.Current, Is.EqualTo("alerts"));
            yield return Press(Key.Tab);
            yield return Capture("apps");
            yield return Press(Key.Insert);
            yield return Type("cctv");
            Assert.That(latch.Workspace.Current, Is.EqualTo("search"));
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("cctv"));
            Assert.That(latch.CctvAvailable, Is.False);
            SecurityCctv network = Object.FindAnyObjectByType<SecurityCctv>();
            network.Unlock();
            yield return new WaitForSecondsRealtime(.4f);
            yield return Capture("channels");
            yield return Press(Key.Enter);
            Assert.That(network.Watching, Is.True);
            yield return Press(Key.Space);
            Assert.That(latch.Workspace.Book.History[0].Folder, Is.EqualTo("CCTV"));
            yield return Press(Key.R);
            yield return Reach(LatchPhase.Stowed);
            Assert.That(network.Watching, Is.False);
        }

        [UnityTest]
        public IEnumerator TerminalCommandsCreateLocalRecordsWithoutGrantingAccess()
        {
            yield return Press(Key.Enter);
            yield return Press(Key.Tab);
            for (int i = 0; i < 6; i++)
            {
                yield return Press(Key.DownArrow);
            }

            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("term"));
            yield return Press(Key.Enter);
            yield return Type("scan");
            Assert.That(latch.Workspace.Book.Files[0].Folder, Is.EqualTo("Mérés"));
            yield return Press(Key.Enter);
            yield return Type("cd files");
            yield return Press(Key.Enter);
            yield return Type("cat 1");
            Assert.That(latch.Workspace.Current, Is.EqualTo("file"));
            Assert.That(latch.CctvAvailable, Is.False);
        }

        [UnityTest]
        public IEnumerator SurveyingReceptionOnlyAddsTheRoomUnderfootAndAllowsALocalWaypoint()
        {
            Assert.That(latch.Workspace.Book.Rooms, Is.Empty);
            player.Warp(new Vector3(-1, .04f, -8.7f), Quaternion.identity);
            Physics.SyncTransforms();
            for (int i = 0; i < 10; i++)
            {
                player.Move(Vector3.zero, false, .05f);
            }

            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(latch.Workspace.Book.Rooms.Count, Is.EqualTo(1));
            yield return Press(Key.Enter);
            yield return Press(Key.F5);
            Assert.That(latch.Workspace.Current, Is.EqualTo("map"));
            yield return Press(Key.UpArrow);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Book.Waypoint, Is.EqualTo(latch.Workspace.Book.Rooms[0]));
            Assert.That(latch.CctvAvailable, Is.False);
            yield return Capture("reception");
        }

        [UnityTest]
        public IEnumerator NotesAreVisibleInSearchAndTheTimerKeepsRunningWhenStowed()
        {
            yield return Press(Key.Enter);
            yield return Press(Key.Insert);
            yield return Type("tools");
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("tools"));
            yield return Press(Key.Enter);
            yield return Type("A17");
            Assert.That(latch.Workspace.Book.Files[0].Body, Is.EqualTo("A17"));
            yield return Press(Key.Insert);
            yield return Type("A17");
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("file"));
            latch.Workspace.Book.Timer = .5f;
            yield return Press(Key.R);
            yield return Reach(LatchPhase.Stowed);
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(latch.Workspace.Book.Timer, Is.Zero);
            Assert.That(latch.Workspace.Book.History[0].Folder, Is.EqualTo("Időzítő"));
        }

        [UnityTest]
        public IEnumerator TheServiceInboxNeedsAConnectionAndCreatesOneSurveyWhenOnline()
        {
            yield return Press(Key.Enter);
            yield return Press(Key.Insert);
            yield return Type("mail");
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Current, Is.EqualTo("mail"));
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Book.HasSurvey, Is.False);
            Assert.That(latch.Workspace.Current, Is.EqualTo("net"));
            Object.FindAnyObjectByType<SecurityCctv>().Unlock();
            yield return new WaitForSecondsRealtime(2);
            yield return Press(Key.Backspace);
            yield return Press(Key.Enter);
            Assert.That(latch.Workspace.Book.HasSurvey, Is.True);
            Assert.That(latch.Workspace.Current, Is.EqualTo("missions"));
            Assert.That(latch.Workspace.Book.Files[0].Folder, Is.EqualTo("Üzenet"));
            Assert.That(latch.Workspace.Book.Files[1].Folder, Is.EqualTo("Kimenő"));
        }

        [UnityTest]
        public IEnumerator QuickBrightnessIsWrittenInTheTestProfileAndCyclesBackToFull()
        {
            string path = Path.Combine(player.Preferences.ProfileDirectory, "latch-07.json");
            Assert.That(Path.GetFullPath(path), Does.Contain("Logs"));
            yield return Press(Key.Enter);
            yield return Press(Key.F1);
            yield return Press(Key.Enter);
            Assert.That(File.ReadAllText(path), Does.Contain("\"brightness\":90"));
            for (int i = 0; i < 5; i++)
            {
                yield return Press(Key.Enter);
            }

            Assert.That(File.ReadAllText(path), Does.Contain("\"brightness\":100"));
        }

        private IEnumerator Type(string value)
        {
            Assert.That(latch.Editing, Is.True);
            foreach (char character in value)
            {
                InputSystem.QueueTextEvent(keyboard, character);
            }

            yield return null;
            yield return Press(Key.Enter);
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            latch.ReadInput(keyboard, null);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private IEnumerator Reach(LatchPhase phase)
        {
            float until = Time.realtimeSinceStartup + Timeout;
            while (latch.Current != phase && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            Assert.That(latch.Current, Is.EqualTo(phase));
            yield return null;
        }

        private IEnumerator Capture(string label)
        {
            yield return new WaitForSecondsRealtime(.18f);
            Directory.CreateDirectory(Output);
            RenderTexture panel = latch.GetComponent<LatchScreen>().Surface;
            Assert.That(panel.IsCreated(), Is.True);
            Save(panel, label);
            if (label == "home")
            {
                var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var request = new RenderPipeline.StandardRequest { destination = target };
                if (RenderPipeline.SupportsRenderRequest(player.Eyes, request))
                {
                    RenderPipeline.SubmitRenderRequest(player.Eyes, request);
                    Save(target, "hospital");
                }

                target.Release();
                Object.Destroy(target);
            }
        }

        private static void Save(RenderTexture target, string label)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(Output, label + ".png"), image.EncodeToPNG());
            Object.Destroy(image);
        }
    }
}
