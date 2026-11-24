using System.Collections.Generic;
using System.Linq;
using Atlas.Dialogue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Colour carries exactly one meaning in Uruk: this person has something to say.
    /// <para>
    /// Before this menu the map's forty-six mute residents were dressed from the same six robes as
    /// the eleven speakers — brown, linen, ochre, white, madder, indigo on both — so finding
    /// someone to talk to was a matter of walking up to everyone and pressing E. A playtest spent
    /// its first minutes doing exactly that. The fix is not a marker floating over people's heads:
    /// it is to spend the palette on the thing the player needs to read, and dress everyone else in
    /// undyed linen.
    /// </para>
    /// <para>
    /// Run it after anything that adds or re-dresses people (<i>Setup Content In Scene</i>, a new
    /// NPC from a setup menu). <c>MesopotamiaSceneWiringTests.ColourMeansDialogue_AndNothingElse</c>
    /// fails when the rule drifts.
    /// </para>
    /// </summary>
    public static class MesopotamiaNpcColors
    {
        private const string Folder = "Assets/_Atlas/Environment/Mesopotamia/Materials";
        /// <summary>The undyed linen of the mute. Named by the test, so it is shared here.</summary>
        public const string PlainRobe = "Robe Plain";

        /// <summary>
        /// A deliberate robe per speaker, keyed by the name of their dialogue asset — not by hash.
        /// Drawing lots was the first attempt and it put three speakers in the same green and took
        /// the blue off the Guide, which is how the player recognises him.
        /// <para>
        /// Two people share a colour only when sharing it says something: the two guards wear the
        /// same ochre and read as a uniform, and the two of Anu's clergy share white. Everyone else
        /// is alone in their colour.
        /// </para>
        /// </summary>
        private static readonly (string dialogue, string robe)[] ByDialogue =
        {
            ("Gate Guard",   "Robe Ochre"),      // a farda do portão
            ("Temple Guard", "Robe Ochre"),      // a mesma farda, no Eanna
            ("Priestess",    "Robe White"),      // o branco do clero
            ("Priest of Anu","Robe White"),
            ("Scribe",       "Robe Saffron"),
            ("Apprentice",   "Robe Plum"),
            ("Farmer",       "Robe Verdigris"),
            ("Boatman",      "Robe Lapis"),
            ("Merchant",     "Robe Madder"),
            ("Resident",     "Robe Indigo"),     // a moradora das tâmaras, que dá o balde
        };

        /// <summary>
        /// Talkers this menu leaves alone. The Guide already wears a material of his own, made when
        /// he was built, and it is the blue the player is told to look for.
        /// </summary>
        private static readonly string[] Untouched = { "GuideDialogue" };

        [MenuItem("Atlas/Mesopotamia/Color Speaking NPCs")]
        public static void ColorSpeakingNpcs()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Mesopotamia"))
            {
                Debug.LogWarning("[Cor] open Mesopotamia.unity before running this.");
                return;
            }

            var plain = Robe(PlainRobe);
            if (plain == null)
            {
                Debug.LogError($"[Cor] '{Folder}/{PlainRobe}.mat' não existe.");
                return;
            }

            var byDialogue = new Dictionary<string, Material>();
            foreach (var (dialogue, robe) in ByDialogue)
            {
                var material = Robe(robe);
                if (material == null)
                {
                    Debug.LogError($"[Cor] '{Folder}/{robe}.mat' não existe, pedido por '{dialogue}'.");
                    return;
                }
                byDialogue[dialogue] = material;
            }

            int dyed = 0, muted = 0, left = 0, unlisted = 0;

            foreach (var person in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                // Só raízes de NPC, e o marcador é o Animator do modelo animado — NUNCA a cápsula:
                // as 560 tamareiras e os 24 potes deste mapa têm CapsuleCollider, e filtrar por ela
                // repintou as palmeiras de linho cru. Gente anda; palmeira não.
                if (!person.TryGetComponent(out CapsuleCollider _)) continue;
                var body = person.GetComponentInChildren<Animator>();
                if (body == null) continue;

                var renderers = body.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) continue;

                bool speaks = person.TryGetComponent(out NpcDialogue voice) && voice.dialogue != null;

                if (speaks && Untouched.Contains(voice.dialogue.name)) { left++; continue; }

                Material robe;
                if (!speaks) robe = plain;
                else if (byDialogue.TryGetValue(voice.dialogue.name, out var chosen)) robe = chosen;
                else
                {
                    // Um falante novo que ninguém vestiu. Fica em linho cru seria mentir pela cor,
                    // então ele é tingido e a mensagem diz onde escolher o manto de verdade.
                    robe = byDialogue.Values.Distinct().First();
                    unlisted++;
                    Debug.LogWarning($"[Cor] '{person.name}' fala pelo diálogo '{voice.dialogue.name}', " +
                                     "que não tem manto escolhido. Acrescente-o a " +
                                     "MesopotamiaNpcColors.ByDialogue.", person);
                }

                if (Wear(renderers, robe) && speaks) dyed++;
                else if (!speaks) muted++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log($"[Cor] cor = fala: {dyed} falantes tingidos, {muted} mudos em linho cru, " +
                      $"{left} deixados com o próprio material, {unlisted} falantes sem manto escolhido.");
        }

        private static Material Robe(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");

        /// <summary>Puts one robe on every slot of every renderer. True when anything changed.</summary>
        private static bool Wear(IEnumerable<Renderer> renderers, Material robe)
        {
            bool any = false;
            foreach (var renderer in renderers)
            {
                var slots = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != robe) { slots[i] = robe; changed = true; }
                if (!changed) continue;

                Undo.RecordObject(renderer, "Color NPC by dialogue");
                renderer.sharedMaterials = slots;
                EditorUtility.SetDirty(renderer);
                any = true;
            }
            return any;
        }
    }
}
