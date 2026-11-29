using System;
using System.IO;
using NUnit.Framework.Interfaces;
using NetRunner.Settings.Tests;
using UnityEngine;
using UnityEngine.TestRunner;

[assembly: TestRunCallback(typeof(FreshProfileForTestRuns))]

namespace NetRunner.Settings.Tests
{
    /// <summary>
    /// Gives every PlayMode test run an empty profile folder under
    /// Logs/Tests/, so the tests never read the player's own settings. The
    /// editor and the built game share the persistent data folder; after
    /// Samuel played the build on High at 100% render scale,
    /// <c>QualitySwitchTests</c> failed on his saved profile (#36, 2026-11-29).
    /// The game has already read the real profile when the run starts, so
    /// this switches the shared preferences to the empty folder and reads
    /// again: the run starts on this machine's first-start defaults. At the
    /// end it points the preferences back at the profile folder and removes
    /// the empty one. Registered for the whole run (every test assembly),
    /// whichever tests are chosen.
    /// </summary>
    public sealed class FreshProfileForTestRuns : ITestRunCallback
    {
        private string folder;

        public void RunStarted(ITest testsToRun)
        {
            var preferences = Shared();
            if (!preferences)
            {
                return;
            }

            folder = Path.Combine(Application.dataPath, "..", "Logs", "Tests", "Profile-" + Guid.NewGuid().ToString("N"));
            preferences.UseProfileDirectory(folder);
            preferences.Reload();
        }

        public void RunFinished(ITestResult testResults)
        {
            var preferences = Shared();
            if (preferences)
            {
                preferences.UseProfileDirectory(null);
            }

            if (folder != null && Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }

            folder = null;
        }

        public void TestStarted(ITest test)
        {
        }

        public void TestFinished(ITestResult result)
        {
        }

        // Only a PlayMode run has a running game whose preferences the tests use.
        private static Preferences Shared()
        {
            return Application.isPlaying ? Resources.Load<Preferences>(PreferencesRuntime.ResourcePath) : null;
        }
    }
}
