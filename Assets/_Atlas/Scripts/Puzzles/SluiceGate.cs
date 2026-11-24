using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using UnityEngine;

namespace Atlas.Puzzles
{
    /// <summary>
    /// One sluice on the canal: a prop you work with E, a plank that turns, and a prompt that says
    /// why it will not budge yet.
    /// <para>
    /// The refusal is the prompt and the plank standing still — not a popup and not a panel. The
    /// prompt is <c>PropInteractable.promptOverride</c>, which this component rewrites from the
    /// network state, so the player reads the canal in the world and nothing new is drawn.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(PropInteractable))]
    public sealed class SluiceGate : MonoBehaviour
    {
        [Tooltip("Quem manda nas regras. Fica no Shaduf.")]
        public ShadufWaterPuzzle puzzle;
        [Tooltip("Mesmo id do SluiceDefinition no PuzzleDefinition, ex. sluice.head.")]
        public string gateId = "";
        [Tooltip("Id que a escolha de diálogo desta comporta carrega em opensPuzzle.")]
        public string puzzleId = "line_b";

        [Header("Prancha")]
        [Tooltip("A parte que gira. Vazio = o próprio objeto.")]
        public Transform plank;
        [Tooltip("Rotação local da prancha quando a comporta está aberta.")]
        public Vector3 openEuler = new Vector3(0f, 0f, -78f);
        [Tooltip("Quanto tempo a prancha leva para girar.")]
        [Min(0.05f)] public float turnSeconds = 0.6f;

        [Header("Falas no prompt (PT-BR)")]
        public string openPrompt = "Aperte E / X para abrir a comporta";
        public string shutPrompt = "Aperte E / X para fechar a comporta";
        public string blockedPrompt = "A comporta range: não há água deste lado ainda";
        public string solvedPrompt = "A água corre";

        private PropInteractable prop;
        private Quaternion shutRotation, openRotation;
        private float turnFrom, turnTo, turn;
        private bool refused;

        private void Awake()
        {
            prop = GetComponent<PropInteractable>();
            if (plank == null) plank = transform;
            shutRotation = plank.localRotation;
            openRotation = shutRotation * Quaternion.Euler(openEuler);
        }

        private void Start()
        {
            if (turnSeconds <= 0f) turnSeconds = 0.6f; // campo salvo antes de existir carrega 0
            if (puzzle == null)
            {
                Debug.LogWarning($"[Comporta] {name} não aponta para um ShadufWaterPuzzle.", this);
                enabled = false;
                return;
            }
            prop.ChoiceMade += OnChoiceMade;

            // Estado inicial sem animação: um canal já resolvido nasce aberto.
            turn = turnTo = turnFrom = puzzle.IsGateOpen(gateId) ? 1f : 0f;
            plank.localRotation = turn > 0.5f ? openRotation : shutRotation;
            RefreshPrompt();
        }

        private void OnDestroy()
        {
            if (prop != null) prop.ChoiceMade -= OnChoiceMade;
        }

        private void OnChoiceMade(DialogueChoice choice)
        {
            if (choice == null || string.IsNullOrEmpty(choice.opensPuzzle)) return;
            if (!string.IsNullOrEmpty(puzzleId) && choice.opensPuzzle != puzzleId) return;

            bool wasOpen = puzzle.IsGateOpen(gateId);
            var result = puzzle.SetGate(gateId, !wasOpen);
            refused = result == SluiceResult.OutOfOrder || result == SluiceResult.NoWaterYet;

            bool nowOpen = puzzle.IsGateOpen(gateId);
            if (nowOpen != wasOpen) StartTurn(nowOpen);
            RefreshPrompt();
        }

        private void StartTurn(bool open)
        {
            turnFrom = turn;
            turnTo = open ? 1f : 0f;
        }

        private void Update()
        {
            if (!Mathf.Approximately(turn, turnTo))
            {
                float step = Time.deltaTime / turnSeconds;
                turn = Mathf.MoveTowards(turn, turnTo, step);
                plank.localRotation = Quaternion.Slerp(shutRotation, openRotation,
                    Mathf.SmoothStep(0f, 1f, turn));
                if (Mathf.Approximately(turn, turnTo)) RefreshPrompt();
            }
        }

        /// <summary>
        /// The prompt IS the feedback: it says the gate is not ready before the player presses E,
        /// and it says so again after a refusal, with the plank visibly unmoved.
        /// </summary>
        private void RefreshPrompt()
        {
            if (puzzle.IsSolved)
            {
                prop.promptOverride = solvedPrompt;
                prop.enabled = false; // canal resolvido: para de oferecer interação
                return;
            }
            if (refused)
            {
                prop.promptOverride = blockedPrompt;
                return;
            }
            prop.promptOverride = puzzle.IsGateOpen(gateId) ? shutPrompt : openPrompt;
        }
    }
}
