using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using UnityEngine;
using UnityEngine.Events;

namespace Atlas.Puzzles
{
    /// <summary>
    /// Line B: bring the water back by opening the head gate, raising the shaduf and opening the
    /// field gate — in that order, because each step is what gives the next one water to move.
    /// <para>
    /// No surface and no UI at all. The three sluices stand ~40 m apart along the canal, so doing
    /// it in order IS a walk of about a hundred metres: here the route comes out of the puzzle
    /// instead of being bolted onto it. The state is readable in the world — planks turning, water
    /// running — which is why this one needs no panel while line A does.
    /// </para>
    /// <para>
    /// This component lives on the Shaduf and owns the rules; each <see cref="SluiceGate"/> points
    /// back at it. Working out of order refuses in the gate's own words and never resets the canal.
    /// </para>
    /// </summary>
    public sealed class ShadufWaterPuzzle : PuzzleBase
    {
        [Header("Shaduf")]
        [Tooltip("Dito ao levantar o shaduf sem água na cabeceira (PT-BR).")]
        [TextArea(2, 4)] public string noWaterLine =
            "A vara desce vazia. Não há água nenhuma deste lado do canal.";
        [Tooltip("Dito ao levantar o shaduf na hora certa (PT-BR).")]
        [TextArea(2, 4)] public string raisedLine =
            "O contrapeso desce, o balde sobe cheio e a água cai no sulco.";

        [Header("Eventos")]
        [Tooltip("Disparado a cada mudança aceita: ligar a água correndo, girar a prancha.")]
        public UnityEvent onCanalChanged;

        /// <summary>The rules. One network for the whole puzzle; the gates talk to it.</summary>
        public SluiceNetwork Network { get; private set; }

        /// <summary>What the last accepted or refused action said, for the gate to speak.</summary>
        public string LastLine { get; private set; } = string.Empty;

        protected override void Start()
        {
            base.Start();
            if (!enabled) return;
            Network = definition.NewNetwork();

            // Já resolvido numa sessão anterior: o canal nasce aberto, sem repetir a cena.
            if (IsSolved) onCanalChanged?.Invoke();
        }

        protected override void OnChoiceMade(DialogueChoice choice)
        {
            if (!IsForThisPuzzle(choice)) return;
            RaiseShaduf();
        }

        /// <summary>The shaduf's own action. Called by its dialogue choice.</summary>
        public void RaiseShaduf()
        {
            if (!CanAct || Network == null) return;
            Report(Network.RaiseShaduf());
        }

        /// <summary>A gate reports that the player worked it. Returns what happened.</summary>
        public SluiceResult SetGate(string gateId, bool open)
        {
            if (Network == null) return SluiceResult.Unknown;
            if (!CanAct) return SluiceResult.AlreadyThere;
            var result = Network.Set(gateId, open);
            Report(result);
            return result;
        }

        public bool IsGateOpen(string gateId) => Network != null && Network.IsOpen(gateId);

        private void Report(SluiceResult result)
        {
            switch (result)
            {
                case SluiceResult.NoWaterYet:
                    LastLine = noWaterLine;
                    Submit(false); // conta o erro; a linha nunca tranca
                    break;
                case SluiceResult.OutOfOrder:
                    LastLine = noWaterLine;
                    Submit(false);
                    break;
                case SluiceResult.Ok:
                    LastLine = raisedLine;
                    onCanalChanged?.Invoke();
                    break;
                case SluiceResult.Solved:
                    LastLine = definition.solvedLine;
                    onCanalChanged?.Invoke();
                    Submit(true);
                    break;
                default:
                    LastLine = string.Empty;
                    break;
            }
        }
    }
}
