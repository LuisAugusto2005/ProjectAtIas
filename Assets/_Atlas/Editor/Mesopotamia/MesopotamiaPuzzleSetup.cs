using System.Linq;
using Atlas.Dialogue;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Põe na cena as coisas com que se interage na linha C: o braseiro de onde se tira fogo e o
    /// altar do Templo Branco onde ele é despejado. Idempotente, no molde de
    /// <c>MesopotamiaQuestPoiSetup</c>.
    /// <para>
    /// O altar nasce sob um objeto raiz próprio, fora de <c>Mesopotamia (Gerado)</c>, para
    /// sobreviver a um <b>Build Map</b>. O braseiro, não: ele é gerado, então um rebuild do mapa
    /// apaga o componente e este menu precisa rodar de novo.
    /// </para>
    /// </summary>
    internal static class MesopotamiaPuzzleSetup
    {
        private const string DialogueFolder = "Assets/_Atlas/Environment/Mesopotamia/Dialogue";
        private const string MeshFolder = "Assets/_Atlas/Environment/Mesopotamia/Meshes";
        private const string MaterialFolder = "Assets/_Atlas/Environment/Mesopotamia/Materials";
        private const string PuzzleRoot = "Puzzles (Setup)";
        private const string SessionObject = "Level Session";

        /// <summary>Braseiro do pátio do Eanna: o fogo vivo mais próximo do Templo Branco.</summary>
        private static readonly Vector2 EmberSource = new Vector2(2f, 101f);

        [MenuItem("Atlas/Mesopotamia/Setup Line C Puzzle")]
        public static void SetupLineC()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.name.Contains("Mesopotamia"))
            {
                Debug.LogWarning("[Puzzle] abra Mesopotamia.unity antes de rodar isto.");
                return;
            }

            int done = 0;
            if (SetupSession()) done++;
            if (SetupBrazier()) done++;
            if (SetupAltar()) done++;

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Puzzle] linha C: {done} de 3 peças criadas ou atualizadas.");
        }

        /// <summary>Relógio da brasa e o filtro de opções de diálogo, no objeto da sessão.</summary>
        private static bool SetupSession()
        {
            var session = GameObject.Find(SessionObject);
            if (session == null)
            {
                Debug.LogWarning($"[Puzzle] '{SessionObject}' não existe. Rode Atlas > Pause Menu > Add To Current Scene.");
                return false;
            }

            if (session.GetComponent<QuestChoiceGate>() == null) session.AddComponent<QuestChoiceGate>();

            if (!session.TryGetComponent(out CarriedItemClock clock))
                clock = session.AddComponent<CarriedItemClock>();
            if (clock.burns == null || clock.burns.Length == 0)
            {
                // 75 s andando dá para ir e voltar com folga; correndo, não dá nem metade do caminho.
                clock.burns = new[]
                {
                    new CarriedItemClock.Burn
                    {
                        itemId = "item.eanna_ember",
                        seconds = 75f,
                        runMultiplier = 3f,
                        expiredFlag = "brasa_apagou"
                    }
                };
                EditorUtility.SetDirty(clock);
            }
            return true;
        }

        /// <summary>O braseiro do pátio vira um alvo de E que enche o pote.</summary>
        private static bool SetupBrazier()
        {
            var brazier = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .Where(t => t.name == "Braseiro")
                .OrderBy(t => (new Vector2(t.position.x, t.position.z) - EmberSource).sqrMagnitude)
                .FirstOrDefault();
            if (brazier == null)
            {
                Debug.LogWarning("[Puzzle] nenhum 'Braseiro' na cena.");
                return false;
            }
            Attach(brazier.gameObject, "Eanna Brazier", "Aperte E / X para pegar fogo",
                new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
            return true;
        }

        /// <summary>O altar no topo do terraço, ao lado do Sacerdote de Anu.</summary>
        private static bool SetupAltar()
        {
            var priest = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == "Sacerdote de Anu");
            if (priest == null)
            {
                Debug.LogWarning("[Puzzle] 'Sacerdote de Anu' não está na cena; o altar precisa dele para se posicionar.");
                return false;
            }

            var root = GameObject.Find(PuzzleRoot) ?? new GameObject(PuzzleRoot);
            var existing = root.transform.Find("Altar de Anu");
            var altar = existing != null ? existing.gameObject : new GameObject("Altar de Anu");
            altar.transform.SetParent(root.transform, false);
            // 3 m à frente do sacerdote, no mesmo piso: perto para ser óbvio, longe para não colidir.
            altar.transform.position = priest.position + priest.forward * 3f;

            if (!altar.TryGetComponent(out MeshFilter filter)) filter = altar.AddComponent<MeshFilter>();
            if (!altar.TryGetComponent(out MeshRenderer renderer)) renderer = altar.AddComponent<MeshRenderer>();
            filter.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshFolder}/Brazier.asset");
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/Props.mat");

            Attach(altar, "Anu Altar", "Aperte E / X para usar o altar",
                new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
            return true;
        }

        /// <summary>Collider + PropInteractable + a ponte de quest, sem duplicar nada.</summary>
        private static void Attach(GameObject go, string dialogueFile, string prompt,
            Vector3 colliderCenter, Vector3 colliderSize)
        {
            // O interactor varre colliders não-trigger; o braseiro já tem um MeshCollider, mas uma
            // caixa generosa facilita acertar o alvo de pé ao lado dele.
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
                Debug.LogWarning($"[Puzzle] '{dialogueFile}.asset' não existe. Rode Atlas > Mesopotamia > Update NPC Dialogues primeiro.");

            // Sem reachesNodes: tudo que acontece vem da escolha do jogador, via ApplyChoice.
            if (!go.TryGetComponent(out QuestNpcTrigger trigger)) trigger = go.AddComponent<QuestNpcTrigger>();
            trigger.reachesNodes = new string[0];

            EditorUtility.SetDirty(go);
        }
    }
}
