namespace Atlas.Core
{
    /// <summary>
    /// The credits, written once and read by both the title screen's "Créditos" panel and the end of the ending.
    /// Each section is a heading and its lines. Team, course and tools come from the GDD.
    /// </summary>
    public static class AtlasCredits
    {
        public struct Section
        {
            public string Heading;
            public string[] Lines;

            public Section(string heading, params string[] lines)
            {
                Heading = heading;
                Lines = lines;
            }
        }

        public const string Title = "PROJECT ATLAS";

        public static readonly Section[] Sections =
        {
            new Section("Equipe",
                "Luis Augusto Marques Costa",
                "Paulo Shizuo Vasconcelos Tatibana",
                "Raul Bordallo Faria",
                "Theo Passos Mota Carneiro"),
            new Section("Computação Gráfica e Realidade Virtual",
                "Profa. Andréia Formico",
                "Unifor · Ciência da Computação · 2026.2"),
            new Section("Feito com",
                "Unity 6 (URP) · C#",
                "Blender 4.2 · Python",
                "API do Gemini (o Navin)",
                "TextMeshPro · Input System"),
            new Section("Fontes",
                "Cinzel e EB Garamond (SIL Open Font License)"),
            // TODO(credits): authors and licences of each track (Assets/_Atlas/Audio/Musics).
            new Section("Trilha sonora",
                "Land of the Ancients",
                "Phrygian Reign · Ancestral Cry",
                "Dream Sakura · Honobono Teahouse · Mountain God's Shrine",
                "Moonlight Japanese Harp · Mysterious Kyoto",
                "Shamisen Samurai Rock · Voice of Evening Calm"),
            new Section("Os fatos",
                "Cada fato do jogo vem das fontes listadas no GDD e nos documentos de cada região.",
                "Os mitos foram contados como mitos; as datas são aproximadas."),
        };

        /// <summary>The whole roll as TMP rich text, for a scrolling label.</summary>
        public static string RichText(string accentHex, string dimHex)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"<size=150%><b>{Title}</b></size>\n<color={dimHex}>Quatro lugares. Quatro épocas.</color>\n\n\n");
            foreach (var section in Sections)
            {
                sb.Append($"<color={accentHex}><size=80%>{section.Heading.ToUpperInvariant()}</size></color>\n");
                foreach (var line in section.Lines) sb.Append(line).Append('\n');
                sb.Append("\n\n");
            }
            sb.Append($"<color={dimHex}>Obrigado por jogar.</color>");
            return sb.ToString();
        }
    }
}
