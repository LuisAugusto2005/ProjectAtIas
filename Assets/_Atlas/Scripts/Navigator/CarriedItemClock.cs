using System;
using Atlas.Core;
using Atlas.Exploration;
using UnityEngine;

/// <summary>
/// Alguns materiais de missão não esperam: a brasa apaga, a argila seca. Este relógio queima o
/// item na mão e o retira quando o tempo acaba.
/// <para>
/// Correr gasta mais rápido — o ar apaga o carvão. É de propósito: a travessia da cidade é o
/// puzzle, e o jeito de atravessá-la bem é andar e olhar em volta, não segurar Shift. Sem isso,
/// 190 m de Uruk são só chão entre dois diálogos.
/// </para>
/// </summary>
[DisallowMultipleComponent]
public sealed class CarriedItemClock : MonoBehaviour
{
    [Serializable]
    public sealed class Burn
    {
        [Tooltip("Id do item que queima.")]
        public string itemId;
        [Tooltip("Segundos andando até acabar.")]
        [Min(1f)] public float seconds = 75f;
        [Tooltip("Quantas vezes mais rápido enquanto o jogador corre.")]
        [Min(1f)] public float runMultiplier = 3f;
        [Tooltip("Flag gravada ao acabar — o mundo pode reagir a ter deixado apagar.")]
        public string expiredFlag = "";
    }

    public Burn[] burns = Array.Empty<Burn>();

    public static CarriedItemClock Instance { get; private set; }

    /// <summary>Quanto resta, de 1 a 0. Vale 1 quando o que está na mão não queima.</summary>
    public float Remaining01 { get; private set; } = 1f;

    /// <summary>O item que está queimando agora, ou null.</summary>
    public string BurningItem { get; private set; }

    /// <summary>Disparado quando o tempo acaba e o item é retirado.</summary>
    public event Action<string> Expired;

    private LevelSession session;
    private PlayerController player;
    private Burn active;
    private float left;

    private void Awake() => Instance = this;
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (session?.State != null)
        {
            session.State.ItemCarried -= OnCarried;
            session.State.ItemRemoved -= OnDropped;
            session.State.ItemDiscarded -= OnDiscarded;
        }
    }

    private void Start()
    {
        session = LevelSession.Current;
        if (session == null)
        {
            enabled = false;
            return;
        }
        player = FindFirstObjectByType<PlayerController>();
        session.State.ItemCarried += OnCarried;
        session.State.ItemRemoved += OnDropped;
        session.State.ItemDiscarded += OnDiscarded;
        foreach (var burn in burns)
            if (burn != null && !string.IsNullOrEmpty(burn.expiredFlag)) session.State.worldFlags.Add(burn.expiredFlag);
        foreach (var id in session.State.Carried) OnCarried(id);
    }

    // Only the burning item touches the clock: picking up anything else used to restart it.
    private void OnCarried(string id)
    {
        var burn = Find(id);
        if (burn == null || active != null) return;
        active = burn;
        BurningItem = id;
        left = burn.seconds;
        Remaining01 = 1f;
        session.State.BurningItem = id;
        session.State.CarriedRemaining01 = 1f;
    }

    private void OnDropped(string id)
    {
        if (BurningItem != id) return;
        active = null;
        BurningItem = null;
        Remaining01 = 1f;
        session.State.BurningItem = null;
        session.State.CarriedRemaining01 = 1f;
    }

    /// <summary>True for an item that burns: putting it down puts it out, so it leaves no pickup behind.</summary>
    public bool Burns(string id) => Find(id) != null;

    // Dropping a burning item puts it out for good: same outcome as running out of time.
    private void OnDiscarded(string id)
    {
        var burn = Find(id);
        if (burn == null) return;
        if (!string.IsNullOrEmpty(burn.expiredFlag)) session.State.SetFlag(burn.expiredFlag, true);
        WentOut(id);
    }

    private readonly System.Collections.Generic.Dictionary<string, int> timesOut = new System.Collections.Generic.Dictionary<string, int>();

    // Navin comments every time: the first line explains, the next ones are drier (KeyItem.expiredLine / expiredLineAgain).
    private void WentOut(string id)
    {
        timesOut.TryGetValue(id, out int times);
        timesOut[id] = ++times;
        Expired?.Invoke(id);
        NavigatorBrain.Instance?.SayFixed(session.Definition.FindItem(id)?.ExpiredBubbles(times));
    }

    private Burn Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var burn in burns)
            if (burn != null && burn.itemId == id) return burn;
        return null;
    }

    private void Update()
    {
        if (active == null) return;

        // The ember waits while the player talks or plays a minigame (ScriptedControl covers both).
        bool paused = player != null && (player.IsDialogueActive || player.ScriptedControl);
        if (paused) return;
        // Scaled: o menu de pausa para o tempo, e a brasa deve esperar junto.
        left = BurnClock.Step(left, Time.deltaTime, active.runMultiplier, IsRunning, paused);
        Remaining01 = Mathf.Clamp01(left / active.seconds);
        session.State.CarriedRemaining01 = Remaining01;
        if (left > 0f) return;

        string spent = BurningItem;
        var expired = active;
        active = null;
        BurningItem = null;
        Remaining01 = 0f;

        if (!string.IsNullOrEmpty(expired.expiredFlag))
            session.State.SetFlag(expired.expiredFlag, true);
        session.State.RemoveItem(spent); // isto também limpa a HUD (e o BurningItem)
        WentOut(spent);
    }

    private bool IsRunning =>
        player != null && player.CurrentSpeed > player.walkSpeed + 0.2f;
}
