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
            session.State.ItemDropped -= OnDropped;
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
        session.State.ItemDropped += OnDropped;
        OnCarried(session.State.CarriedItem);
    }

    private void OnCarried(string id)
    {
        active = Find(id);
        BurningItem = active != null ? id : null;
        left = active != null ? active.seconds : 0f;
        Remaining01 = 1f;
    }

    private void OnDropped(string id)
    {
        if (BurningItem != id) return;
        active = null;
        BurningItem = null;
        Remaining01 = 1f;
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

        // Scaled: o menu de pausa para o tempo, e a brasa deve esperar junto.
        left -= Time.deltaTime * (IsRunning ? active.runMultiplier : 1f);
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
        session.State.RemoveItem(spent); // isto também limpa a HUD
        Expired?.Invoke(spent);
    }

    private bool IsRunning =>
        player != null && player.CurrentSpeed > player.walkSpeed + 0.2f;
}
