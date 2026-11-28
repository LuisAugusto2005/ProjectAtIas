using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Arena do chefe: quando o jogador entra no gatilho, os portões sobem do chão e trancam a arena,
/// as barreiras extras (por cima dos muros) são ligadas e onFightStarted é chamado (spawn do chefe, música...).
/// Quando o chefe morrer, chame Clear(); se o jogador morrer, chame ResetArena().
/// </summary>
[RequireComponent(typeof(Collider))]
public class BossArena : MonoBehaviour
{
    [SerializeField] private string playerTag = "Player";
    [Tooltip("Desligado = a arena não tranca ninguém. Ligue quando o chefe já estiver pronto (onFightStarted e Clear() conectados), senão o jogador fica preso.")]
    [SerializeField] private bool armed = false;

    [Header("Portões")]
    [Tooltip("Portões que ficam enterrados (abertos) e sobem para trancar a arena")]
    [SerializeField] private Transform[] gates = new Transform[0];
    [SerializeField] private float gateTravel = 6.3f;
    [SerializeField] private float gateSpeed = 4f;

    [Header("Luta")]
    [Tooltip("Colisões ligadas só durante a luta (impedem fugir subindo no zigurate e pulando os muros)")]
    [SerializeField] private GameObject fightBlockers;
    [SerializeField] private Transform bossSpawnPoint;
    [SerializeField] private Transform playerStartPoint;
    [Tooltip("Se ligado, depois de vencer a arena não tranca de novo")]
    [SerializeField] private bool onlyOnce = true;

    public UnityEvent onFightStarted;
    public UnityEvent onArenaCleared;

    public bool FightActive { get; private set; }
    public bool Cleared { get; private set; }
    public Transform BossSpawnPoint => bossSpawnPoint;
    public Transform PlayerStartPoint => playerStartPoint;

    private Vector3[] openPositions;
    private Coroutine gateRoutine;

    private void Reset() => GetComponent<Collider>().isTrigger = true;

    private void Awake()
    {
        openPositions = new Vector3[gates.Length];
        for (int i = 0; i < gates.Length; i++)
            if (gates[i] != null) openPositions[i] = gates[i].localPosition;
        if (fightBlockers != null) fightBlockers.SetActive(false);
    }

    public bool Armed
    {
        get => armed;
        set => armed = value;
    }

    /// <summary>Liga a arena (o duelo está liberado). BattleController.onUnlocked chama isto.</summary>
    public void Arm() => armed = true;

    [Tooltip("Começa a luta também se o jogador já estiver dentro quando a arena é armada (Japão: a rocha sagrada " +
             "fica na borda do palco, e quem resolve o ramo de sakaki já está lá dentro). Desligado: só ao entrar.")]
    public bool startIfAlreadyInside;

    private void OnTriggerEnter(Collider other)
    {
        if (!armed || FightActive || (onlyOnce && Cleared)) return;
        if (!other.CompareTag(playerTag) && other.GetComponentInParent<PlayerController>() == null) return;
        StartFight();
    }

    // Armed while the player stands inside: wait until the puzzle panel and any talk are closed, then begin.
    private void OnTriggerStay(Collider other)
    {
        if (!startIfAlreadyInside || !armed || FightActive || (onlyOnce && Cleared)) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.ScriptedControl || player.IsDialogueActive || Atlas.UI.MinigameStatus.IsOpen) return;
        StartFight();
    }

    public void StartFight()
    {
        if (FightActive) return;
        FightActive = true;
        MoveGates(true);
        if (fightBlockers != null) fightBlockers.SetActive(true);
        onFightStarted?.Invoke();
    }

    /// <summary>Chefe derrotado: abre a arena</summary>
    public void Clear()
    {
        if (!FightActive) return;
        FightActive = false;
        Cleared = true;
        MoveGates(false);
        if (fightBlockers != null) fightBlockers.SetActive(false);
        onArenaCleared?.Invoke();
    }

    /// <summary>Volta tudo ao estado inicial (ex.: o jogador morreu e vai tentar de novo)</summary>
    public void ResetArena()
    {
        FightActive = false;
        Cleared = false;
        MoveGates(false);
        if (fightBlockers != null) fightBlockers.SetActive(false);
    }

    private void MoveGates(bool closed)
    {
        if (gateRoutine != null) StopCoroutine(gateRoutine);
        gateRoutine = StartCoroutine(GateRoutine(closed));
    }

    private IEnumerator GateRoutine(bool closed)
    {
        bool moving = true;
        while (moving)
        {
            moving = false;
            for (int i = 0; i < gates.Length; i++)
            {
                if (gates[i] == null) continue;
                Vector3 target = openPositions[i] + (closed ? Vector3.up * gateTravel : Vector3.zero);
                gates[i].localPosition = Vector3.MoveTowards(gates[i].localPosition, target, gateSpeed * Time.deltaTime);
                if (gates[i].localPosition != target) moving = true;
            }
            yield return null;
        }
        gateRoutine = null;
    }

    private void OnDrawGizmos()
    {
        if (bossSpawnPoint != null)
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(bossSpawnPoint.position, 1.5f);
            Gizmos.DrawRay(bossSpawnPoint.position, bossSpawnPoint.forward * 3f);
        }
        if (playerStartPoint != null)
        {
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.8f);
            Gizmos.DrawWireSphere(playerStartPoint.position, 0.8f);
            Gizmos.DrawRay(playerStartPoint.position, playerStartPoint.forward * 2f);
        }
    }
}
