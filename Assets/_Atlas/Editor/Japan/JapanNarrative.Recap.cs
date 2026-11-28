using System;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Japan
{
    internal static partial class JapanNarrative
    {
        private const string RecapTitle = "O que o vale guarda de você";

        /// <summary>The closing card: one line per decision, whichever way it went (flags in requiresFlags syntax).</summary>
        private static readonly (string flag, string text)[] RecapRows =
        {
            ("forja_paciente", "Na forja, a lâmina esperou o polidor, com calma."),
            ("forja_paciente=false", "Na forja, a lâmina foi entregue ao samurai na hora, sem esperar o polidor."),
            ("acolheu_estrangeiro", "Na vila de pescadores, você abrigou o náufrago e o levou ao magistrado."),
            ("acolheu_estrangeiro=false", "Na vila de pescadores, você entregou o náufrago logo às autoridades."),
            ("dois_caminhos", "No santuário, você ouviu a Miko e também o Monge."),
            ("dois_caminhos=false", "No santuário, você ficou só com o caminho da Miko.")
        };

        /// <summary>Writes LevelDefinition.recapTitle / recapLines (RecapLine built by reflection, as in Mesopotamia).</summary>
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
