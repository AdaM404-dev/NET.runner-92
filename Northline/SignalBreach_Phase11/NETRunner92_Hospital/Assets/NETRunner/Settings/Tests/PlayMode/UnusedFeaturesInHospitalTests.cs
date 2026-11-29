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
    /// PlayMode tests of the player camera in the real hospital (#36 round 4):
    /// on every quality level it skips the work for features no light or
    /// material in the hospital uses (shadowmask, subsurface scattering,
    /// transmission), next to the decals, refraction and distortion it already
    /// skipped. Expected values come from Samuel's decision of 2026-11-28.
    /// Nothing is saved.
    /// </summary>
    public sealed class UnusedFeaturesInHospitalTests
    {
        private const string HospitalScene = "Hospital_Exploration";
        private const int StartupFrames = 5;

        private static readonly FrameSettingsField[] Unused =
        {
            FrameSettingsField.Shadowmask,
            FrameSettingsField.SubsurfaceScattering,
            FrameSettingsField.Transmission,
            FrameSettingsField.Decals,
            FrameSettingsField.Refraction,
            FrameSettingsField.Distortion
        };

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
        public IEnumerator ThePlayerCameraSkipsTheUnusedFeaturesOnEveryLevel()
        {
            foreach (int level in new[] { QualityPreset.Low, QualityPreset.Medium, QualityPreset.High })
            {
                preferences.SelectLevel(level, false);
                yield return null;

                Assert.That(preferences.PlayerCamera, Is.Not.Null, "The hospital's player camera was not found.");
                var cameraData = preferences.PlayerCamera.GetComponent<HDAdditionalCameraData>();
                Assert.That(cameraData.customRenderingSettings, Is.True, $"Level {level}");
                foreach (FrameSettingsField field in Unused)
                {
                    Assert.That(cameraData.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field], Is.True, $"Level {level}: {field} overridden");
                    Assert.That(cameraData.renderingPathCustomFrameSettings.IsEnabled(field), Is.False, $"Level {level}: {field} on");
                }
            }
        }
    }
}
