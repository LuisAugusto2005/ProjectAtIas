using System.Collections.Generic;
using System.Text;
using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Line A's receipt: the lines to write on the left, the clay on the right, three stylus signs below.
    /// Keys 1 / 2 / 3 press a sign, Backspace smooths the last one away; buttons do the same for mouse and gamepad.
    /// </summary>
    internal sealed class ReceiptBoard : IMinigameBoard
    {
        private static readonly Color Clay = new Color(0.58f, 0.45f, 0.31f, 0.95f);
        private static readonly Color Impression = new Color(0.27f, 0.18f, 0.11f, 1f);
        private const int MaxDrawnSigns = 40;

        private readonly ReceiptPuzzle puzzle;
        private readonly string[] labels;
        private readonly Color accent;
        private TextMeshProUGUI linesText, totalText, feedback;
        private RectTransform signs;

        public ReceiptBoard(ReceiptPuzzle puzzle, string[] labels, Color accent)
        {
            this.puzzle = puzzle;
            this.labels = labels ?? new string[0];
            this.accent = accent;
        }

        public bool IsSolved => puzzle.IsSolved;

        public Selectable Build(RectTransform frame)
        {
            HoloStyle.Label(frame,
                $"<b>Recibo de rações</b>\n<size=15><color={HoloStyle.DimHex}>Pressione o estilete redondo na argila " +
                "até o número de cada linha bater. Entalhe pequeno vale 1, círculo vale 10, entalhe grande vale 60.</color></size>",
                22f, TextAlignmentOptions.TopLeft, new Vector2(20f, -96f), new Vector2(-20f, -16f));

            var left = HoloStyle.Box(frame, "Lines", Vector2.zero, new Vector2(0.38f, 1f),
                new Vector2(20f, 120f), new Vector2(-10f, -110f), Color.clear);
            linesText = HoloStyle.Label(left, string.Empty, 17f, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);

            var clay = HoloStyle.Box(frame, "Clay", new Vector2(0.38f, 0f), Vector2.one,
                new Vector2(10f, 150f), new Vector2(-20f, -110f), Clay);
            HoloStyle.Border(clay, 1f, HoloStyle.Tint(accent, 0.5f));
            signs = new GameObject("Signs", typeof(RectTransform)).GetComponent<RectTransform>();
            HoloStyle.Stretch(signs, clay, new Vector2(12f, 12f), new Vector2(-12f, -12f));

            var under = HoloStyle.Box(frame, "Total", new Vector2(0.38f, 0f), new Vector2(1f, 0f),
                new Vector2(10f, 118f), new Vector2(-20f, 146f), Color.clear);
            totalText = HoloStyle.Label(under, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);

            var fb = HoloStyle.Box(frame, "Feedback", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(20f, 82f), new Vector2(-20f, 112f), Color.clear);
            feedback = HoloStyle.Label(fb, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);

            // Five buttons across the bottom: three signs, erase, check.
            string[] names = { "Entalhe pequeno (1)", "Círculo (10)", "Entalhe grande (60)", "Apagar", "Conferir" };
            UnityEngine.Events.UnityAction[] actions =
            {
                () => Press(CountSign.SmallNotch), () => Press(CountSign.Circle), () => Press(CountSign.LargeNotch),
                Erase, Check
            };
            Selectable first = null;
            for (int i = 0; i < names.Length; i++)
            {
                float a = i / 5f, b = (i + 1) / 5f;
                var button = HoloStyle.Button(frame, names[i], 14f, new Vector2(a, 0f), new Vector2(b, 0f),
                    new Vector2(i == 0 ? 20f : 4f, 36f), new Vector2(i == 4 ? -20f : -4f, 74f), accent, actions[i]);
                if (first == null) first = button;
            }

            Redraw(null);
            return first;
        }

        public void Tick()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Press(CountSign.SmallNotch);
            if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Press(CountSign.Circle);
            if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Press(CountSign.LargeNotch);
            if (kb.backspaceKey.wasPressedThisFrame) Erase();
        }

        // Any new impression makes the last check's answer stale, so it is cleared.
        private void Press(CountSign sign)
        {
            puzzle.Press(sign);
            Redraw(string.Empty);
        }

        private void Erase()
        {
            puzzle.Erase();
            Redraw(string.Empty);
        }

        private void Check()
        {
            if (puzzle.IsSolved) return;
            int total = puzzle.Total, target = puzzle.Target;
            string answer;
            switch (puzzle.Check())
            {
                case ReceiptCheck.TooFew:
                    answer = $"Ainda falta: a argila diz {total}, a linha pede {target}.";
                    break;
                case ReceiptCheck.TooMany:
                    answer = $"Passou: a argila diz {total}, a linha pede {target}. Apague um sinal.";
                    break;
                default:
                    answer = puzzle.IsSolved
                        ? $"<color={HoloStyle.AccentHex}>Recibo completo.</color>"
                        : $"<color={HoloStyle.AccentHex}>Certo.</color> Argila nova para a próxima linha.";
                    break;
            }
            Redraw(answer);
        }

        private void Redraw(string answer)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < puzzle.LineCount; i++)
            {
                string label = i < labels.Length && !string.IsNullOrWhiteSpace(labels[i]) ? labels[i] : $"Linha {i + 1}";
                string count = i < puzzle.Line ? $"{label}  <color={HoloStyle.AccentHex}>feito</color>"
                    : i == puzzle.Line ? $"<b>► {label}</b>" : label;
                string color = i == puzzle.Line ? "#FFFFFF" : HoloStyle.DimHex;
                sb.Append($"<color={color}>{count}</color>\n");
            }
            linesText.text = sb.ToString();
            if (!puzzle.IsSolved)
                sb.Clear().Append($"Na argila: <b>{puzzle.Total}</b>   ·   Pede: <b>{puzzle.Target}</b>");
            else
                sb.Clear();
            totalText.text = sb.ToString();
            if (answer != null) feedback.text = answer;
            DrawSigns();
        }

        // Grouped largest first, the way a scribe would read them, in rows that wrap.
        private void DrawSigns()
        {
            for (int i = signs.childCount - 1; i >= 0; i--) Object.Destroy(signs.GetChild(i).gameObject);
            var pressed = new List<CountSign>(puzzle.Pressed);
            pressed.Sort((a, b) => ((int)b).CompareTo((int)a));

            float width = signs.rect.width > 1f ? signs.rect.width : 440f;
            float x = 0f, y = 0f, rowHeight = 0f;
            for (int i = 0; i < pressed.Count && i < MaxDrawnSigns; i++)
            {
                var sign = pressed[i];
                float size = sign == CountSign.LargeNotch ? 46f : sign == CountSign.Circle ? 32f : 20f;
                if (x + size > width) { x = 0f; y -= rowHeight + 8f; rowHeight = 0f; }
                var rt = HoloStyle.Box(signs, sign.ToString(), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(x, y - size), new Vector2(x + size, y), Impression);
                var image = rt.GetComponent<Image>();
                image.sprite = sign == CountSign.Circle ? HoloStyle.Ring() : HoloStyle.Disc();
                x += size + 8f;
                rowHeight = Mathf.Max(rowHeight, size);
            }
        }
    }

    /// <summary>
    /// The cone wall: the pattern is there, a few cones are missing. Pressing a gap (click, or select with arrows /
    /// d-pad and submit) cycles its cone; the wall is done when every gap follows the zigzag.
    /// </summary>
    internal sealed class MosaicBoard : IMinigameBoard
    {
        private static readonly Color[] ConeColors =
        {
            new Color(0.66f, 0.2f, 0.14f), // red
            new Color(0.1f, 0.09f, 0.08f), // black
            new Color(0.92f, 0.89f, 0.82f) // white
        };
        private static readonly Color Plaster = new Color(0.5f, 0.42f, 0.32f, 0.95f);
        private const float Cell = 34f;

        private readonly ConeMosaicPuzzle puzzle;
        private readonly Color accent;
        private readonly Dictionary<int, Image> cones = new Dictionary<int, Image>();
        private TextMeshProUGUI feedback;

        public MosaicBoard(ConeMosaicPuzzle puzzle, Color accent)
        {
            this.puzzle = puzzle;
            this.accent = accent;
        }

        public bool IsSolved => puzzle.IsSolved;

        public Selectable Build(RectTransform frame)
        {
            HoloStyle.Label(frame,
                $"<b>Mosaico de cones</b>\n<size=15><color={HoloStyle.DimHex}>Os cones de argila vermelhos, pretos e " +
                "brancos formam um padrão. Aperte cada vazio até a cor certa aparecer.</color></size>",
                22f, TextAlignmentOptions.TopLeft, new Vector2(20f, -96f), new Vector2(-20f, -16f));

            float w = puzzle.Width * Cell, h = puzzle.Height * Cell;
            var wall = HoloStyle.Box(frame, "Wall", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-w * 0.5f - 8f, -h * 0.5f - 22f), new Vector2(w * 0.5f + 8f, h * 0.5f - 6f), Plaster);
            HoloStyle.Border(wall, 1f, HoloStyle.Tint(accent, 0.5f));

            Selectable first = null;
            for (int i = 0; i < puzzle.CellCount; i++)
            {
                int x = i % puzzle.Width, y = i / puzzle.Width;
                // A frame behind each cone; on a gap it is the button's target, so the selection shows as a
                // bright frame whatever the cone's colour (a tint on the cone itself vanishes on black).
                var cell = HoloStyle.Box(wall, "Cell", new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(8f + x * Cell + 1f, -8f - (y + 1) * Cell + 1f),
                    new Vector2(8f + (x + 1) * Cell - 1f, -8f - y * Cell - 1f), Color.clear);
                var image = HoloStyle.Box(cell, "Cone", Vector2.zero, Vector2.one,
                    new Vector2(3f, 3f), new Vector2(-3f, -3f), Color.white).GetComponent<Image>();
                cones[i] = image;
                if (!puzzle.IsGap(i)) continue;

                int index = i;
                var back = cell.GetComponent<Image>();
                back.color = Color.white;
                back.raycastTarget = true;
                var button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = back;
                var colors = button.colors;
                colors.normalColor = HoloStyle.Tint(accent, 0.15f);
                colors.highlightedColor = HoloStyle.Tint(accent, 0.6f);
                colors.selectedColor = HoloStyle.Tint(accent, 1f);
                colors.pressedColor = HoloStyle.Tint(accent, 0.8f);
                colors.fadeDuration = 0.05f;
                button.colors = colors;
                button.onClick.AddListener(() => { puzzle.Cycle(index); Redraw(); });
                if (first == null) first = button;
            }

            var fb = HoloStyle.Box(frame, "Feedback", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(20f, 36f), new Vector2(-20f, 66f), Color.clear);
            feedback = HoloStyle.Label(fb, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);
            Redraw();
            return first;
        }

        public void Tick() { }

        private void Redraw()
        {
            foreach (var pair in cones)
            {
                var cone = puzzle.At(pair.Key);
                pair.Value.sprite = cone == null ? HoloStyle.Ring() : HoloStyle.Disc();
                pair.Value.color = cone == null ? HoloStyle.Tint(accent, 0.7f) : ConeColors[(int)cone.Value];
            }
            int left = puzzle.GapsLeft;
            feedback.text = left == 0
                ? $"<color={HoloStyle.AccentHex}>O mosaico está completo.</color>"
                : $"<color={HoloStyle.DimHex}>Faltam {left} cone{(left == 1 ? "" : "s")} no lugar certo.</color>";
        }
    }
    /// <summary>
    /// Line B's shaduf: a beam that keeps falling to one side, a narrow band in the middle where the
    /// bucket stays upright, and a bar that fills while it is there. Hold left / right (A / D, the
    /// stick, the d-pad) against the fall. Letting the beam out of the band spills the water and the
    /// bar starts over: the lift costs time, never the quest.
    /// <para>
    /// No buttons: a beam is held, not clicked, so there is nothing for the EventSystem to select and
    /// <see cref="Build"/> returns null. The whole interface is the track and the bar.
    /// </para>
    /// </summary>
    internal sealed class BalanceBoard : IMinigameBoard
    {
        private const float TrackWidth = 620f;
        private const float BeamHalf = 7f;

        private readonly WaterBalancePuzzle puzzle;
        private readonly Color accent;
        private RectTransform beam, fill;
        private TextMeshProUGUI readout;

        private readonly string title, hint;
        private readonly string[] readouts;

        /// <param name="title">Empty keeps the shaduf's title.</param>
        /// <param name="hint">Empty keeps the shaduf's instruction.</param>
        public BalanceBoard(WaterBalancePuzzle puzzle, Color accent, string title = null, string hint = null,
            string[] readouts = null)
        {
            this.puzzle = puzzle;
            this.accent = accent;
            this.title = string.IsNullOrWhiteSpace(title) ? "O shaduf" : title;
            this.hint = string.IsNullOrWhiteSpace(hint)
                ? "Segure ESQUERDA e DIREITA (A / D) para manter a viga no fio. Enquanto ela ficar na faixa, " +
                  "a água sobe do canal para o sulco; fora dela, o balde vai entornando — pegue a viga de volta " +
                  "antes de esvaziar."
                : hint;
            // Solved, level, falling ({0} = the side), and optionally spilling (what has been banked is
            // draining). Fewer than three keeps the shaduf's lines; a fourth is optional.
            this.readouts = readouts != null && readouts.Length >= 3 ? readouts : new[]
            {
                "O sulco encheu: a água corre para a cevada.",
                "No fio. A água está subindo.",
                "A viga está caindo para a {0}. Empurre para o outro lado.",
                "Entornando para a {0}. Empurre para o outro lado."
            };
        }

        public bool IsSolved => puzzle.IsSolved;

        public Selectable Build(RectTransform frame)
        {
            HoloStyle.Label(frame,
                $"<b>{title}</b>\n<size=15><color={HoloStyle.DimHex}>{hint}</color></size>",
                22f, TextAlignmentOptions.TopLeft, new Vector2(20f, -108f), new Vector2(-20f, -16f));

            // O trilho, e a faixa do fio sobre ele. Tilt vai de -1 a 1 ao longo de meio trilho, então
            // a tolerância vale meia largura — desenhá-la sobre a largura inteira pintava uma faixa do
            // dobro do tamanho da que conta, e a viga parecia no fio fora dela. O meio marcador entra
            // na conta para que o retângulo caiba exatamente na faixa quando o centro dele a toca.
            var track = HoloStyle.Box(frame, "Track", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-TrackWidth * 0.5f, -4f), new Vector2(TrackWidth * 0.5f, 4f),
                HoloStyle.Tint(accent, 0.18f));
            HoloStyle.Border(track, 1f, HoloStyle.Tint(accent, 0.45f));

            // Same scale as the beam (Tilt 1 = half the track). It used to be drawn at twice the real width, so a beam
            // the player saw inside the band could be outside it, and the bar did not fill. Half the beam is added so
            // the rectangle sits exactly inside the band when its centre touches the edge.
            float band = TrackWidth * 0.5f * puzzle.Tolerance + BeamHalf;
            var level = HoloStyle.Box(frame, "Level", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-band, -26f), new Vector2(band, 26f), HoloStyle.Tint(accent, 0.14f));
            HoloStyle.Border(level, 1f, HoloStyle.Tint(accent, 0.5f));

            beam = HoloStyle.Box(frame, "Beam", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-BeamHalf, -34f), new Vector2(BeamHalf, 34f), HoloStyle.Tint(accent, 0.95f));

            // A barra do que já subiu. É um tempo acabando, que informa: a única coisa que cresce aqui.
            var bar = HoloStyle.Box(frame, "Bar", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 48f), new Vector2(-20f, 70f), HoloStyle.Tint(accent, 0.12f));
            HoloStyle.Border(bar, 1f, HoloStyle.Tint(accent, 0.45f));
            fill = HoloStyle.Box(bar, "Fill", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero,
                HoloStyle.Tint(accent, 0.8f));

            var under = HoloStyle.Box(frame, "Readout", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(20f, 20f), new Vector2(-20f, 44f), Color.clear);
            readout = HoloStyle.Label(under, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);

            Redraw();
            return null;
        }

        public void Tick()
        {
            // O painel congela o jogo, então o relógio é o sem escala.
            puzzle.Tick(Time.unscaledDeltaTime, Push());
            Redraw();
        }

        private static int Push()
        {
            int push = 0;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) push--;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) push++;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                float x = pad.leftStick.x.ReadValue();
                if (pad.dpad.left.isPressed || x < -0.4f) push--;
                if (pad.dpad.right.isPressed || x > 0.4f) push++;
            }
            return push;
        }

        private void Redraw()
        {
            if (beam != null)
            {
                float x = puzzle.Tilt * TrackWidth * 0.5f;
                beam.anchoredPosition = new Vector2(x, 0f);
            }
            if (fill != null)
            {
                float done = Mathf.Clamp01(puzzle.Held / puzzle.Goal);
                fill.anchorMax = new Vector2(done, 1f);
                fill.offsetMax = Vector2.zero;
            }
            if (readout == null) return;
            if (puzzle.IsSolved)
                readout.text = $"<color={HoloStyle.AccentHex}>{readouts[0]}</color>";
            else if (puzzle.IsLevel)
                readout.text = $"<color={HoloStyle.AccentHex}>{readouts[1]}</color>";
            else if (puzzle.Held > 0f)
                // What was banked is draining away, which reads differently from never having started.
                readout.text = $"<color={HoloStyle.DimHex}>" +
                               string.Format(readouts.Length > 3 ? readouts[3] : readouts[2],
                                   puzzle.Tilt < 0f ? "esquerda" : "direita") + "</color>";
            else
                readout.text = $"<color={HoloStyle.DimHex}>" +
                               string.Format(readouts[2], puzzle.Tilt < 0f ? "esquerda" : "direita") + "</color>";
        }
    }

    /// <summary>
    /// The fishing line, upright: the fish wanders it, the player's bracket rises while the button is held and
    /// falls when it is let go, and the catch fills only while the bracket covers the fish.
    /// <para>
    /// No buttons, for the same reason as the shaduf: a line is held, not clicked, so <see cref="Build"/>
    /// returns null and the whole interface is the track, the bracket and the catch bar.
    /// </para>
    /// </summary>
    internal sealed class FishingBoard : IMinigameBoard
    {
        private const float TrackHeight = 300f;
        private const float TrackX = 248f;
        private const float FishHalf = 9f;

        private readonly FishingPuzzle puzzle;
        private readonly Color accent;
        private RectTransform bracket, fish, fill;
        private TextMeshProUGUI readout;

        private readonly string title, hint;
        private readonly string[] readouts;

        /// <param name="title">Empty keeps the backwater's title.</param>
        /// <param name="hint">Empty keeps the backwater's instruction.</param>
        public FishingBoard(FishingPuzzle puzzle, Color accent, string title = null, string hint = null,
            string[] readouts = null)
        {
            this.puzzle = puzzle;
            this.accent = accent;
            this.title = string.IsNullOrWhiteSpace(title) ? "O remanso" : title;
            this.hint = string.IsNullOrWhiteSpace(hint)
                ? "Segure ESPAÇO (ou CIMA / W) para subir o colchete; solte e ele desce. Enquanto ele estiver " +
                  "em cima do peixe, a fisgada enche; fora dele, o peixe vai escapando — volte para cima dele " +
                  "antes de perder o que já tinha."
                : hint;
            // Solved, on the fish, getting away ({0} = which way it went), and optionally slipping (what has
            // been banked is draining). Fewer than three keeps the backwater's lines; a fourth is optional.
            this.readouts = readouts != null && readouts.Length >= 3 ? readouts : new[]
            {
                "Fisgou. O peixe veio para a mão.",
                "Em cima dele. A fisgada está pegando.",
                "Ele foi {0}. Acompanhe.",
                "Escapando {0}. Acompanhe antes de perder a fisgada."
            };
        }

        public bool IsSolved => puzzle.IsSolved;

        public Selectable Build(RectTransform frame)
        {
            // The text stops short of the track's column on the right, instead of running under it.
            HoloStyle.Label(frame,
                $"<b>{title}</b>\n<size=15><color={HoloStyle.DimHex}>{hint}</color></size>",
                22f, TextAlignmentOptions.TopLeft, new Vector2(20f, -108f), new Vector2(-150f, -16f));

            var track = HoloStyle.Box(frame, "Track", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(TrackX - 5f, -TrackHeight * 0.5f), new Vector2(TrackX + 5f, TrackHeight * 0.5f),
                HoloStyle.Tint(accent, 0.18f));
            HoloStyle.Border(track, 1f, HoloStyle.Tint(accent, 0.45f));

            // Same scale as the rule: the bracket covers BarFraction of the line, and half the fish marker is
            // added so the rectangle holds the fish exactly when the rule says it does. This is the mistake the
            // shaduf's band made once — drawn at a width the rule did not use, so the player saw a hit and the
            // bar did not fill.
            float half = TrackHeight * puzzle.BarFraction * 0.5f + FishHalf;
            bracket = HoloStyle.Box(frame, "Bracket", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(TrackX - 26f, -half), new Vector2(TrackX + 26f, half), HoloStyle.Tint(accent, 0.14f));
            HoloStyle.Border(bracket, 1f, HoloStyle.Tint(accent, 0.6f));

            fish = HoloStyle.Box(frame, "Fish", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(TrackX - 16f, -FishHalf), new Vector2(TrackX + 16f, FishHalf),
                HoloStyle.Tint(accent, 0.95f));

            // A barra da fisgada, embaixo, como a do shaduf: a única coisa que cresce aqui.
            var bar = HoloStyle.Box(frame, "Bar", new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 48f), new Vector2(-20f, 70f), HoloStyle.Tint(accent, 0.12f));
            HoloStyle.Border(bar, 1f, HoloStyle.Tint(accent, 0.45f));
            fill = HoloStyle.Box(bar, "Fill", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, Vector2.zero,
                HoloStyle.Tint(accent, 0.8f));

            var under = HoloStyle.Box(frame, "Readout", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(20f, 20f), new Vector2(-20f, 44f), Color.clear);
            readout = HoloStyle.Label(under, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);

            Redraw();
            return null;
        }

        public void Tick()
        {
            // O painel congela o jogo, então o relógio é o sem escala.
            puzzle.Tick(Time.unscaledDeltaTime, Push());
            Redraw();
        }

        /// <summary>1 while the player is holding, 0 when they let go. There is nothing to push downwards.</summary>
        private static int Push()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.upArrowKey.isPressed || kb.wKey.isPressed)) return 1;
            var pad = Gamepad.current;
            if (pad != null && (pad.buttonSouth.isPressed || pad.dpad.up.isPressed ||
                                pad.leftStick.y.ReadValue() > 0.4f)) return 1;
            return 0;
        }

        private void Redraw()
        {
            if (bracket != null) bracket.anchoredPosition = new Vector2(0f, (puzzle.Bar - 0.5f) * TrackHeight);
            if (fish != null) fish.anchoredPosition = new Vector2(0f, (puzzle.Fish - 0.5f) * TrackHeight);
            if (fill != null)
            {
                fill.anchorMax = new Vector2(Mathf.Clamp01(puzzle.Caught), 1f);
                fill.offsetMax = Vector2.zero;
            }
            if (readout == null) return;
            string way = puzzle.Fish > puzzle.Bar ? "para cima" : "para baixo";
            if (puzzle.IsSolved)
                readout.text = $"<color={HoloStyle.AccentHex}>{readouts[0]}</color>";
            else if (puzzle.IsOnFish)
                readout.text = $"<color={HoloStyle.AccentHex}>{readouts[1]}</color>";
            else
                // What was banked is draining away, which reads differently from never having started.
                readout.text = $"<color={HoloStyle.DimHex}>" +
                               string.Format(puzzle.Caught > 0f && readouts.Length > 3 ? readouts[3] : readouts[2],
                                   way) + "</color>";
        }
    }

    /// <summary>
    /// Put the steps in order: the shuffled steps are buttons on the right, the ones already placed pile up
    /// numbered on the left. A wrong pick empties the left column. Up / down + submit (or the d-pad and A) come
    /// from the EventSystem's navigation, the mouse clicks; nothing here reads the keyboard.
    /// </summary>
    internal sealed class SequenceBoard : IMinigameBoard
    {
        private const string WrongHex = "#FF8A6B";

        private readonly SequencePuzzle puzzle;
        private readonly Color accent;
        private readonly string title, hint;
        private readonly List<Button> buttons = new List<Button>();
        private TextMeshProUGUI placed, feedback;

        public SequenceBoard(SequencePuzzle puzzle, Color accent, string title, string hint)
        {
            this.puzzle = puzzle;
            this.accent = accent;
            this.title = title;
            this.hint = hint;
        }

        public bool IsSolved => puzzle.Solved;

        public Selectable Build(RectTransform frame)
        {
            HoloStyle.Label(frame,
                $"<b>{title}</b>\n<size=15><color={HoloStyle.DimHex}>{hint}</color></size>",
                22f, TextAlignmentOptions.TopLeft, new Vector2(20f, -108f), new Vector2(-20f, -16f));

            var left = HoloStyle.Box(frame, "Placed", Vector2.zero, new Vector2(0.5f, 1f),
                new Vector2(20f, 60f), new Vector2(-10f, -120f), Color.clear);
            placed = HoloStyle.Label(left, string.Empty, 17f, TextAlignmentOptions.TopLeft, Vector2.zero, Vector2.zero);

            int count = puzzle.DisplayOrder.Length;
            float height = Mathf.Min(40f, 280f / count - 6f);
            var steps = puzzle.Steps;
            var order = puzzle.DisplayOrder;
            for (int d = 0; d < count; d++)
            {
                int display = d;
                float top = 120f + d * (height + 6f);
                buttons.Add(HoloStyle.Button(frame, steps[order[d]], 15f, new Vector2(0.5f, 1f), Vector2.one,
                    new Vector2(10f, -top - height), new Vector2(-20f, -top), accent, () => Pick(display)));
            }

            var fb = HoloStyle.Box(frame, "Feedback", Vector2.zero, new Vector2(1f, 0f),
                new Vector2(20f, 30f), new Vector2(-20f, 58f), Color.clear);
            feedback = HoloStyle.Label(fb, string.Empty, 16f, TextAlignmentOptions.Left, Vector2.zero, Vector2.zero);

            Redraw(null);
            return FirstOpen();
        }

        public void Tick() { }

        private void Pick(int display)
        {
            var result = puzzle.Choose(display);
            if (result == SequenceResult.Ignored) return;
            string answer = result == SequenceResult.Wrong
                ? $"<color={WrongHex}>Essa não vem agora. Recomece do primeiro passo.</color>"
                : result == SequenceResult.Solved
                    ? $"<color={HoloStyle.AccentHex}>Na ordem certa.</color>"
                    : string.Empty;
            Redraw(answer);
            // A disabled button drops the selection; hand it to the next open one so the keys keep working.
            var next = FirstOpen();
            if (next != null && UnityEngine.EventSystems.EventSystem.current != null)
                UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(next.gameObject);
        }

        private Selectable FirstOpen()
        {
            foreach (var button in buttons)
                if (button.interactable) return button;
            return null;
        }

        private void Redraw(string answer)
        {
            var steps = puzzle.Steps;
            var sb = new StringBuilder();
            for (int i = 0; i < puzzle.Progress; i++) sb.Append($"<b>{i + 1}.</b> {steps[i]}\n");
            placed.text = sb.ToString();

            for (int d = 0; d < buttons.Count; d++)
                buttons[d].interactable = !puzzle.IsPlaced(d);

            if (answer != null) feedback.text = answer;
            else feedback.text = $"<color={HoloStyle.DimHex}>Passo {Mathf.Min(puzzle.Progress + 1, steps.Length)} de {steps.Length}.</color>";
        }
    }
}
