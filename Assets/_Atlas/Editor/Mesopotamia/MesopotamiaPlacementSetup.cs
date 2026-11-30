using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// What <b>Setup Content In Scene</b> cannot do, because it touches objects the map builder made:
    /// moving a generated NPC or prop, deleting one, and rewriting a generated mesh asset in place.
    /// <para>
    /// It exists because <b>Build Map</b> is forbidden on this scene (its root is named
    /// <c>Mesopotamia</c>, not <c>Mesopotamia (Gerado)</c>, so a run would build a second map beside
    /// the first). Changing a coordinate in <c>MesopotamiaMapBuilder</c> therefore does nothing to
    /// the scene that exists; this menu is how the change lands.
    /// </para>
    /// <para>Idempotent: run it as often as you like. It is called at the end of Setup Content In Scene.</para>
    /// </summary>
    internal static class MesopotamiaPlacementSetup
    {
        private const string MeshFolder = "Assets/_Atlas/Environment/Mesopotamia/Meshes";

        /// <summary>
        /// What the level no longer has. Their dialogue, components and quest nodes are already gone
        /// from the code, so what is left in the scene is a cube with a missing script on it.
        /// <list type="bullet">
        /// <item>the Aprendiz: he sat at the Escriba's desk repeating what the Escriba says;</item>
        /// <item>the three sluice gates and the mud and water that reacted to them: line B is the
        /// shaduf now, and the gates were eighty metres of canal nobody ever walked.</item>
        /// </list>
        /// </summary>
        private static readonly string[] Retired =
        {
            "Aprendiz de Escriba",
            "Comporta da Cabeceira", "Comportas Assoreadas", "Comporta da Aldeia",
            "Lama das Comportas", "Água nas Comportas",
            "Lama das Comportas (Ativador)", "Água nas Comportas (Ativador)"
        };

        /// <summary>
        /// Generated objects the content now calls something else. The Porteiro do Eanna used to be the
        /// "Guarda do Eanna", which read as a second copy of the Guarda do Portão — and the two guard
        /// very different things: one asks you a question about the wall, the other refuses you the
        /// king's house. The scene object is found by name everywhere, so the rename has to land here.
        /// </summary>
        private static readonly (string from, string to)[] Renamed =
        {
            ("Guarda do Eanna", "Porteiro do Eanna")
        };

        [MenuItem("Atlas/Mesopotamia/Place Quest Props")]
        public static void Place()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Mesopotamia"))
            {
                Debug.LogWarning("[Posições] abra Mesopotamia.unity antes de rodar isto.");
                return;
            }
            Physics.SyncTransforms();

            int removed = Retire();
            int renamed = Rename();
            int meshes = RewriteMeshes();
            int moved = MakeRoomAtTheDesk();

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Posições] {removed} objetos aposentados, {renamed} renomeados, " +
                      $"{meshes} malhas regravadas, {moved} objetos afastados.");
        }

        /// <summary>Deletes everyone the content no longer speaks for, however many copies exist.</summary>
        private static int Retire()
        {
            int removed = 0;
            foreach (var name in Retired)
            foreach (var go in All(name))
            {
                Object.DestroyImmediate(go);
                removed++;
            }
            return removed;
        }

        /// <summary>
        /// Renames whoever the content renamed, however many copies exist. Public because the content
        /// setup has to run it BEFORE wiring NPCs by name, or the first pass after a rename warns that
        /// the person is not in the scene.
        /// </summary>
        internal static int Rename()
        {
            int renamed = 0;
            foreach (var (from, to) in Renamed)
            foreach (var go in All(from))
            {
                go.name = to;
                EditorUtility.SetDirty(go);
                renamed++;
            }
            return renamed;
        }

        /// <summary>
        /// Regenerates the generated meshes whose shape changed in code. <c>SaveMesh</c> overwrites
        /// the asset with <c>CopySerialized</c>, so the GUID survives and every MeshFilter in the
        /// scene already pointing at it picks up the new shape with no rewiring.
        /// </summary>
        private static int RewriteMeshes()
        {
            // The scribe's desk: 1.6 m vanished beside the NPC, and line A starts at it.
            return Rewrite("Scribe Desk", MesopotamiaMeshes.ScribeDesk(7)) ? 1 : 0;
        }

        private static bool Rewrite(string fileName, Mesh fresh)
        {
            string path = $"{MeshFolder}/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                Debug.LogWarning($"[Posições] '{path}' não existe; nada para regravar.");
                Object.DestroyImmediate(fresh);
                return false;
            }
            fresh.name = existing.name;
            EditorUtility.CopySerialized(fresh, existing);
            Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(existing);
            return true;
        }

        /// <summary>
        /// The desk grew from 1.6 m to 2.4 m wide, and the Escriba stands 1.3 m off its corner: close
        /// enough that the bigger top now reaches him. Anyone standing inside the desk's footprint is
        /// pushed straight out of it, along the line from the desk to where they are.
        /// </summary>
        private static int MakeRoomAtTheDesk()
        {
            var desk = First("Mesa do Escriba");
            if (desk == null)
            {
                Debug.LogWarning("[Posições] 'Mesa do Escriba' não está na cena.");
                return 0;
            }
            var top = desk.GetComponentsInChildren<Renderer>().Select(r => r.bounds)
                .DefaultIfEmpty(new Bounds(desk.transform.position, Vector3.one))
                .Aggregate((a, b) => { a.Encapsulate(b); return a; });
            float reach = Mathf.Max(top.extents.x, top.extents.z) + 0.6f;

            int moved = 0;
            foreach (var name in new[] { "Escriba" })
            {
                var who = First(name);
                if (who == null) continue;
                var p = who.transform.position;
                var flat = new Vector2(p.x - top.center.x, p.z - top.center.z);
                if (flat.magnitude >= reach) continue;
                // Straight out, keeping the direction they were already on, so the yaw still reads.
                var dir = flat.sqrMagnitude < 0.01f ? Vector2.left : flat.normalized;
                who.transform.position = new Vector3(top.center.x + dir.x * reach, p.y, top.center.z + dir.y * reach);
                EditorUtility.SetDirty(who);
                moved++;
            }
            return moved;
        }

        private static GameObject[] All(string name) =>
            Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name == name).Select(t => t.gameObject).ToArray();

        private static GameObject First(string name) => All(name).FirstOrDefault();
    }
}
