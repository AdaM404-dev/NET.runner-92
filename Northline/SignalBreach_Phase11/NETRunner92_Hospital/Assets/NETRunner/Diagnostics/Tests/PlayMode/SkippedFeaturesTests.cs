using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NetRunner.Diagnostics.Tests
{
    /// <summary>
    /// PlayMode tests that keep the player camera's skipped features safe to
    /// skip (#36 round 4). The camera renders without shadowmask, subsurface
    /// scattering and transmission because no light in the hospital is Mixed
    /// and no material scatters or lets light through. If new art needs one of
    /// them, these tests fail: turn the feature back on in
    /// <c>PreferencesRuntime.ApplyToCamera</c> and in <c>SecurityCctv</c>.
    /// </summary>
    public sealed class SkippedFeaturesTests
    {
        private const string HospitalScene = "Hospital_Exploration";
        private const int StartupFrames = 3;

        // HDRP Lit's material types (MaterialId): 0 is subsurface scattering, 5 is translucent.
        private const string MaterialType = "_MaterialID";
        private const int SubsurfaceScattering = 0;
        private const int Translucent = 5;

        // HDRP shaders that always scatter light or let it through.
        private static readonly string[] ScatteringShaders = { "HDRP/StackLit", "HDRP/Hair", "HDRP/Fabric", "HDRP/Eye" };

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
        public void NoLightInTheHospitalNeedsAShadowmask()
        {
            Light[] lamps = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            string[] mixed = lamps.Where(lamp => lamp.bakingOutput.lightmapBakeType == LightmapBakeType.Mixed)
                .Select(lamp => lamp.name).ToArray();

            Assert.That(lamps, Is.Not.Empty, "The hospital's lights were not found.");
            Assert.That(mixed, Is.Empty, "Mixed lights need the camera's shadowmask");
        }

        [Test]
        public void NoMaterialInTheHospitalScattersOrLetsLightThrough()
        {
            Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            string[] scattering = renderers.SelectMany(renderer => renderer.sharedMaterials)
                .Where(material => material && Scatters(material))
                .Select(material => material.name).Distinct().ToArray();

            Assert.That(renderers, Is.Not.Empty, "The hospital's renderers were not found.");
            Assert.That(scattering, Is.Empty, "Materials that need subsurface scattering or transmission");
        }

        private static bool Scatters(Material material)
        {
            if (material.shader && ScatteringShaders.Any(name => material.shader.name.StartsWith(name)))
            {
                return true;
            }

            if (!material.HasProperty(MaterialType))
            {
                return false;
            }

            int type = Mathf.RoundToInt(material.GetFloat(MaterialType));
            return type == SubsurfaceScattering || type == Translucent;
        }
    }
}
