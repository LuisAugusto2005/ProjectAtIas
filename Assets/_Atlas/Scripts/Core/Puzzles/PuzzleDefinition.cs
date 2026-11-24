using System;
using UnityEngine;

namespace Atlas.Core.Puzzles
{
    public enum PuzzleKind
    {
        /// <summary>Add the deliveries and write the total in sexagesimal.</summary>
        Receipt,
        /// <summary>Open the canal in the order that gives each step water.</summary>
        Sluices,
    }

    /// <summary>
    /// The content of one puzzle, authored as an asset the way <see cref="BattleDefinition"/> is,
    /// so the next level writes a different receipt or a different canal without a code edit.
    /// Player-facing text is PT-BR.
    /// </summary>
    [CreateAssetMenu(menuName = "Atlas/Puzzle Definition", fileName = "NewPuzzle")]
    public sealed class PuzzleDefinition : ScriptableObject
    {
        [Tooltip("Id que a escolha de diálogo usa em opensPuzzle, ex. line_a.")]
        public string puzzleId = "";
        public PuzzleKind kind = PuzzleKind.Receipt;
        [Tooltip("O que o jogador lê ao abrir (PT-BR).")]
        [TextArea(2, 5)] public string prompt = "";
        [Tooltip("Dito ao resolver, antes de a superfície fechar (PT-BR).")]
        [TextArea(2, 5)] public string solvedLine = "";

        [Header("Recibo (base 60)")]
        [Tooltip("As entregas que o Escriba dita. O total é a resposta.")]
        public ReceiptLine[] lines = Array.Empty<ReceiptLine>();
        [Tooltip("Quantas colunas sexagesimais a argila tem. 2 chega até 3599.")]
        [Min(1)] public int maxColumns = 2;
        [Tooltip("Nome de cada coluna, da mais significativa para a menor.")]
        public string[] columnNames = { "sessenta", "unidades" };

        [Header("Comportas")]
        public SluiceDefinition[] gates = Array.Empty<SluiceDefinition>();
        [Tooltip("Onde levantar o shaduf entra na ordem. 0 = sem shaduf neste puzzle.")]
        [Min(0)] public int shadufOrder = 2;

        /// <summary>A fresh network from the authored gates. One per attempt, state and all.</summary>
        public SluiceNetwork NewNetwork() => new SluiceNetwork(gates, shadufOrder);

        /// <summary>The quantity the authored receipt asks for.</summary>
        public int ReceiptTotal() => SexagesimalReceipt.Total(lines);

        /// <summary>
        /// True when the asset can actually be played. Checked by the editor setup menus, so a
        /// receipt whose total does not fit the clay is caught at authoring time instead of
        /// stranding the player in front of an unsolvable panel.
        /// </summary>
        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(puzzleId))
            {
                error = "O puzzle precisa de um puzzleId.";
                return false;
            }
            if (kind == PuzzleKind.Receipt)
            {
                if (lines == null || lines.Length == 0)
                {
                    error = "O recibo precisa de pelo menos uma entrega.";
                    return false;
                }
                int total = ReceiptTotal();
                if (total <= 0)
                {
                    error = "O total do recibo precisa ser positivo.";
                    return false;
                }
                if (Sexagesimal.ColumnCount(total) > maxColumns)
                {
                    error = $"O total {total} precisa de {Sexagesimal.ColumnCount(total)} colunas, " +
                            $"e a argila tem {maxColumns}.";
                    return false;
                }
            }
            else
            {
                int ordered = 0;
                foreach (var gate in gates ?? Array.Empty<SluiceDefinition>())
                    if (gate != null && gate.order > 0) ordered++;
                if (ordered == 0 && shadufOrder <= 0)
                {
                    error = "O canal precisa de pelo menos um passo com order > 0.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
