using System;
using System.Linq;
using Atlas.Core;

namespace Atlas.EditorTools.Mesopotamia
{
    internal static partial class MesopotamiaContent
    {
        private const string RecapTitle = "O que Uruk guarda de você";

        /// <summary>The closing card: one line per decision, whichever way it went (flags in requiresFlags syntax).</summary>
        private static readonly (string flag, string text)[] RecapRows =
        {
            ("memoria_fiel", "Na Casa das Tábuas, a tábua ficou com a verdade."),
            ("memoria_fiel=false", "Na Casa das Tábuas, a tábua ficou com a ordem do rei."),
            ("partilha", "A água correu para a cidade e para a aldeia de junco."),
            ("partilha=false", "A água foi primeiro para os campos da cidade, e a aldeia de junco ficou seca."),
            ("ouviu_os_dois", "Você ouviu o Sacerdote de Anu e a Sacerdotisa de Inanna."),
            ("ouviu_os_dois=false", "Você ficou com a versão do Sacerdote de Anu.")
        };

        /// <summary>
        /// Writes LevelDefinition.recapTitle / recapLines. RecapLine only exists on the systems branch, so it is built
        /// by reflection; before the merge this logs a warning and writes nothing.
        /// </summary>
        internal static void WriteRecap(LevelDefinition level)
        {
            SetField(level, "recapTitle", RecapTitle);
            var field = level.GetType().GetField("recapLines");
            var lineType = field?.FieldType.GetElementType();
            if (lineType == null)
            {
                UnityEngine.Debug.LogWarning("[Content] LevelDefinition.recapLines does not exist yet; skipped.");
                return;
            }
            var lines = Array.CreateInstance(lineType, RecapRows.Length);
            for (int i = 0; i < RecapRows.Length; i++)
            {
                var line = Activator.CreateInstance(lineType);
                SetField(line, "requiresFlags", new[] { RecapRows[i].flag });
                SetField(line, "text", RecapRows[i].text);
                lines.SetValue(line, i);
            }
            field.SetValue(level, lines);
        }
    }
}
