using System;
using UnityEngine;

namespace Atlas.Core.Puzzles
{
    /// <summary>
    /// The content of one puzzle, authored as an asset the way <see cref="BattleDefinition"/> is,
    /// so the next level writes a different canal without a code edit. Player-facing text is PT-BR.
    /// <para>
    /// Only the canal lives here. Line A's receipt and the final cone mosaic are
    /// <see cref="ReceiptPuzzle"/> and <see cref="ConeMosaicPuzzle"/>, authored on their
    /// <c>MinigameStation</c> in the scene — two kinds of thing, two homes, and this one is the
    /// kind that has no surface at all.
    /// </para>
    /// </summary>
    [CreateAssetMenu(menuName = "Atlas/Puzzle Definition", fileName = "NewPuzzle")]
    public sealed class PuzzleDefinition : ScriptableObject
    {
        [Tooltip("Id que a escolha de diálogo usa em opensPuzzle, ex. line_b.")]
        public string puzzleId = "";
        [Tooltip("O que o jogador lê ao chegar (PT-BR).")]
        [TextArea(2, 5)] public string prompt = "";
        [Tooltip("Dito ao resolver (PT-BR).")]
        [TextArea(2, 5)] public string solvedLine = "";

        [Header("Comportas")]
        public SluiceDefinition[] gates = Array.Empty<SluiceDefinition>();
        [Tooltip("Onde levantar o shaduf entra na ordem. 0 = sem shaduf neste puzzle.")]
        [Min(0)] public int shadufOrder = 2;

        /// <summary>A fresh network from the authored gates. One per attempt, state and all.</summary>
        public SluiceNetwork NewNetwork() => new SluiceNetwork(gates, shadufOrder);

        /// <summary>
        /// True when the asset can actually be played. Checked by the editor setup menus, so a
        /// canal with no ordered step is caught at authoring time instead of stranding the player
        /// in front of a gate that leads nowhere.
        /// </summary>
        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(puzzleId))
            {
                error = "O puzzle precisa de um puzzleId.";
                return false;
            }

            int ordered = 0;
            foreach (var gate in gates ?? Array.Empty<SluiceDefinition>())
                if (gate != null && gate.order > 0) ordered++;
            if (ordered == 0 && shadufOrder <= 0)
            {
                error = "O canal precisa de pelo menos um passo com order > 0.";
                return false;
            }

            error = null;
            return true;
        }
    }
}
