using System;
using Atlas.Core;
using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using UnityEngine;
using UnityEngine.Events;

namespace Atlas.Puzzles
{
    /// <summary>
    /// What every puzzle shares, and nothing else: when it may be acted on, the tool it wants,
    /// what solving does to the quest, and the latch that keeps it solved.
    /// <para>
    /// It sits beside an <see cref="InteractableTarget"/> and listens to it, exactly as
    /// <c>QuestNpcTrigger</c> does one tier up. That is the whole reason this works:
    /// <c>Atlas.Exploration</c> does not reference <c>Atlas.Core</c>, so the prop carries
    /// <c>opensPuzzle</c> as an opaque string and this assembly is what gives it meaning.
    /// </para>
    /// <para>
    /// Opening a surface is NOT here: a puzzle made of world props (line B's canal) never opens
    /// anything. That belongs to <see cref="ModalPuzzle"/>.
    /// </para>
    /// <para>
    /// A puzzle never has a fail state. Solving it is how a line's node is reached, so a puzzle
    /// that could lock would make a quest node unreachable — the same reason every dialogue node
    /// needs an unconditional exit. A wrong answer costs nothing but another try.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(InteractableTarget))]
    public abstract class PuzzleBase : MonoBehaviour
    {
        [Header("Conteúdo")]
        [Tooltip("As regras e os textos. Sem isto o puzzle se desliga.")]
        public PuzzleDefinition definition;

        [Header("Quest")]
        [Tooltip("Nó alcançado ao resolver. É isto que faz a linha andar.")]
        public string solvesNode = "";
        [Tooltip("Flags gravadas ao resolver — mesma gramática de DialogueChoice.setsFlags.")]
        public string[] setsFlags = Array.Empty<string>();
        [Tooltip("Itens devolvidos ao resolver: a ferramenta volta e a mão fica livre.")]
        public string[] removesItems = Array.Empty<string>();
        [Tooltip("Só pode agir depois deste nó. Vazio = sempre armado.")]
        public string requiresNode = "";

        [Header("Ferramenta")]
        [Tooltip("Item que precisa estar na mão. A escolha que age também deve pedi-lo em " +
                 "requiresItems, que é o que o QuestChoiceGate esconde — isto aqui é a segunda trava.")]
        public string requiresItem = "";
        [Tooltip("Dito pelo próprio objeto quando falta a ferramenta (PT-BR). Nunca um popup.")]
        [TextArea(2, 4)] public string missingToolLine = "";

        [Header("Eventos")]
        public UnityEvent onSolved;
        public UnityEvent onFailed;

        /// <summary>Raised once, when the puzzle is solved.</summary>
        public event Action Solved;

        public bool IsSolved { get; private set; }
        /// <summary>Wrong answers so far. Survives closing and reopening, so help keeps escalating.</summary>
        public int Attempts { get; private set; }

        public bool HasTool => string.IsNullOrEmpty(requiresItem) ||
                               (Session?.State != null && Session.State.Has(requiresItem));

        public bool NodeReady => string.IsNullOrEmpty(requiresNode) ||
                                 (Session?.State != null && Session.State.HasReached(requiresNode));

        /// <summary>Unsolved, far enough along, and holding what it takes.</summary>
        public bool CanAct => !IsSolved && NodeReady && HasTool;

        protected LevelSession Session { get; private set; }
        protected InteractableTarget Prop { get; private set; }

        protected virtual void Awake() => Prop = GetComponent<InteractableTarget>();

        protected virtual void Start()
        {
            Session = LevelSession.Current;
            if (Session == null || Session.Definition == null || definition == null)
            {
                enabled = false;
                return;
            }

            // Já resolvido antes: a travinha volta do estado da quest, não da memória do
            // componente, ou recarregar a cena devolveria um puzzle já vencido.
            if (!string.IsNullOrEmpty(solvesNode) && Session.State.HasReached(solvesNode))
            {
                IsSolved = true;
                onSolved?.Invoke();
            }

            if (Prop != null) Prop.ChoiceMade += OnChoiceMade;
        }

        protected virtual void OnDestroy()
        {
            if (Prop != null) Prop.ChoiceMade -= OnChoiceMade;
        }

        /// <summary>True when this choice is addressed to this puzzle.</summary>
        protected bool IsForThisPuzzle(DialogueChoice choice)
        {
            if (choice == null || string.IsNullOrEmpty(choice.opensPuzzle)) return false;
            if (definition == null || string.IsNullOrEmpty(definition.puzzleId)) return true;
            return choice.opensPuzzle == definition.puzzleId;
        }

        /// <summary>A choice on this object's own dialogue. Subclasses decide what it means.</summary>
        protected virtual void OnChoiceMade(DialogueChoice choice) { }

        /// <summary>
        /// The only way a subclass reports a result. A wrong answer counts and calls
        /// <see cref="OnWrong"/>; a right one applies the effects once and latches.
        /// </summary>
        protected void Submit(bool correct)
        {
            if (IsSolved) return;

            if (!correct)
            {
                Attempts++;
                OnWrong(Attempts);
                onFailed?.Invoke();
                return;
            }

            IsSolved = true;
            ApplyEffects();
            onSolved?.Invoke();
            Solved?.Invoke();
        }

        private void ApplyEffects()
        {
            if (Session?.State == null) return;
            string[] nodes = string.IsNullOrEmpty(solvesNode) ? Array.Empty<string>() : new[] { solvesNode };
            // Atenção à ordem do construtor: reachesNodes é o TERCEIRO parâmetro e removesItems o
            // quarto, ao contrário de QuestNodeDefinition e DialogueChoice.
            var effects = new QuestEffects(setsFlags, null, nodes, removesItems);
            if (effects.IsEmpty) return;
            Session.State.Apply(Session.Definition, effects);
        }

        /// <summary>Wrong answer number <paramref name="attempts"/>. Default: say nothing.</summary>
        protected virtual void OnWrong(int attempts) { }
    }
}
