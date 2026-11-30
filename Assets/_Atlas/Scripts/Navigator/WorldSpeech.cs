using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Core;
using UnityEngine;

/// <summary>
/// Lets the people of the level speak on their own, in Navin's kind of bubble: no E, no pause, no
/// menu of answers — the porter telling you the door is shut while you are still walking up to it.
/// <para>
/// One bubble serves everyone, re-aimed at each speaker (<see cref="SpeechBubble.SetSpeaker"/>), so a
/// scene full of talkers costs one canvas. Lines are queued and said in order; a speaker who is
/// destroyed mid-queue is skipped rather than leaving a bubble floating at nothing.
/// </para>
/// <para>
/// It holds its tongue while a dialogue, a minigame or the duel owns the player, the same rule the
/// navigator's fixed lines follow: being talked at over an open dialogue box reads as a bug.
/// </para>
/// </summary>
public sealed class WorldSpeech : MonoBehaviour
{
    public static WorldSpeech Instance { get; private set; }

    [SerializeField] private SpeechBubble bubble;

    private readonly Queue<Utterance> queue = new Queue<Utterance>();
    private bool busy;
    private PlayerController player;
    private Coroutine aside;
    private Transform asideSpeaker;

    private readonly struct Utterance
    {
        public readonly Transform Speaker;
        public readonly string Text;
        /// <summary>Runs after this line is said and gone. Only the last line of a remark carries one.</summary>
        public readonly Action Then;

        public Utterance(Transform speaker, string text, Action then)
        {
            Speaker = speaker;
            Text = text;
            Then = then;
        }
    }

    /// <summary>
    /// The player is in a box, a minigame or a fight. An aside must not start here, and one already in
    /// the air must stop: it would float over the surface that took over the screen.
    /// </summary>
    public bool IsPlayerBusy => PlayerBusy;

    private bool PlayerBusy
    {
        get
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            return BattleStatus.InBattle ||
                   (player != null && (player.IsDialogueActive || player.ScriptedControl));
        }
    }

    /// <summary>A queued remark is being said, or about to be. A remark has to be said; an aside does not.</summary>
    private bool RemarkActive => busy || queue.Count > 0;

    /// <summary>True while someone is saying something, or about to. Navin waits on this.</summary>
    public bool IsSpeaking => RemarkActive || asideSpeaker != null;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        queue.Clear();
        busy = false;
        aside = null;
        asideSpeaker = null;
        if (bubble != null && bubble.isActiveAndEnabled) bubble.Hide();
    }

    /// <summary>
    /// An aside: someone speaking because the player came near, with no queue and no promise. It lives
    /// while <paramref name="holdWhile"/> holds — leave the radius and it is cut off mid-sentence — and
    /// it never delays a remark, which is a quest event and has to be said. A remark starting takes the
    /// bubble away from it (<see cref="Say"/>), and it refuses to start over one.
    /// </summary>
    /// <returns>False when the bubble was busy, so the caller can try again rather than go quiet.</returns>
    public bool Aside(Transform speaker, string line, Func<bool> holdWhile)
    {
        if (bubble == null || speaker == null || string.IsNullOrWhiteSpace(line) || !isActiveAndEnabled) return false;
        if (RemarkActive || PlayerBusy) return false;
        StopAside(null);
        asideSpeaker = speaker;
        aside = StartCoroutine(RunAside(speaker, line, holdWhile));
        return true;
    }

    /// <summary>
    /// Cuts the aside short. With a speaker it only cuts that speaker's line, so an NPC the player walked
    /// away from cannot silence the one they walked up to.
    /// </summary>
    public void StopAside(Transform speaker)
    {
        if (asideSpeaker == null) return;
        if (speaker != null && asideSpeaker != speaker) return;
        if (aside != null) StopCoroutine(aside);
        aside = null;
        asideSpeaker = null;
        if (bubble != null && bubble.isActiveAndEnabled) bubble.Hide();
    }

    private IEnumerator RunAside(Transform speaker, string line, Func<bool> holdWhile)
    {
        bubble.SetSpeaker(speaker);
        // An aside is only scenery, so it gives way to anything that takes the screen: a box opened in
        // the middle of it, a minigame, the duel. Refusing to start was not enough — a line already in
        // the air used to stay up over the panel that covered it. Without a predicate the line lives by
        // the bubble's own clock and keeps the old behaviour; no caller does that today.
        Func<bool> held = holdWhile == null ? null : () => holdWhile() && !PlayerBusy;
        yield return bubble.Say(line, null, held);
        if (asideSpeaker == speaker)
        {
            asideSpeaker = null;
            aside = null;
        }
    }

    /// <summary>
    /// Queues one speech: a bubble per line, in order, followed by <paramref name="whenFinished"/>.
    /// Does nothing without a bubble, so a scene that never ran the setup simply stays quiet.
    /// </summary>
    public void Say(Transform speaker, string[] lines, Action whenFinished = null)
    {
        if (bubble == null || speaker == null || lines == null || !isActiveAndEnabled)
        {
            whenFinished?.Invoke();
            return;
        }

        StopAside(null); // A remark has to be said; an aside is only scenery.

        int last = -1;
        for (int i = lines.Length - 1; i >= 0; i--)
            if (!string.IsNullOrWhiteSpace(lines[i])) { last = i; break; }
        if (last < 0)
        {
            whenFinished?.Invoke();
            return;
        }

        for (int i = 0; i <= last; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            queue.Enqueue(new Utterance(speaker, lines[i], i == last ? whenFinished : null));
        }
        if (!busy) StartCoroutine(Process());
    }

    private IEnumerator Process()
    {
        busy = true;
        while (queue.Count > 0)
        {
            var said = queue.Dequeue();
            if (said.Speaker == null)
            {
                said.Then?.Invoke();
                continue;
            }
            yield return new WaitUntil(() => !PlayerBusy);
            bubble.SetSpeaker(said.Speaker);
            yield return bubble.Say(said.Text);
            said.Then?.Invoke();
        }
        busy = false;
    }
}
