using System.Collections;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Atlas.UI
{
    public enum MinigameKind
    {
        Receipt,
        Mosaic,
        Balance,
        Sequence, // appended: the kind is serialized as an int in scenes
        Fishing // likewise: append, never insert, or every station saved in a scene changes kind
    }

    /// <summary>
    /// A place in the world where a minigame happens: the receipt beside the scribe's desk (line A), the cone
    /// wall in the Eanna courtyard (final puzzle).
    /// <para>
    /// It sits on an object with an <see cref="InteractableTarget"/> (a <c>PropInteractable</c> with a one-node
    /// dialogue) and keeps that target switched off until <see cref="solvesNode"/> can be reached, so the player
    /// can neither see a prompt nor solve a puzzle whose result would be dropped. When the conversation ends, the
    /// minigame opens; solving it reaches the node through <see cref="LevelSession"/>. Esc / B closes it at any
    /// time and talking again reopens it where the player left it: the puzzle is dropped only once solved.
    /// </para>
    /// </summary>
    [RequireComponent(typeof(InteractableTarget))]
    public sealed class MinigameStation : MonoBehaviour
    {
        public MinigameKind kind;
        [Tooltip("Id do QuestNodeDefinition alcançado ao resolver: line_a.puzzle ou final_puzzle.")]
        public string solvesNode = "";
        [Tooltip("Recibo: o que cada linha conta, em PT-BR (rações, trabalhadores, jarros; nunca volume de cevada).")]
        public string[] lineLabels = new string[0];
        [Tooltip("Recibo: quantas, na mesma ordem de lineLabels.")]
        public int[] lineCounts = new int[0];
        [Tooltip("Mosaico: cones por linha e número de linhas.")]
        public Vector2Int mosaicSize = new Vector2Int(12, 6);
        [Tooltip("Equilíbrio: quantos segundos de viga no fio a água leva para encher o sulco.")]
        [Min(0.1f)] public float balanceSeconds = 10f;
        [Tooltip("Equilíbrio: meia largura da faixa do fio, em inclinação (0 a 1). É esta faixa que " +
                 "o tabuleiro desenha, então aumentar aqui aumenta as duas juntas.")]
        [Range(0.05f, 0.9f)] public float balanceTolerance = 0.3f;
        [Tooltip("Equilíbrio: quanto a viga cai por segundo para o lado pesado.")]
        [Min(0.05f)] public float balanceDrift = 0.55f;
        [Tooltip("Equilíbrio: quantos segundos de água o balde entorna por segundo fora do fio. " +
                 "0 perdoa tudo; acima de 1 perde mais rápido do que enche.")]
        [Min(0f)] public float balanceSpill = 0.8f;
        [Tooltip("Equilíbrio: título do painel. Vazio: o texto do shaduf.")]
        public string balanceTitle = "";
        [Tooltip("Equilíbrio: instrução do painel, em PT-BR. Vazio: o texto do shaduf.")]
        [TextArea(2, 4)] public string balanceHint = "";
        [Tooltip("Equilíbrio: linha de estado, em PT-BR: resolvido, na faixa, caindo ({0} = esquerda/direita). " +
                 "Vazio: o texto do shaduf.")]
        public string[] balanceReadouts = new string[0];
        [Tooltip("Sequência: título do painel, em PT-BR.")]
        public string sequenceTitle = "";
        [Tooltip("Sequência: instrução do painel, em PT-BR.")]
        [TextArea(2, 4)] public string sequenceHint = "";
        [Tooltip("Sequência: os passos na ordem CERTA, em PT-BR. O painel os embaralha.")]
        public string[] sequenceSteps = new string[0];
        [Tooltip("Pesca: quantos segundos de colchete em cima do peixe, no total, para fisgá-lo.")]
        [Min(0.1f)] public float fishingSeconds = 5f;
        [Tooltip("Pesca: altura do colchete como fração da linha inteira (0 a 1). É este colchete que " +
                 "o tabuleiro desenha, então aumentar aqui aumenta os dois juntos.")]
        [Range(0.05f, 0.9f)] public float fishingBarFraction = 0.22f;
        [Tooltip("Pesca: quanto o peixe percorre da linha por segundo. Uma arrancada em cada cinco é mais rápida.")]
        [Min(0.05f)] public float fishingFishSpeed = 0.32f;
        [Tooltip("Pesca: quanto da fisgada se perde por segundo com o colchete fora do peixe. " +
                 "0 perdoa tudo; acima de 1/fishingSeconds perde mais rápido do que enche.")]
        [Min(0f)] public float fishingDrain = 0.09f;
        [Tooltip("Pesca: título do painel, em PT-BR. Vazio: o texto do remanso.")]
        public string fishingTitle = "";
        [Tooltip("Pesca: instrução do painel, em PT-BR. Vazio: o texto do remanso.")]
        [TextArea(2, 4)] public string fishingHint = "";
        [Tooltip("Pesca: linha de estado, em PT-BR: fisgado, em cima, escapando ({0} = subindo/descendo). " +
                 "Vazio: o texto do remanso.")]
        public string[] fishingReadouts = new string[0];
        [Tooltip("Dono do objeto: o minijogo liga e desliga o InteractableTarget conforme pode ser " +
                 "resolvido. Desmarque quando a estação mora numa PESSOA — desligar o alvo dela " +
                 "calaria o NPC inteiro.")]
        public bool ownsTarget = true;
        [Tooltip("Id que a escolha de diálogo carrega em opensPuzzle para pedir este minijogo. " +
                 "Vazio: qualquer conversa que termine o abre, que é o certo para um objeto.")]
        public string opensOnChoice = "";
        public Color holoColor = HoloStyle.Accent;
        [Tooltip("Quanto tempo o painel mostra o resultado antes de fechar.")]
        [Min(0f)] public float solvedHoldSeconds = 1.4f;

        public bool IsOpen { get; private set; }
        /// <summary>The puzzle in progress (one of the two is set), kept across close and reopen until solved.</summary>
        public ReceiptPuzzle Receipt { get; private set; }
        public ConeMosaicPuzzle Mosaic { get; private set; }
        public WaterBalancePuzzle Balance { get; private set; }
        public SequencePuzzle Sequence { get; private set; }
        public FishingPuzzle Fishing { get; private set; }

        private InteractableTarget target;
        private LevelSession session;
        private PlayerController player;
        private ThirdPersonCameraController cameraController;
        private GameObject canvasRoot;
        private IMinigameBoard board;
        private float solvedAt = -1f;
        private int openedFrame;
        private bool scriptedBefore;
        /// <summary>The player asked for it in dialogue. Only meaningful with <see cref="opensOnChoice"/>.</summary>
        private bool asked;

        /// <summary>True when solving now would reach the node: its requirements are met and it is not reached yet.</summary>
        public bool Available
        {
            get
            {
                var node = session?.Definition != null ? session.Definition.FindNode(solvesNode) : null;
                return node != null && session.State.CanReach(node);
            }
        }

        private void Awake() => TryGetComponent(out target);

        private void OnEnable()
        {
            if (target == null) return;
            target.ConversationEnded += OnConversationEnded;
            target.ChoiceMade += OnChoiceMade;
        }

        private void OnDisable()
        {
            if (target != null)
            {
                target.ConversationEnded -= OnConversationEnded;
                target.ChoiceMade -= OnChoiceMade;
            }
            Close();
        }

        private void Start()
        {
            session = LevelSession.Current;
            if (session == null) return;
            session.State.NodeReached += OnNodeReached;
            RefreshTarget();
        }

        private void OnDestroy()
        {
            if (session?.State != null) session.State.NodeReached -= OnNodeReached;
        }

        private void OnNodeReached(string _) => RefreshTarget();

        private void RefreshTarget()
        {
            // Numa pessoa isto calaria o NPC: o Escriba precisa continuar conversável depois de o
            // recibo estar feito, e antes de a linha começar.
            if (ownsTarget && target != null) target.enabled = Available;
        }

        /// <summary>
        /// The player asking for it, when the station lives on a person. Reported BEFORE the
        /// conversation ends (PlayerDialogueInteractor.Choose), so it only sets the flag; opening
        /// here would draw the panel over a live dialogue and the freeze would be stomped.
        /// </summary>
        private void OnChoiceMade(DialogueChoice choice)
        {
            if (string.IsNullOrEmpty(opensOnChoice)) return;
            if (choice != null && choice.opensPuzzle == opensOnChoice) asked = true;
        }

        private void OnConversationEnded()
        {
            // Com opensOnChoice, só abre se o jogador pediu: senão qualquer "até logo" com o
            // Escriba abriria a tábua na cara dele.
            bool wanted = string.IsNullOrEmpty(opensOnChoice) || asked;
            asked = false;
            if (wanted && Available && isActiveAndEnabled) StartCoroutine(OpenNextFrame());
        }

        // The interactor finishes closing the dialogue (player, camera) after ConversationEnded; open after it.
        private IEnumerator OpenNextFrame()
        {
            yield return null;
            Open();
        }

        public void Open()
        {
            if (IsOpen || !Available) return;
            switch (kind)
            {
                case MinigameKind.Receipt:
                    if (Receipt == null)
                    {
                        if (lineCounts == null || lineCounts.Length == 0)
                        {
                            Debug.LogWarning($"[Minigame] '{name}' has no receipt lines.", this);
                            return;
                        }
                        Receipt = new ReceiptPuzzle(lineCounts);
                    }
                    board = new ReceiptBoard(Receipt, lineLabels, holoColor);
                    break;
                case MinigameKind.Balance:
                    // The seed is the object: two shadufs would lean the same way otherwise, and a
                    // reopened lift keeps the beam it had, because Balance survives Close().
                    if (Balance == null)
                        Balance = new WaterBalancePuzzle(balanceSeconds, balanceTolerance, balanceDrift,
                            balanceSpill, name.GetHashCode());
                    board = new BalanceBoard(Balance, holoColor, balanceTitle, balanceHint, balanceReadouts);
                    break;
                case MinigameKind.Sequence:
                    if (Sequence == null)
                    {
                        if (sequenceSteps == null || sequenceSteps.Length < 2)
                        {
                            Debug.LogWarning($"[Minigame] '{name}' needs at least two sequence steps.", this);
                            return;
                        }
                        Sequence = new SequencePuzzle(sequenceSteps, name.GetHashCode());
                    }
                    board = new SequenceBoard(Sequence, holoColor, sequenceTitle, sequenceHint);
                    break;
                case MinigameKind.Fishing:
                    // Same reasoning as the shaduf: the seed is the object, so two fishing spots do not run the
                    // same fish, and a reopened attempt keeps the catch it had, because Fishing survives Close().
                    if (Fishing == null)
                        Fishing = new FishingPuzzle(fishingSeconds, fishingBarFraction, fishingFishSpeed,
                            fishingDrain, name.GetHashCode());
                    board = new FishingBoard(Fishing, holoColor, fishingTitle, fishingHint, fishingReadouts);
                    break;
                default:
                    if (Mosaic == null)
                        Mosaic = new ConeMosaicPuzzle(mosaicSize.x, mosaicSize.y,
                            ConeMosaicPuzzle.DefaultGaps(mosaicSize.x, mosaicSize.y));
                    board = new MosaicBoard(Mosaic, holoColor);
                    break;
            }

            IsOpen = true;
            solvedAt = -1f;
            openedFrame = Time.frameCount;
            MinigameStatus.Set(true);
            Freeze(true);
            BuildCanvas();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (canvasRoot != null) Destroy(canvasRoot);
            canvasRoot = null;
            board = null; // the puzzle stays: reopening continues it
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            Freeze(false);
            MinigameStatus.Set(false);
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (solvedAt >= 0f)
            {
                if (Time.unscaledTime - solvedAt < solvedHoldSeconds) return;
                Close();
                Receipt = null;
                Mosaic = null;
                Balance = null;
                Sequence = null;
                Fishing = null;
                session?.ReachNode(solvesNode);
                return;
            }

            bool back = Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                        Gamepad.current?.buttonEast.wasPressedThisFrame == true;
            if (back && Time.frameCount != openedFrame)
            {
                Close();
                return;
            }

            board.Tick();
            if (board.IsSolved) solvedAt = Time.unscaledTime;
        }

        // ScriptedControl stops the player and also keeps the dialogue interactor from starting a talk;
        // the camera's dialogue mode holds the shot and frees the cursor for the mouse.
        private void Freeze(bool on)
        {
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            if (cameraController == null) cameraController = FindFirstObjectByType<ThirdPersonCameraController>();
            if (player != null)
            {
                player.SetDialogueActive(on);
                // Restore, not clear: a minigame opened under another scripted state must not free the player.
                if (on) scriptedBefore = player.ScriptedControl;
                player.ScriptedControl = on || scriptedBefore;
            }
            if (cameraController != null) cameraController.SetDialogueActive(on);
        }

        private void BuildCanvas()
        {
            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            canvasRoot = new GameObject("Minigame", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            var canvas = canvasRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // above dialogue (50), below pause (100)
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var holder = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(canvasRoot.transform, false);
            holder.anchorMin = holder.anchorMax = holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(820f, 470f);
            var frame = HoloStyle.Panel(holder, holoColor, 1.5f, out var scanlines);
            scanlines.uvRect = new Rect(0f, 0f, 1f, holder.sizeDelta.y / 4f); // one lit line every 4 px

            HoloStyle.Label(frame, $"<color={HoloStyle.DimHex}>Esc / B: sair</color>", 13f,
                TMPro.TextAlignmentOptions.BottomRight, new Vector2(16f, 10f), new Vector2(-16f, -10f));
            var first = board.Build(frame);
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }

    /// <summary>The inside of a minigame panel: draws itself into the frame and reads its own shortcuts.</summary>
    internal interface IMinigameBoard
    {
        /// <summary>Builds the board; returns what the keyboard / gamepad selects first.</summary>
        Selectable Build(RectTransform frame);
        void Tick();
        bool IsSolved { get; }
    }
}
