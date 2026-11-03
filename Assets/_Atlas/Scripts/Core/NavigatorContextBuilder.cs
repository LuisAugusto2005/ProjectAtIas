using System.Text;

namespace Atlas.Core
{
    /// <summary>
    /// Builds the Navigator chat system prompt from what the player has already reached.
    /// Unreached nodes and unvisited POIs are never included, which limits spoilers and invented answers.
    /// </summary>
    public static class NavigatorContextBuilder
    {
        public const string GroundingRules =
            "Regras:\n" +
            "- Responda somente com base no contexto abaixo. Se a resposta não estiver nele, diga que ainda não sabe e sugira explorar.\n" +
            "- Nunca invente datas, nomes ou números.\n" +
            "- Nunca revele a solução de enigmas nem as respostas das perguntas da batalha.\n" +
            "- Para dicas, dê primeiro a dica vaga. Dê a dica direta só se o jogador pedir de novo sobre a mesma etapa.\n" +
            "- Responda em português do Brasil, em no máximo três frases curtas, sem emojis e sem listas.";

        public static string Build(LevelDefinition level, QuestState state)
        {
            var sb = new StringBuilder();
            sb.AppendLine(level.navigatorPersonaPrompt?.Trim());
            sb.AppendLine();
            sb.AppendLine(GroundingRules);
            sb.AppendLine();
            sb.AppendLine("## Fase");
            sb.AppendLine(level.baseContext?.Trim());

            sb.AppendLine();
            sb.AppendLine("## O que o jogador já descobriu");
            foreach (var node in level.nodes)
            {
                if (!state.HasReached(node.id)) continue;
                if (!string.IsNullOrWhiteSpace(node.unlockedContext)) sb.AppendLine($"- {node.title}: {node.unlockedContext.Trim()}");
            }

            sb.AppendLine();
            sb.AppendLine("## Dicas para os objetivos atuais");
            foreach (var node in ProgressSummary.ActiveObjectives(level, state))
            {
                if (!string.IsNullOrWhiteSpace(node.hintVague)) sb.AppendLine($"- {node.title} (dica vaga): {node.hintVague.Trim()}");
                if (!string.IsNullOrWhiteSpace(node.hintDirect)) sb.AppendLine($"- {node.title} (dica direta): {node.hintDirect.Trim()}");
            }

            sb.AppendLine();
            sb.AppendLine("## Fatos verificados dos lugares visitados");
            foreach (var poi in state.visitedPois)
                sb.AppendLine($"### {poi.displayName}\n{poi.facts?.Trim()}");

            sb.AppendLine();
            sb.AppendLine("## Progresso");
            sb.Append(ProgressSummary.Block(level, state));
            return sb.ToString();
        }
    }
}
