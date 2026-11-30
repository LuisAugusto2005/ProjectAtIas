using System.Collections.Generic;
using System.Diagnostics;
using Atlas.Core;
using Atlas.UI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Adds the quest trail to a level scene: the <see cref="QuestTrail"/> component on the Level Session object and a
    /// baked NavMesh (<c>NavMesh (Trilha)</c>, data saved beside the scene) for it to path on. Idempotent.
    /// </summary>
    public static class QuestTrailSetup
    {
        private const string SurfaceName = "NavMesh (Trilha)";

        [MenuItem("Atlas/Quest Trail/Add To Current Scene (bake NavMesh)")]
        public static void AddToCurrentScene() => AddTo(SceneManager.GetActiveScene());

        public static void AddTo(Scene scene)
        {
            var session = Object.FindFirstObjectByType<LevelSession>();
            if (session == null)
            {
                Debug.LogWarning("[QuestTrail] no LevelSession in the scene; run the level's systems setup first.");
                return;
            }
            // Replaced, not kept: values serialized by an older version (a 25 s trail) would outlive any new default.
            if (session.TryGetComponent<QuestTrail>(out var old)) Object.DestroyImmediate(old);
            session.gameObject.AddComponent<QuestTrail>();

            Physics.SyncTransforms();
            var go = GameObject.Find(SurfaceName);
            if (go == null) go = new GameObject(SurfaceName);
            if (!go.TryGetComponent(out NavMeshSurface surface)) surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~((1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("UI")));

            // A scene being built is not saved yet, so it has no path or name: fall back to the level folder.
            // A scene mid-build has no name, so the level is recognised by the root its builder makes. Brazil was
            // missing from this list and its mesh was saved as "Scene_NavMesh.asset": a level whose root is not
            // named here silently gets the wrong file, and the trail then has no mesh to walk.
            string name = !string.IsNullOrEmpty(scene.name) ? scene.name
                : GameObject.Find("Japão") != null ? "Japan"
                : GameObject.Find("Brasil") != null ? "Brazil"
                : "Scene";
            string folder = !string.IsNullOrEmpty(scene.path) ? System.IO.Path.GetDirectoryName(scene.path).Replace('\\', '/') : "Assets/_Atlas/CulturalScenes";
            string assetPath = $"{folder}/{name}_NavMesh.asset";

            surface.navMeshData = null;
            AssetDatabase.DeleteAsset(assetPath);

            // Closed gates and triggers must not shape the mesh: the trail may lead to a gate that is still shut.
            var disabled = new List<Collider>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (c.enabled && (c.isTrigger || c is CharacterController)) disabled.Add(c);
            foreach (var gate in Object.FindObjectsByType<QuestGate>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var blockers = gate.blockers != null && gate.blockers.Length > 0 ? gate.blockers : gate.GetComponentsInChildren<Collider>();
                foreach (var c in blockers)
                    if (c != null && c.enabled && !disabled.Contains(c)) disabled.Add(c);
            }
            // The duel's walls stand in the scene but BossArena switches them off until the fight: baked in, they
            // sealed the stage off from the rest of the map and the trail could not reach the sacred rock.
            foreach (var arena in Object.FindObjectsByType<BossArena>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var walls = new SerializedObject(arena).FindProperty("fightBlockers").objectReferenceValue as GameObject;
                if (walls == null) continue;
                foreach (var c in walls.GetComponentsInChildren<Collider>())
                    if (c.enabled && !disabled.Contains(c)) disabled.Add(c);
            }

            ThinAgent();
            var clock = Stopwatch.StartNew();
            foreach (var c in disabled) c.enabled = false;
            try { Physics.SyncTransforms(); surface.BuildNavMesh(); }
            finally { foreach (var c in disabled) c.enabled = true; }
            clock.Stop();

            if (surface.navMeshData == null)
            {
                Debug.LogWarning("[QuestTrail] the bake produced no NavMesh data.");
                return;
            }
            AssetDatabase.CreateAsset(surface.navMeshData, assetPath);
            surface.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(assetPath);
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            int triangles = NavMesh.CalculateTriangulation().indices.Length / 3;
            Debug.Log($"[QuestTrail] '{name}': NavMesh baked in {clock.ElapsedMilliseconds} ms, {triangles} triangles, saved to {assetPath}.");
        }

        /// <summary>Radius of the trail's NavMesh agent. The trail is the project's only NavMesh user.</summary>
        public const float TrailAgentRadius = 0.25f;

        /// <summary>
        /// The bake erodes the walkable area by the agent's radius on every side. With the default 0.5 m — the
        /// player's own radius — the gap between a fence post and the sake vat at the gate of Susanoo's stage closed,
        /// although the player's capsule slides through it: the trail could not reach the stage. A thinner agent
        /// keeps every gap the player fits through connected. Written to ProjectSettings/NavMeshAreas.asset.
        /// </summary>
        private static void ThinAgent()
        {
            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("NavMeshProjectSettings"));
            var agents = settings.FindProperty("m_Settings");
            for (int i = 0; i < agents.arraySize; i++)
            {
                var agent = agents.GetArrayElementAtIndex(i);
                if (agent.FindPropertyRelative("agentTypeID").intValue != 0) continue;
                var radius = agent.FindPropertyRelative("agentRadius");
                if (Mathf.Approximately(radius.floatValue, TrailAgentRadius)) return;
                radius.floatValue = TrailAgentRadius;
                settings.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[QuestTrail] NavMesh agent radius set to {TrailAgentRadius} m (thinner than the player).");
                return;
            }
        }
    }
}
