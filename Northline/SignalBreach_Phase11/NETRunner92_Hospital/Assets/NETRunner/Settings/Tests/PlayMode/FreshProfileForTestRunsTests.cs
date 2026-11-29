using System;
using System.IO;
using NUnit.Framework;
using NetRunner.Core;
using UnityEngine;

namespace NetRunner.Settings.Tests
{
    /// <summary>
    /// PlayMode tests of the test runs' own profile (Samuel's decision of
    /// 2026-11-29): during a run the game reads its settings from an empty
    /// folder under Logs/Tests/, never from the player's profile, so it starts
    /// on this machine's first-start defaults; and reading the settings again
    /// from another folder keeps the game's subscribers. Files go to Logs/Tests only.
    /// </summary>
    public sealed class FreshProfileForTestRunsTests
    {
        private string folder;

        [SetUp]
        public void UseAnEmptyFolder()
        {
            folder = Path.Combine(Application.dataPath, "..", "Logs", "Tests", "Reload-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void RemoveFolder()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void DuringATestRunTheGameReadsItsSettingsFromAFolderUnderLogsTests()
        {
            var shared = Resources.Load<Preferences>(PreferencesRuntime.ResourcePath);
            string logsTests = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Tests")) + Path.DirectorySeparatorChar;

            Assert.That(Path.GetFullPath(shared.ProfileDirectory), Does.StartWith(logsTests));
        }

        [Test]
        public void DuringATestRunTheGameStartsOnThisMachinesFirstStartDefaults()
        {
            var shared = Resources.Load<Preferences>(PreferencesRuntime.ResourcePath);

            Assert.That(shared.Saved.Preset, Is.EqualTo(Preferences.FirstStartPreset));
            Assert.That(shared.Saved.FrameLimit, Is.EqualTo(Preferences.FirstStartFrameLimit));
        }

        [Test]
        public void ReloadingFromAnEmptyFolderPutsTheDefaultsInEffectAndKeepsTheSubscribers()
        {
            var preferences = ScriptableObject.CreateInstance<Preferences>();
            preferences.UseProfileDirectory(Path.Combine(folder, "player"));
            preferences.Load();
            // High is never a first-start preset (Low or Medium), so the player's file differs from the defaults.
            Assert.That(preferences.Commit(GamePreferences.CreateDefault(QualityPreset.High), out _), Is.True);
            int changes = 0;
            preferences.Changed += () => changes++;

            preferences.UseProfileDirectory(Path.Combine(folder, "empty"));
            preferences.Reload();

            Assert.That(changes, Is.EqualTo(1));
            Assert.That(preferences.Saved.Preset, Is.EqualTo(Preferences.FirstStartPreset));
            Assert.That(preferences.Active.Preset, Is.EqualTo(Preferences.FirstStartPreset));
            UnityEngine.Object.Destroy(preferences);
        }
    }
}
