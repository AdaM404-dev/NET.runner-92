using System.Collections;
using NUnit.Framework;
using NetRunner.Core;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NetRunner.Settings.Tests
{
    /// <summary>
    /// PlayMode tests of the player camera in the real hospital (#36 round 5):
    /// it draws screen-space reflections on High only, and skips them on Low
    /// and Medium. Expected values come from Samuel's decision of 2026-11-29.
    /// Nothing is saved.
    /// </summary>
    public sealed class ReflectionsByLevelTests
    {
        private const string HospitalScene = "Hospital_Exploration";
        private const int StartupFrames = 5;

        private Preferences preferences;
        private GamePreferences before;

        [UnitySetUp]
        public IEnumerator LoadTheHospital()
        {
            preferences = Resources.Load<Preferences>(PreferencesRuntime.ResourcePath);
            before = preferences.Active.Copy();
            yield return SceneManager.LoadSceneAsync(HospitalScene, LoadSceneMode.Single);
            for (int i = 0; i < StartupFrames; i++)
            {
                yield return null;
            }
        }

        [TearDown]
        public void RestoreThePreferences()
        {
            preferences.Preview(before);
        }

        [UnityTest]
        public IEnumerator ThePlayerCameraDrawsScreenSpaceReflectionsOnlyOnHigh()
        {
            var expected = new[] { (QualityPreset.Low, false), (QualityPreset.Medium, false), (QualityPreset.High, true) };
            foreach (var (level, on) in expected)
            {
                preferences.SelectLevel(level, false);
                yield return null;

                Assert.That(preferences.PlayerCamera, Is.Not.Null, "The hospital's player camera was not found.");
                var cameraData = preferences.PlayerCamera.GetComponent<HDAdditionalCameraData>();
                Assert.That(cameraData.customRenderingSettings, Is.True, $"Level {level}");
                Assert.That(cameraData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)FrameSettingsField.SSR], Is.True,
                    $"Level {level}: SSR overridden");
                Assert.That(cameraData.renderingPathCustomFrameSettings.IsEnabled(FrameSettingsField.SSR), Is.EqualTo(on),
                    $"Level {level}: SSR on");
            }
        }
    }
}
