using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NetRunner.Diagnostics.Tests
{
    /// <summary>
    /// PlayMode test of the hospital's motion vector modes (#36, 2026-11-29).
    /// HDRP draws every renderer set to Force No Motion a second time, in the
    /// object motion vector pass, only to write zero motion, and that zero
    /// tells STP and TAA the surface stays put on screen while the camera
    /// turns. The building and grounds never move, so they use Camera Motion
    /// Only: HDRP derives their motion from the camera alone and draws them
    /// once. What moves (doors, the lift, the K-7s) uses Per Object Motion.
    /// </summary>
    public sealed class MotionVectorModeTests
    {
        private const string HospitalScene = "Hospital_Exploration";
        private const int StartupFrames = 3;

        [UnitySetUp]
        public IEnumerator LoadTheHospital()
        {
            yield return SceneManager.LoadSceneAsync(HospitalScene, LoadSceneMode.Single);
            for (int i = 0; i < StartupFrames; i++)
            {
                yield return null;
            }
        }

        [Test]
        public void NoRendererInTheHospitalForcesZeroMotion()
        {
            MeshRenderer[] renderers = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            string[] forced = renderers.Where(renderer => renderer.motionVectorGenerationMode == MotionVectorGenerationMode.ForceNoMotion)
                .Select(renderer => renderer.name).ToArray();

            Assert.That(renderers, Is.Not.Empty, "The hospital's renderers were not found.");
            Assert.That(forced, Is.Empty, $"{forced.Length} renderers are drawn again only to write zero motion");
        }
    }
}
