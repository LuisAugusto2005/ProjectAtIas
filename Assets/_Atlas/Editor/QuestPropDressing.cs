using System.IO;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// Gives a quest prop a body. The interactable root keeps its <c>PropInteractable</c>, its quest trigger and one
    /// solid <c>BoxCollider</c> (the E target and what the NavMesh bake sees); the model hangs under it on a child named
    /// <see cref="ModelChild"/>, with no collider of its own. A root that used to be a placeholder primitive (a scaled
    /// cube with a mesh of its own) is stripped back to an empty, unscaled transform first, so the setups can run on a
    /// scene saved before the models existed.
    /// <para>
    /// Meshes are saved under <c>Environment/&lt;Level&gt;/QuestProps</c>, outside the builders' <c>Meshes</c> folders:
    /// a scene build deletes every mesh in its own folder that it did not produce itself.
    /// </para>
    /// </summary>
    internal static class QuestPropDressing
    {
        public const string ModelChild = "Modelo";

        /// <summary>Saves (or overwrites in place, keeping the GUID) a prop mesh. Use the returned mesh.</summary>
        public static Mesh SaveMesh(Mesh mesh, string folder, string name)
        {
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
            }
            mesh.name = name;
            string path = $"{folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            existing.Clear();
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        /// <summary>Takes a placeholder primitive's own mesh and scale away; colliders and components stay.</summary>
        public static void StripPrimitive(GameObject go)
        {
            if (go.TryGetComponent(out MeshRenderer renderer)) Object.DestroyImmediate(renderer);
            if (go.TryGetComponent(out MeshFilter filter)) Object.DestroyImmediate(filter);
            go.transform.localScale = Vector3.one;
        }

        /// <summary>
        /// The prop's model: a child of <paramref name="prop"/> (created or reused by name), drawing
        /// <paramref name="mesh"/> with one material per submesh. Decoration only: it has no collider.
        /// </summary>
        public static GameObject Model(GameObject prop, Mesh mesh, Material[] materials, string name = ModelChild)
        {
            var existing = prop.transform.Find(name);
            var go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(prop.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            if (!go.TryGetComponent(out MeshFilter filter)) filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            if (!go.TryGetComponent(out MeshRenderer renderer)) renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            foreach (var c in go.GetComponents<Collider>()) Object.DestroyImmediate(c);
            EditorUtility.SetDirty(go);
            return go;
        }

        /// <summary>The solid interaction box, bottom on the root's origin.</summary>
        public static BoxCollider Box(GameObject prop, Vector3 size, Vector3 offset = default)
        {
            if (!prop.TryGetComponent(out BoxCollider box)) box = prop.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = offset + new Vector3(0f, size.y * 0.5f, 0f);
            box.size = size;
            return box;
        }

        /// <summary>One material per used slot of a multi-slot mesh, looked up in a level's palette.</summary>
        public static Material[] Materials(int[] usedSlots, System.Func<int, Material> palette)
        {
            var result = new Material[Mathf.Max(1, usedSlots.Length)];
            for (int i = 0; i < usedSlots.Length; i++) result[i] = palette(usedSlots[i]);
            return result;
        }
    }
}
