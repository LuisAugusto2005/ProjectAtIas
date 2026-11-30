using System;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Brazil
{
    internal static partial class BrazilNarrative
    {
        private const string RecapTitle = "O que a mata guarda de você";

        /// <summary>
        /// The closing card: one line per decision, whichever way it went (flags in requiresFlags syntax).
        /// The escambo is a side quest, so neither of its lines shows for a player who never met the sailors —
        /// which is why it is written as "escambo" / "escambo=false" and not as a negation.
        /// </summary>
        private static readonly (string flag, string text)[] RecapRows =
        {
            ("mata_poupada", "Na roça, você voltou à terra velha e esperou a capoeira."),
            ("mata_poupada=false", "Na roça, você queimou um trecho de mata nova para plantar logo."),
            ("remanso_poupado", "Na lagoa, você deixou o remanso em paz e mandou pescar rio acima."),
            ("remanso_poupado=false", "Na lagoa, você mandou tirar o peixe que ainda havia no remanso parado."),
            ("festa_da_aldeia", "Diante da cratera, a aldeia inteira foi junto, com cauim e festa."),
            ("festa_da_aldeia=false", "Diante da cratera, o pajé cantou sozinho, como sempre foi."),
            ("escambo", "No bosque, você trocou as toras de ibirapitanga por machados e facas."),
            ("escambo=false", "No bosque, você recusou a troca e os marinheiros voltaram sem as toras.")
        };

        /// <summary>Writes LevelDefinition.recapTitle / recapLines (RecapLine built by reflection, as in Uruk).</summary>
        internal static void WriteRecap(LevelDefinition level)
        {
            DialogueAuthoring.SetField(level, "recapTitle", RecapTitle);
            var field = level.GetType().GetField("recapLines");
            var lineType = field?.FieldType.GetElementType();
            if (lineType == null)
                throw new MissingFieldException(nameof(LevelDefinition), "recapLines");
            var lines = Array.CreateInstance(lineType, RecapRows.Length);
            for (int i = 0; i < RecapRows.Length; i++)
            {
                var line = Activator.CreateInstance(lineType);
                DialogueAuthoring.SetField(line, "requiresFlags", new[] { RecapRows[i].flag });
                DialogueAuthoring.SetField(line, "text", RecapRows[i].text);
                lines.SetValue(line, i);
            }
            field.SetValue(level, lines);
        }
    }
}
