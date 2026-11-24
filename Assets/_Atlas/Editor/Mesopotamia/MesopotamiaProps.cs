using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// O trio de componentes que transforma um objeto da cena em alvo de E, compartilhado pelos
    /// menus de puzzle. Era privado no setup da linha C e foi extraído quando as linhas A e B
    /// passaram a precisar do mesmo.
    /// </summary>
    internal static class MesopotamiaProps
    {
        public const string DialogueFolder = "Assets/_Atlas/Environment/Mesopotamia/Dialogue";
        public const string MeshFolder = "Assets/_Atlas/Environment/Mesopotamia/Meshes";
        public const string MaterialFolder = "Assets/_Atlas/Environment/Mesopotamia/Materials";
        public const string PuzzleRoot = "Puzzles (Setup)";
        public const string SessionObject = "Level Session";

        /// <summary>Collider + PropInteractable + a ponte de quest, sem duplicar nada.</summary>
        public static void Attach(GameObject go, string dialogueFile, string prompt,
            Vector3 colliderCenter, Vector3 colliderSize)
        {
            // O interactor varre colliders não-trigger; uma caixa generosa facilita acertar o alvo
            // de pé ao lado do objeto, mesmo quando ele já tem um MeshCollider apertado.
            if (!go.TryGetComponent(out BoxCollider box)) box = go.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.center = colliderCenter;
            box.size = colliderSize;

            if (!go.TryGetComponent(out PropInteractable prop)) prop = go.AddComponent<PropInteractable>();
            prop.dialogue = AssetDatabase.LoadAssetAtPath<DialogueAsset>($"{DialogueFolder}/{dialogueFile}.asset");
            prop.promptOverride = prompt;
            prop.talkPointOffset = new Vector3(0f, 1f, 0f);
            prop.speechPointOffset = new Vector3(0f, 1.6f, 0f);
            if (prop.dialogue == null)
                Debug.LogWarning($"[Puzzle] '{dialogueFile}.asset' não existe. " +
                                 "Rode Atlas > Mesopotamia > Update NPC Dialogues primeiro.");

            // Sem reachesNodes: tudo que acontece vem da escolha do jogador, via ApplyChoice.
            if (!go.TryGetComponent(out QuestNpcTrigger trigger)) trigger = go.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0];

            EditorUtility.SetDirty(go);
        }

        /// <summary>A raiz que sobrevive a um Build Map, porque fica fora de "Mesopotamia (Gerado)".</summary>
        public static Transform Root() =>
            (GameObject.Find(PuzzleRoot) ?? new GameObject(PuzzleRoot)).transform;

        /// <summary>Um filho da raiz, reusado pelo nome: rodar de novo não duplica.</summary>
        public static GameObject Child(string name)
        {
            var root = Root();
            var existing = root.Find(name);
            if (existing != null) return existing.gameObject;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            return go;
        }

        /// <summary>Malha e material de asset, sem reclamar se um deles faltar.</summary>
        public static void Dress(GameObject go, string mesh, string material)
        {
            if (!go.TryGetComponent(out MeshFilter filter)) filter = go.AddComponent<MeshFilter>();
            if (!go.TryGetComponent(out MeshRenderer renderer)) renderer = go.AddComponent<MeshRenderer>();
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/{mesh}.asset");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{material}.mat");
        }

        /// <summary>
        /// O chão sob um ponto, por raycast, procurando o <see cref="TerrainCollider"/> e não o
        /// primeiro collider qualquer: um raycast cru acerta campo de cevada, ponte ou telhado, e
        /// as comportas nasceram flutuando 3,6 m acima do canal por causa disso.
        /// <para>
        /// Sem terreno embaixo devolve <paramref name="fallback"/>, que é o jeito honesto de errar:
        /// o objeto nasce na altura do vizinho conhecido em vez de no ar.
        /// </para>
        /// </summary>
        public static float GroundAt(Vector2 xz, float fallback)
        {
            var from = new Vector3(xz.x, fallback + 120f, xz.y);
            var hits = Physics.RaycastAll(from, Vector3.down, 300f);
            foreach (var hit in hits)
                if (hit.collider is TerrainCollider) return hit.point.y;
            return fallback;
        }

        /// <summary>
        /// Acrescenta (ou corrige) um item no relógio, sem apagar os que já estão lá. O setup da
        /// linha C escrevia o array inteiro, o que apagaria a brasa ao acrescentar o jarro.
        /// </summary>
        public static bool Burn(CarriedItemClock clock, string itemId, float seconds,
            float runMultiplier, string expiredFlag)
        {
            var burns = clock.burns ?? new CarriedItemClock.Burn[0];
            foreach (var burn in burns)
            {
                if (burn == null || burn.itemId != itemId) continue;
                if (Mathf.Approximately(burn.seconds, seconds) &&
                    Mathf.Approximately(burn.runMultiplier, runMultiplier) &&
                    burn.expiredFlag == expiredFlag) return false;
                burn.seconds = seconds;
                burn.runMultiplier = runMultiplier;
                burn.expiredFlag = expiredFlag;
                EditorUtility.SetDirty(clock);
                return true;
            }

            var grown = new CarriedItemClock.Burn[burns.Length + 1];
            burns.CopyTo(grown, 0);
            grown[burns.Length] = new CarriedItemClock.Burn
            {
                itemId = itemId,
                seconds = seconds,
                runMultiplier = runMultiplier,
                expiredFlag = expiredFlag
            };
            clock.burns = grown;
            EditorUtility.SetDirty(clock);
            return true;
        }
    }
}
