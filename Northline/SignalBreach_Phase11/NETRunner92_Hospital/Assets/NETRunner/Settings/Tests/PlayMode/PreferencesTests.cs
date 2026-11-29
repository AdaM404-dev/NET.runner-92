using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NetRunner.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace NetRunner.Settings.Tests
{
    /// <summary>
    /// PlayMode tests of the preferences (Phase 11 settings): the defaults
    /// without a file, saving and reading back, repairing values the menu
    /// cannot produce, F2's level choice without saving, and the runtime
    /// applying a previewed quality level. Files go to Logs/Tests only.
    /// </summary>
    public sealed class PreferencesTests
    {
        private string folder;
        private int levelBefore;

        [SetUp]
        public void UseAnEmptyFolder()
        {
            folder = Path.Combine(Application.dataPath, "..", "Logs", "Tests", "Preferences-" + Guid.NewGuid().ToString("N"));
            levelBefore = QualitySettings.GetQualityLevel();
        }

        [TearDown]
        public void RemoveFolder()
        {
            QualitySettings.SetQualityLevel(levelBefore, true);
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        // Samuel's decision of 2026-11-26 (#36): Low with a 50% render scale on
        // integrated graphics, Medium with 67% otherwise. Samuel's decision of
        // 2026-11-28 (#36 round 4): 30 FPS on integrated graphics, 60 otherwise;
        // he approved changing this test from its earlier 60 FPS everywhere.
        [Test]
        public void WithoutAFileTheDefaultsFitTheGraphicsWithThirtyFpsOnIntegratedGraphics()
        {
            bool integrated = GraphicsHardware.IsIntegrated(SystemInfo.graphicsDeviceName);
            int preset = integrated ? QualityPreset.Low : QualityPreset.Medium;

            var preferences = Loaded();

            Assert.That(preferences.Active.Preset, Is.EqualTo(preset));
            Assert.That(preferences.Active.Quality, Is.EqualTo(preset));
            Assert.That(preferences.Active.RenderScale, Is.EqualTo(integrated ? 50 : 67));
            Assert.That(preferences.Active.FrameLimit, Is.EqualTo(integrated ? 30 : 60));
            Assert.That(preferences.Active.FieldOfView, Is.EqualTo(68f));
        }

        [Test]
        public void ACommittedChoiceIsReadBackOnTheNextStart()
        {
            var preferences = Loaded();
            var next = preferences.Saved.Copy();
            next.Master = .4f;

            bool saved = preferences.Commit(next, out _);
            var restarted = Loaded();

            Assert.That(saved, Is.True);
            Assert.That(restarted.Saved.Master, Is.EqualTo(.4f).Within(1e-4f));
        }

        [Test]
        public void ValuesTheMenuCannotProduceAreRepairedOnLoad()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"), "{\"version\":1,\"fov\":400,\"frameLimit\":75}");

            var preferences = Loaded();

            Assert.That(preferences.Saved.FieldOfView, Is.EqualTo(100f));
            Assert.That(preferences.Saved.FrameLimit, Is.EqualTo(60));
        }

        [Test]
        public void SelectingALevelWithoutSavingAppliesItsPresetOnlyForThisRun()
        {
            var preferences = Loaded();
            int start = preferences.Saved.Preset;

            // High differs from every first-start preset (Low or Medium).
            preferences.SelectLevel(QualityPreset.High, false);

            Assert.That(preferences.Active.Quality, Is.EqualTo(2));
            Assert.That(preferences.Active.RenderScale, Is.EqualTo(100));
            Assert.That(preferences.Saved.Preset, Is.EqualTo(start));
            Assert.That(File.Exists(Path.Combine(folder, "settings.json")), Is.False);
        }

        [Test]
        public void APreviewIsAnnounced()
        {
            var preferences = Loaded();
            int changes = 0;
            preferences.Changed += () => changes++;

            preferences.Preview(preferences.Saved.Copy());

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void LoadingAnExistingProfileKeepsItsSelectedPresetAndFrameLimit()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "settings.json"),
                "{\"version\":1,\"preset\":2,\"quality\":2,\"renderScale\":100,\"frameLimit\":120}");

            var preferences = Loaded();

            Assert.That(preferences.Saved.Preset, Is.EqualTo(QualityPreset.High));
            Assert.That(preferences.Saved.RenderScale, Is.EqualTo(100));
            Assert.That(preferences.Saved.FrameLimit, Is.EqualTo(120));
        }

        [UnityTest]
        public IEnumerator TheRuntimeSwitchesToThePreviewedQualityLevel()
        {
            // The game's own preferences asset, which the runtime created at start applies.
            var shared = Resources.Load<Preferences>(PreferencesRuntime.ResourcePath);
            var low = shared.Active.Copy();
            low.SetPreset(QualityPreset.Low);

            shared.Preview(low);
            yield return null;
            int level = QualitySettings.GetQualityLevel();
            shared.Preview(shared.Saved);

            Assert.That(level, Is.EqualTo(0));
        }

        private Preferences Loaded()
        {
            var preferences = ScriptableObject.CreateInstance<Preferences>();
            preferences.UseProfileDirectory(folder);
            preferences.Load();
            return preferences;
        }
    }
}
