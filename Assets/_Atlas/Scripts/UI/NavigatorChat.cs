using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Core;
using Atlas.Gemini;

namespace Atlas.UI
{
    /// <summary>
    /// Pause menu chat with the level's Navigator. Free questions go to Gemini with a prompt grounded in
    /// the player's progress; progress questions always have a deterministic answer, so it works offline.
    /// </summary>
    public sealed class NavigatorChat
    {
        public const int MaxInputLength = 300;
        public const string OfflineReply = "Não consigo pensar agora. Posso te contar seu progresso: use os botões abaixo.";

        private readonly List<GeminiMessage> history = new List<GeminiMessage>();
        private readonly int maxTurns;

        public bool Busy { get; private set; }

        /// <summary>"Navin sem conexão: respondendo pelo diário" when Gemini is set up but unreachable; else null.</summary>
        public string Notice { get; private set; }

        public const string OfflineNotice = "Navin sem conexão: respondendo pelo diário.";

        public NavigatorChat(int maxTurns = 8) => this.maxTurns = maxTurns;

        public void Clear() => history.Clear();

        public IEnumerator Ask(LevelSession session, string question, Action<string> onReply)
        {
            question = question?.Trim();
            if (Busy || string.IsNullOrEmpty(question) || session == null || session.Definition == null) yield break;
            if (question.Length > MaxInputLength) question = question.Substring(0, MaxInputLength);

            Busy = true;
            string reply = null;
            var service = GeminiService.EnsureInstance();
            if (service.IsConfigured)
                yield return service.Chat(NavigatorContextBuilder.Build(session.Definition, session.State), question,
                    history.ToArray(), r => reply = r);
            Notice = service.IsConfigured && string.IsNullOrEmpty(reply) && service.LastStatus == GeminiStatus.Offline ? OfflineNotice : null;
            if (string.IsNullOrEmpty(reply))
                reply = ProgressSummary.AnswerOffline(session.Definition, session.State, question) ?? OfflineReply;
            Remember(question, reply); // offline turns stay in the history too, so a later Gemini answer sees them
            Busy = false;
            onReply?.Invoke(reply);
        }

        /// <summary>Answers a quick button from quest state; Gemini only rephrases it in the Navigator's voice.</summary>
        public IEnumerator AskQuick(LevelSession session, string label, string deterministicAnswer, Action<string> onReply)
        {
            if (Busy || session == null || session.Definition == null) yield break;
            Busy = true;
            string reply = null;
            var service = GeminiService.EnsureInstance();
            if (service.IsConfigured)
                yield return service.Chat(NavigatorContextBuilder.Build(session.Definition, session.State),
                    $"O jogador perguntou: {label}\nReescreva esta resposta com a sua voz, sem acrescentar fatos nem objetivos novos:\n{deterministicAnswer}",
                    null, r => reply = r);
            Notice = service.IsConfigured && string.IsNullOrEmpty(reply) && service.LastStatus == GeminiStatus.Offline ? OfflineNotice : null;
            if (string.IsNullOrEmpty(reply)) reply = deterministicAnswer;
            Remember(label, reply);
            Busy = false;
            onReply?.Invoke(reply);
        }

        private void Remember(string question, string reply)
        {
            history.Add(new GeminiMessage("user", question));
            history.Add(new GeminiMessage("model", reply));
            int excess = history.Count - maxTurns * 2;
            if (excess > 0) history.RemoveRange(0, excess);
        }
    }
}
