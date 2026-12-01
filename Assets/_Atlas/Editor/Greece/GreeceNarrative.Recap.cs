using System;
using Atlas.Core;
using Atlas.EditorTools.Content;

namespace Atlas.EditorTools.Greece
{
    internal static partial class GreeceNarrative
    {
        private const string RecapTitle = "O que a Grécia guarda de você";

        /// <summary>The closing card: one line per decision, whichever way it went (flags in requiresFlags syntax).</summary>
        private static readonly (string flag, string text)[] RecapRows =
        {
            ("voto_proprio", "Na ágora, você devolveu o caco ao Oleiro, e ele votou no que acreditava."),
            ("voto_proprio=false", "Na ágora, você escreveu no caco do Oleiro o nome do rival dele."),
            ("falange", "Na corrida de Esparta, você voltou para levantar o Lícon."),
            ("falange=false", "Na corrida de Esparta, você seguiu sozinho e chegou primeiro."),
            ("ouviu_os_dois", "Na Acrópole, você ouviu Atena e também o lado de Poseidon."),
            ("ouviu_os_dois=false", "Na Acrópole, você ficou com o lado de Atena.")
        };

        /// <summary>Writes LevelDefinition.recapTitle / recapLines (RecapLine built by reflection, as in Japan).</summary>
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
