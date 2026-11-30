using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Atlas.Core
{
    /// <summary>Deterministic PT-BR answers about the player's progress. Works without any network.</summary>
    public static class ProgressSummary
    {
        /// <summary>
        /// What the player could do next, in level order. A node whose quest is not listed yet is left
        /// out, or Navin would announce the duel while the player is still being told to go and learn.
        /// </summary>
        public static List<QuestNodeDefinition> ActiveObjectives(LevelDefinition level, QuestState state) =>
            level.nodes.Where(n => state.CanReach(n) && !string.IsNullOrWhiteSpace(n.objectiveText) &&
                                   IsOfAListedQuest(level, state, n.id)).ToList();

        /// <summary>True for a node owned by no quest at all (the city gate) or by one already listed.</summary>
        private static bool IsOfAListedQuest(LevelDefinition level, QuestState state, string nodeId)
        {
            var quest = QuestProgress.QuestContaining(level, nodeId);
            return quest == null || QuestProgress.IsListed(level, state, quest);
        }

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

        /// <summary>The diary: journal text of every reached node that has one, in level order. Marker nodes never appear.</summary>
        public static List<QuestNodeDefinition> Journal(LevelDefinition level, QuestState state) =>
            level.nodes.Where(n => state.HasReached(n.id) && !string.IsNullOrWhiteSpace(n.journalText)).ToList();

        public static string WhatLearned(LevelDefinition level, QuestState state)
        {
            var journal = Journal(level, state);
            if (journal.Count > 0)
                return "Até agora, anotei: " + string.Join(" ", journal.Skip(Math.Max(0, journal.Count - 4)).Select(n => n.journalText.Trim()));
            if (state.visitedPois.Count == 0) return "Ainda não anotei nada no diário. Vamos explorar e conversar com as pessoas!";
            return "Já conhecemos: " + string.Join(", ", state.visitedPois.Select(p => p.displayName)) + ".";
        }

        /// <summary>
        /// Where to get an item, from reachable nodes that grant or consume it: a vague hint first, the direct one
        /// when asked again. Owned items and items nothing reachable grants are answered honestly.
        /// </summary>
        public static string WhereIs(LevelDefinition level, QuestState state, KeyItem item)
        {
            if (state.Has(item.id)) return $"Você já está com {item.displayName.ToLowerInvariant()}.";
            // A node that grants it, else the reachable node that consumes it (a prop's dialogue grants most mission
            // items, so the quest step that uses the item is the one that knows where it comes from).
            var source = level.nodes.FirstOrDefault(n => state.CanReach(n) && n.grantsItems != null && Array.IndexOf(n.grantsItems, item.id) >= 0)
                      ?? level.nodes.FirstOrDefault(n => state.CanReach(n) && n.removesItems != null && Array.IndexOf(n.removesItems, item.id) >= 0);
            if (source == null) return $"Ainda não sei onde achar {item.displayName.ToLowerInvariant()}. Vamos conversar com mais gente.";
            state.hintsAsked.TryGetValue(item.id, out int asked);
            state.hintsAsked[item.id] = asked + 1;
            string vague = !string.IsNullOrWhiteSpace(source.hintVague) ? source.hintVague : source.objectiveText;
            string direct = !string.IsNullOrWhiteSpace(source.hintDirect) ? source.hintDirect : vague;
            string hint = asked == 0 ? vague : direct;
            return string.IsNullOrWhiteSpace(hint) ? $"Ainda não sei onde achar {item.displayName.ToLowerInvariant()}." : hint.Trim();
        }

        /// <summary>Lower case without accents, so "agua", "água" and "ÁGUA" match each other.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder();
            foreach (char c in text.Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        private static readonly string[] Stop = { "de", "do", "da", "dos", "das", "para", "com", "que", "uma", "um", "voce", "esta", "isso", "onde", "como", "qual", "quem" };

        private static List<string> Words(string text) =>
            Regex.Split(Normalize(text), "[^a-z0-9]+").Where(w => w.Length >= 4 && Array.IndexOf(Stop, w) < 0).Distinct().ToList();

        /// <summary>
        /// Deterministic answer for any question, no network. In order: where-is, missing, learned, what-now (with a hint),
        /// keyword search over the diary, then an honest "not in my diary".
        /// </summary>
        public static string AnswerOffline(LevelDefinition level, QuestState state, string question)
        {
            string q = Normalize(question);
            var asked = Words(question);

            bool wantsPlace = new[] { "onde", "como", "acho", "achar", "encontr", "pego", "pegar", "consigo", "conseguir", "arranj" }.Any(q.Contains);
            if (wantsPlace)
            {
                KeyItem best = null;
                int bestHits = 0;
                foreach (var item in level.keyItems)
                {
                    int hits = Words(item.displayName).Count(asked.Contains);
                    if (hits > bestHits) { best = item; bestHits = hits; }
                }
                if (best != null) return WhereIs(level, state, best);
            }

            if (q.Contains("falt") || q.Contains("fragment") || q.Contains("objeto") || q.Contains("tesouro") || q.Contains("pedaco")) return WhatsMissing(level, state);
            if (q.Contains("aprend") || q.Contains("diari") || q.Contains("descobr") || q.Contains("visit") || q.Contains("conhec"))
                return WhatLearned(level, state);
            if (q.Contains("fazer") || q.Contains("faco") || q.Contains("agora") || q.Contains("proxim") || q.Contains("objetivo") || q.Contains("devo") || wantsPlace)
            {
                string now = WhatNow(level, state);
                var first = ActiveObjectives(level, state).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n.hintVague));
                return first == null ? now : now + " " + first.hintVague.Trim();
            }

            var matches = Journal(level, state)
                .Select(n => (n, hits: Words(n.title + " " + n.journalText).Count(asked.Contains)))
                .Where(m => m.hits > 0).OrderByDescending(m => m.hits).Take(2).Select(m => m.n.journalText.Trim()).ToList();
            if (matches.Count > 0) return string.Join(" ", matches);
            return "Isso ainda não está no meu diário. Vamos explorar e conversar com as pessoas.";
        }

        /// <summary>Progress block for the Navigator system prompt.</summary>
        public static string Block(LevelDefinition level, QuestState state)
        {
            var sb = new StringBuilder();
            var reached = level.nodes.Where(n => state.HasReached(n.id) && (!string.IsNullOrWhiteSpace(n.objectiveText) || !string.IsNullOrWhiteSpace(n.journalText))).Select(n => n.title);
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
