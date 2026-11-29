using NetRunner.SceneBuilding.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NetRunner.World.Editor
{
    /// <summary>
    /// Gives the hospital's renderers that were set to Force No Motion Camera
    /// Motion Only instead (#36, 2026-11-29). HDRP drew those renderers (the
    /// building and grounds) a second time whenever motion vectors were on,
    /// only to write zero motion. <see cref="HospitalImporter"/> sets Camera
    /// Motion Only on a new scene; this step brings a scene built before that
    /// in line without rebuilding it and its lighting bake. Runs headless with
    /// <c>-executeMethod NetRunner.World.Editor.HospitalMotionVectors.Apply</c>.
    /// </summary>
    public static class HospitalMotionVectors
    {
        /// <summary>Switches the hospital scene's Force No Motion renderers to Camera Motion Only and saves the scene.</summary>
        [MenuItem("NET.runner-92/Static meshes: camera motion only")]
        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(HospitalAssets.ScenePath);
            int changed = 0;
            foreach (MeshRenderer renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (renderer.motionVectorGenerationMode != MotionVectorGenerationMode.ForceNoMotion)
                {
                    continue;
                }

                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                changed++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"NET92 MOTION VECTORS | {changed} renderers now use camera motion only");
        }
    }
}
