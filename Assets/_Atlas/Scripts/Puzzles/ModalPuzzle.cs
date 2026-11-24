using Atlas.Core.Puzzles;
using Atlas.Dialogue;
using Atlas.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Atlas.Puzzles
{
    /// <summary>
    /// A puzzle that takes the screen and the input while it is open: it freezes the player, draws
    /// a <see cref="PuzzleSurface"/> and owns Esc.
    /// <para>
    /// Freezing goes through <c>PlayerController.ScriptedControl</c>, saving and restoring the
    /// PREVIOUS value — the intro's <c>EndIntro</c> and the pause menu also write that flag, and
    /// forcing it false on close would hand control back to someone who had taken it away.
    /// <c>SetDialogueActive</c> is not an option: <c>EndDialogue</c> clears it a frame later.
    /// Time is never scaled here; that belongs to the pause menu alone.
    /// </para>
    /// </summary>
    public abstract class ModalPuzzle : PuzzleBase
    {
        [Header("Superfície")]
        public Color holoColor = HoloStyle.Accent;
        [Tooltip("Quanto tempo a superfície leva para aparecer.")]
        [Min(0.01f)] public float fadeSeconds = 0.2f;
        [Tooltip("Velocidade das scanlines, em texturas por segundo.")]
        public float scanlineSpeed = 0.04f;
        [Tooltip("Quanto tempo a fala de acerto fica na tela antes de fechar.")]
        [Min(0f)] public float solvedSeconds = 2.2f;
        public Vector2 surfaceSize = new Vector2(820f, 440f);

        [Header("Eventos")]
        public UnityEngine.Events.UnityEvent onOpened;
        public UnityEngine.Events.UnityEvent onClosed;

        public bool IsOpen { get; private set; }

        protected PuzzleSurface Surface { get; private set; }

        private PlayerController player;
        private HoloGlitch glitch;
        private float shownAt = -1f;
        private float closeAt = -1f;
        private bool previousScriptedControl;
        private bool propWasEnabled;
        private bool pendingOpen;

        protected override void Start()
        {
            // Campo novo num componente já gravado na cena carrega 0, não o inicializador de C#;
            // com fadeSeconds = 0 o fade dividiria por zero e a superfície nunca apareceria.
            if (fadeSeconds <= 0f) fadeSeconds = 0.2f;
            if (scanlineSpeed <= 0f) scanlineSpeed = 0.04f;
            if (surfaceSize.x <= 1f || surfaceSize.y <= 1f) surfaceSize = new Vector2(820f, 440f);

            base.Start();
            if (!enabled) return;
            player = FindFirstObjectByType<PlayerController>();
            if (Prop != null) Prop.ConversationEnded += OnConversationEnded;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Prop != null) Prop.ConversationEnded -= OnConversationEnded;
        }

        /// <summary>
        /// The choice only ARMS the opening. <c>PlayerDialogueInteractor.Choose</c> reports the
        /// choice before it ends the dialogue, and ending it calls
        /// <c>PlayerController.SetDialogueActive(false)</c> — so opening here would flash the
        /// surface over a live dialogue and have its freeze undone a line later.
        /// </summary>
        protected override void OnChoiceMade(DialogueChoice choice)
        {
            if (IsForThisPuzzle(choice)) pendingOpen = true;
        }

        private void OnConversationEnded()
        {
            if (!pendingOpen) return;
            pendingOpen = false;
            Open();
        }

        public void Open()
        {
            if (IsOpen || IsSolved || !NodeReady) return;
            if (!HasTool)
            {
                // Sem ferramenta não abre, e quem fala é o objeto, em ficção.
                onFailed?.Invoke();
                return;
            }

            IsOpen = true;
            closeAt = -1f;
            // O prop sai do ar enquanto o puzzle está aberto, ou o E reabre o diálogo por cima.
            // Funciona porque InteractableTarget.CanTalk checa isActiveAndEnabled, e
            // PropInteractable é sealed: não há CanTalk para sobrescrever.
            if (Prop != null)
            {
                propWasEnabled = Prop.enabled;
                Prop.enabled = false;
            }
            if (player != null)
            {
                previousScriptedControl = player.ScriptedControl;
                player.ScriptedControl = true;
            }
            PuzzleStatus.Set(true);

            Surface = new PuzzleSurface(transform, holoColor, $"{name} Puzzle", surfaceSize);
            Surface.SetKeys(KeysLegend);
            shownAt = Time.unscaledTime;
            glitch.Fire();
            OnSurfaceOpened();
            Redraw();
            onOpened?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closeAt = -1f;
            OnSurfaceClosed();
            Surface?.Destroy();
            Surface = null;
            PuzzleStatus.Set(false);
            if (player != null) player.ScriptedControl = previousScriptedControl;
            // Resolvido não se reabre; errado volta a ser interagível.
            if (Prop != null) Prop.enabled = !IsSolved && propWasEnabled;
            onClosed?.Invoke();
        }

        /// <summary>Solve, let the player read the line, then close on its own.</summary>
        protected void SolveAndHold()
        {
            Submit(true);
            if (!IsSolved) return;
            if (!string.IsNullOrEmpty(definition.solvedLine)) Surface?.SetFooter(definition.solvedLine);
            Announce();
            closeAt = Time.unscaledTime + Mathf.Max(0f, solvedSeconds);
        }

        private void Update()
        {
            if (!IsOpen || Surface == null) return;

            float t = fadeSeconds <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - shownAt) / fadeSeconds);
            Surface.Tick(t, scanlineSpeed, ref glitch, holoColor);

            if (closeAt > 0f)
            {
                if (Time.unscaledTime >= closeAt) Close();
                return; // resolvido: o painel só espera ser lido
            }

            if (ClosePressed())
            {
                Close();
                return;
            }
            ReadInput();
        }

        /// <summary>Esc or the gamepad's East button. Leaving never counts as an attempt.</summary>
        private static bool ClosePressed() =>
            Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
            Gamepad.current?.buttonEast.wasPressedThisFrame == true;

        /// <summary>Announce a change the way the project's HUDs do: a glitch, never a pulse.</summary>
        protected void Announce() => glitch.Fire();

        /// <summary>The key legend along the bottom (PT-BR).</summary>
        protected abstract string KeysLegend { get; }

        /// <summary>Read the puzzle's own keys. Esc is already handled.</summary>
        protected abstract void ReadInput();

        /// <summary>Repaint the board and the footer from the current entry state.</summary>
        protected abstract void Redraw();

        /// <summary>The surface exists; set up whatever entry state this opening needs.</summary>
        protected virtual void OnSurfaceOpened() { }

        /// <summary>The surface is about to go. Entry state stays on the component.</summary>
        protected virtual void OnSurfaceClosed() { }
    }
}
