using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Atlas.Core
{
    /// <summary>Deterministic PT-BR answers about the player's progress. Works without any network.</summary>
    public static class ProgressSummary
    {
        public static List<QuestNodeDefinition> ActiveObjectives(LevelDefinition level, QuestState state) =>
            level.nodes.Where(n => state.CanReach(n) && !string.IsNullOrWhiteSpace(n.objectiveText)).ToList();

        /// <summary>Items the level objective needs. Mission material and kept extras are not objectives.</summary>
        public static List<KeyItem> ObjectiveItems(LevelDefinition level) =>
            level.keyItems.Where(i => i.IsObjective).ToList();

        public static List<KeyItem> MissingItems(LevelDefinition level, QuestState state) =>
            level.keyItems.Where(i => i.IsObjective && !state.items.Contains(i.id)).ToList();

        public static List<KeyItem> OwnedItems(LevelDefinition level, QuestState state) =>
            level.keyItems.Where(i => i.IsObjective && state.items.Contains(i.id)).ToList();

        /// <summary>Kept extras the player owns (weapon, battle consumables), in level order.</summary>
        public static List<KeyItem> KeptItems(LevelDefinition level, QuestState state) =>
            level.keyItems.Where(i => !i.missionItem && i.keptItem && state.items.Contains(i.id)).ToList();

        /// <summary>The mission items in the bag, oldest first. Unregistered ids are dropped.</summary>
        public static List<KeyItem> CarriedItems(LevelDefinition level, QuestState state) =>
            state.Carried.Select(level.FindItem).Where(i => i != null).ToList();

        public static string WhatNow(LevelDefinition level, QuestState state)
        {
            var objectives = ActiveObjectives(level, state);
            if (objectives.Count == 0) return "Por enquanto não há nada novo. Explore a cidade e converse com as pessoas.";
            return string.Join(" ", objectives.Take(3).Select(n => n.objectiveText.Trim()));
        }

        public static string WhatsMissing(LevelDefinition level, QuestState state)
        {
            int total = ObjectiveItems(level).Count;
            if (total == 0) return WhatNow(level, state);
            var missing = MissingItems(level, state);
            if (missing.Count == 0) return "Você já tem tudo o que precisa. Siga em frente!";
            var owned = OwnedItems(level, state);
            string have = owned.Count == 0 ? "Você ainda não tem nenhum." : "Você já tem: " + Names(owned) + ".";
            return $"Ainda faltam {missing.Count} de {total}: {Names(missing)}. {have}";
        }

        public static string WhatLearned(LevelDefinition level, QuestState state)
        {
            if (state.visitedPois.Count == 0) return "Ainda não visitamos nenhum lugar importante. Vamos explorar!";
            return "Já conhecemos: " + string.Join(", ", state.visitedPois.Select(p => p.displayName)) + ".";
        }

        /// <summary>Offline answer for common progress questions; null when the question is not about progress.</summary>
        public static string AnswerOffline(LevelDefinition level, QuestState state, string question)
        {
            string q = question.ToLowerInvariant();
            if (q.Contains("falt") || q.Contains("fragment") || q.Contains("pedaço")) return WhatsMissing(level, state);
            if (q.Contains("aprend") || q.Contains("visit") || q.Contains("conhec")) return WhatLearned(level, state);
            if (q.Contains("fazer") || q.Contains("faço") || q.Contains("agora") || q.Contains("próxim") || q.Contains("onde") || q.Contains("objetivo"))
                return WhatNow(level, state);
            return null;
        }

        /// <summary>Progress block for the Navigator system prompt.</summary>
        public static string Block(LevelDefinition level, QuestState state)
        {
            var sb = new StringBuilder();
            var reached = level.nodes.Where(n => state.HasReached(n.id) && !string.IsNullOrWhiteSpace(n.objectiveText)).Select(n => n.title);
            sb.AppendLine("Etapas concluídas: " + JoinOrNone(reached));
            sb.AppendLine("Objetivos atuais: " + JoinOrNone(ActiveObjectives(level, state).Select(n => n.objectiveText)));
            if (ObjectiveItems(level).Count > 0)
            {
                sb.AppendLine("Itens principais obtidos: " + JoinOrNone(OwnedItems(level, state).Select(i => i.displayName)));
                sb.AppendLine("Itens principais faltando: " + JoinOrNone(MissingItems(level, state).Select(i => i.displayName)));
            }
            // Display name only: a raw id has no player-facing name, so an unregistered one is dropped
            // rather than leaked into the prompt.
            sb.AppendLine("Na bolsa: " + JoinOrNone(CarriedItems(level, state).Select(i => i.displayName)));
            sb.AppendLine("Guardados: " + JoinOrNone(KeptItems(level, state).Select(i => i.displayName)));
            sb.AppendLine("Decisões: " + JoinOrNone(state.flags.Where(f => state.IsDecision(f.Key)).Select(f => $"{f.Key} = {(f.Value ? "sim" : "não")}")));
            sb.Append("Lugares visitados: " + JoinOrNone(state.visitedPois.Select(p => p.displayName)));
            return sb.ToString();
        }

        private static string Names(IEnumerable<KeyItem> items) => string.Join(", ", items.Select(i => i.displayName));

        private static string JoinOrNone(IEnumerable<string> values)
        {
            var list = values.Where(v => !string.IsNullOrWhiteSpace(v)).ToList();
            return list.Count == 0 ? "nenhum" : string.Join("; ", list);
        }
    }
}
