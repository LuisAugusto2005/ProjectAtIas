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
            var session = GameObject.Find(MesopotamiaProps.SessionObject);
            if (session == null)
            {
                Debug.LogWarning($"[Puzzle] '{MesopotamiaProps.SessionObject}' não existe. Rode Atlas > Pause Menu > Add To Current Scene.");
                return false;
            }

            if (session.GetComponent<QuestChoiceGate>() == null) session.AddComponent<QuestChoiceGate>();

            if (!session.TryGetComponent(out CarriedItemClock clock))
                clock = session.AddComponent<CarriedItemClock>();
            // 75 s andando dá para ir e voltar com folga; correndo, não dá nem metade do caminho.
            // Upsert, não atribuição: escrever o array inteiro apagaria o jarro da linha A.
            MesopotamiaProps.Burn(clock, "item.eanna_ember", 75f, 3f, "brasa_apagou");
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
            MesopotamiaProps.Attach(brazier.gameObject, "Eanna Brazier", "Aperte E / X para pegar fogo",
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

            var altar = MesopotamiaProps.Child("Altar de Anu");
            // 3 m à frente do sacerdote, no mesmo piso: perto para ser óbvio, longe para não colidir.
            altar.transform.position = priest.position + priest.forward * 3f;

            MesopotamiaProps.Dress(altar, "Brazier", "Props");

            MesopotamiaProps.Attach(altar, "Anu Altar", "Aperte E / X para usar o altar",
                new Vector3(0f, 0.9f, 0f), new Vector3(1.4f, 1.6f, 1.4f));
            return true;
        }

    }
}
