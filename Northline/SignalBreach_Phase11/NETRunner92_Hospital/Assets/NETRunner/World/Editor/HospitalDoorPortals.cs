using System;
using System.Collections.Generic;
using System.Linq;
using NetRunner.SceneBuilding.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NetRunner.World.Editor
{
    /// <summary>
    /// Puts an occlusion portal in each hospital doorway (#99). The doors
    /// move, so the occlusion bake leaves every doorway as a hole; a portal
    /// is a doorway-sized box in the bake that <see cref="HospitalDoor"/>
    /// closes while the door is shut, so the room behind it is not drawn. A
    /// door with a see-through leaf gets none: the room behind it can be
    /// seen through the glass. The leaves themselves are never culled, or a
    /// closed portal would hide the door it stands in.
    /// <see cref="HospitalSystemsBuilder"/> adds the
    /// portals to a new scene; <see cref="Apply"/> brings the saved scene in
    /// line without rebuilding it and its lighting bake.
    /// </summary>
    public static class HospitalDoorPortals
    {
        private const string FrameSuffix = "_Frame";
        private const string OpenProperty = "m_Open";
        private const string CenterProperty = "m_Center";
        private const string SizeProperty = "m_Size";

        /// <summary>
        /// Gives <paramref name="door"/> a closed portal the size of its
        /// <paramref name="frame"/>, unless a leaf is see-through, and keeps
        /// its leaves out of occlusion culling. Returns whether it has a portal.
        /// </summary>
        public static bool Add(HospitalDoor door, Bounds frame)
        {
            MeshRenderer[] leaves = door.GetComponentsInChildren<MeshRenderer>(true);
            if (leaves.Any(HospitalOcclusion.IsSeenThrough))
            {
                return false;
            }

            // A shut leaf stands a little off the frame's centre, so from one side it
            // is behind the closed portal: the portal would hide the door itself, and
            // the room behind, seen through other openings, would show through it
            // (the research barrier's leaves are 12-26 cm behind). Leaves are always
            // drawn when on screen; walls still hide everything else.
            foreach (MeshRenderer leaf in leaves)
            {
                leaf.allowOcclusionWhenDynamic = false;
            }

            Transform root = door.transform;
            OcclusionPortal portal = door.GetComponent<OcclusionPortal>();
            if (!portal)
            {
                portal = door.gameObject.AddComponent<OcclusionPortal>();
            }

            // The door's root turns only about the vertical in quarter turns, so the
            // frame's world box maps onto the root's axes exactly.
            Vector3 size = root.InverseTransformVector(frame.size);
            var serialized = new SerializedObject(portal);
            Property(serialized, OpenProperty).boolValue = false;
            Property(serialized, CenterProperty).vector3Value = root.InverseTransformPoint(frame.center);
            Property(serialized, SizeProperty).vector3Value = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            serialized.ApplyModifiedPropertiesWithoutUndo();
            door.UsePortal(portal);
            return true;
        }

        /// <summary>
        /// Adds the portals to the saved hospital scene's doors, saves it and
        /// bakes the occlusion data again with them. Runs headless with
        /// <c>-executeMethod NetRunner.World.Editor.HospitalDoorPortals.Apply</c>.
        /// </summary>
        [MenuItem("NET.runner-92/Occlusion portals in the doorways")]
        public static void Apply()
        {
            Scene scene = EditorSceneManager.OpenScene(HospitalAssets.ScenePath);
            Transform model = GameObject.Find(HospitalHierarchy.ImportedEnvironment).transform.Find(HospitalHierarchy.Hospital);
            Transform doors = GameObject.Find(HospitalHierarchy.Systems).transform.Find(HospitalHierarchy.Doors);
            Dictionary<string, MeshRenderer> geometry = model.GetComponentsInChildren<MeshRenderer>(true).ToDictionary(r => r.name);
            int portals = 0;
            int seenThrough = 0;
            foreach (HospitalDoor door in doors.GetComponentsInChildren<HospitalDoor>(true))
            {
                if (!geometry.TryGetValue(door.name + FrameSuffix, out MeshRenderer frame))
                {
                    throw new InvalidOperationException($"The door {door.name} has no frame in the imported model.");
                }

                if (Add(door, frame.bounds))
                {
                    portals++;
                }
                else
                {
                    seenThrough++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"NET92 PORTALS | {portals} doorways with a portal | {seenThrough} see-through doors without one");
            HospitalOcclusion.Bake();
        }

        private static SerializedProperty Property(SerializedObject serialized, string name)
        {
            return serialized.FindProperty(name)
                ?? throw new InvalidOperationException($"OcclusionPortal has no serialized {name} in this Unity version.");
        }
    }
}
