using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;

/// <summary>
/// An NPC who speaks for himself when the player comes near, instead of opening a box with nothing in
/// it. A dialogue whose only option is "Até logo." is a dead end — the player reads a line and no choice
/// moves anything — so while the state leaves this one with nothing to decide, the E prompt goes quiet
/// (<see cref="InteractableTarget.Muted"/>) and the line is said in the navigator's bubble instead.
/// <para>
/// The line lives by distance, not by a clock: walk into the radius and he talks, walk out and the
/// bubble is cut off mid-sentence. The same person goes back to being a conversation the moment the
/// state gives him something to decide again, which is why this re-reads on every node and flag.
/// </para>
/// <para>
/// It is also the mouth for the <see cref="DialogueAsset.farewell"/>: when a conversation closes, the
/// box does not simply vanish — the person answers over their own head, within the same radius. One
/// mouth, one cooldown, one place that decides what this person is saying.
/// </para>
/// </summary>
[RequireComponent(typeof(InteractableTarget))]
public sealed class NpcAside : MonoBehaviour
{
    [Tooltip("Onde ele começa a falar, em metros.")]
    [Min(0f)] public float radius = 6f;
    [Tooltip("Folga para sair: ele cala em radius + isto, para não piscar na borda.")]
    [Min(0f)] public float exitPadding = 0.8f;
    [Tooltip("Tempo mínimo entre duas falas suas, para reentrar não virar gagueira.")]
    [Min(0f)] public float repeatDelay = 12f;
    [Tooltip("Altura da boca: o rabo do balão aponta para o rosto, não para os pés.")]
    [Min(0f)] public float headHeight = 1.8f;
    [Tooltip("Despedida: quanto tempo ela fica no ar, em segundos.")]
    [Min(0.5f)] public float farewellHold = 4f;

    private const string MouthName = "Fala";
    /// <summary>
    /// A goodbye waits this long before it starts. The box clears <c>IsDialogueActive</c> in the same
    /// call that raises <c>ConversationEnded</c>, but a choice that opens a minigame only claims the
    /// screen a frame later (<c>MinigameStation</c> opens on the next frame): starting sooner would
    /// flash a line over the panel that is about to cover it.
    /// </summary>
    private const float FarewellSettle = 0.15f;
    /// <summary>And it gives up after this: a goodbye that arrives late is worse than none.</summary>
    private const float FarewellWindow = 0.6f;

    private InteractableTarget target;
    private QuestState state;
    private Transform player;
    private Transform mouth;
    private bool oneWay;
    private DialogueSession.OneWayLine line;
    private bool inside;
    private bool spoken;
    private float nextAt;
    private float farewellFrom = -1f;

    private void Awake() => target = GetComponent<InteractableTarget>();

    private void Start()
    {
        state = LevelSession.Current != null ? LevelSession.Current.State : null;
        if (state != null)
        {
            state.NodeReached += OnNodeReached;
            state.FlagChanged += OnFlagChanged;
        }
        if (target != null) target.ConversationEnded += OnConversationEnded;
        Reread();
    }

    private void OnDestroy()
    {
        if (state != null)
        {
            state.NodeReached -= OnNodeReached;
            state.FlagChanged -= OnFlagChanged;
        }
        if (target != null) target.ConversationEnded -= OnConversationEnded;
        Quiet();
        if (target != null) target.Muted = false;
    }

    private void OnDisable()
    {
        Quiet();
        if (target != null) target.Muted = false;
        inside = false;
        farewellFrom = -1f;
    }

    /// <summary>
    /// The box closed, by the goodbye option or by Esc: he answers over his own head either way. The
    /// state changed inside the conversation only lands here, because <see cref="Reread"/> refuses to
    /// run mid-talk — so this is also where someone who just became one-way goes quiet.
    /// </summary>
    private void OnConversationEnded()
    {
        if (target != null && target.dialogue != null && target.dialogue.HasFarewell && Time.time >= nextAt)
            farewellFrom = Time.time + FarewellSettle;
        Reread();
    }

    private void OnEnable()
    {
        if (state != null) Reread();
    }

    private void OnNodeReached(string node) => Reread();

    private void OnFlagChanged(string flag, bool value) => Reread();

    /// <summary>
    /// Asks the dialogue whether there is anything to decide right now. Never while the player is in the
    /// conversation: muting someone mid-talk would shut the box in their face.
    /// </summary>
    private void Reread()
    {
        if (target == null || target.IsInConversation) return;
        oneWay = DialogueSession.TryReadOneWayLine(target.dialogue, out line) &&
                 !string.IsNullOrWhiteSpace(line.Text);
        target.Muted = oneWay;
        if (!oneWay) Quiet();
    }

    private void Update()
    {
        if (player == null)
        {
            var controller = FindFirstObjectByType<PlayerController>();
            if (controller == null) return;
            player = controller.transform;
        }

        // The distance is tracked for everyone, not only for the one-way people. A person with a goodbye
        // is by definition NOT one-way, and his farewell lives by this same radius: gating this on
        // `oneWay` left `inside` false for him forever, and the goodbye was cut before its first letter.
        float reach = inside ? radius + exitPadding : radius;
        float sqr = (player.position - transform.position).sqrMagnitude;
        bool near = sqr <= reach * reach;
        if (near != inside)
        {
            inside = near;
            if (!inside)
            {
                Quiet();
                spoken = false;
                farewellFrom = -1f; // He is not going to shout a goodbye across the field.
                return;
            }
        }
        if (!inside || WorldSpeech.Instance == null) return;

        // A pending goodbye comes first and alone: letting the one-way path run in the same frame would
        // have his new idle line replace his own goodbye mid-word (Aside cuts a running aside).
        if (farewellFrom > 0f) { TryFarewell(); return; }

        if (!oneWay || spoken || Time.time < nextAt) return;
        // Refused means the bubble is busy with a remark or the player is in a box. Keep trying while
        // he is near instead of starting the cooldown, or he would owe the player a line he never said.
        if (!WorldSpeech.Instance.Aside(Mouth(), line.Text, () => inside)) return;
        spoken = true;
        nextAt = Time.time + repeatDelay;

        // The opener's effects go through the same door a conversation uses, so QuestNpcTrigger turns
        // them into flags and nodes; and the node counts as heard, so a second telling can use againText.
        target.ReportChoice(line.Opener);
        DialogueSession.Remember(target.dialogue, line.Node, -1);
        Reread();
    }

    /// <summary>
    /// Says the goodbye, or drops it. It is dropped when the window closes or when something took the
    /// screen — a minigame the goodbye itself opened, the duel, or a remark holding the bubble, since a
    /// remark is a quest event and outranks a goodbye.
    /// </summary>
    private void TryFarewell()
    {
        if (Time.time < farewellFrom) return;
        if (Time.time > farewellFrom + FarewellWindow || WorldSpeech.Instance.IsPlayerBusy)
        {
            farewellFrom = -1f;
            return;
        }
        float until = Time.time + farewellHold;
        if (!WorldSpeech.Instance.Aside(Mouth(), target.dialogue.farewell,
                () => inside && Time.time < until && !target.IsInConversation)) return;
        farewellFrom = -1f;
        // It counts as this mouth having spoken, which is what keeps his idle line from talking over it.
        spoken = true;
        nextAt = Time.time + repeatDelay;
    }

    private void Quiet()
    {
        if (WorldSpeech.Instance != null && mouth != null) WorldSpeech.Instance.StopAside(mouth);
    }

    /// <summary>The same child <c>NpcRemark</c> speaks from, so one NPC never grows two mouths.</summary>
    private Transform Mouth()
    {
        if (mouth != null) return mouth;
        mouth = transform.Find(MouthName);
        if (mouth == null)
        {
            mouth = new GameObject(MouthName).transform;
            mouth.SetParent(transform, false);
            mouth.localPosition = new Vector3(0f, headHeight, 0f);
        }
        return mouth;
    }
}
