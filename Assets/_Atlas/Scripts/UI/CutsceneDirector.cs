using System;
using System.Collections;
using System.Collections.Generic;
using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// The two cutscenes that frame the game: a few cards typed on black, then a camera tour with lines said over each
    /// shot in the caption box.
    /// <para>
    /// <see cref="Role.Intro"/> (the Núcleo, <c>AtlasIntro</c>): the coordinator appears, Navin comes online, the globe
    /// opens and the camera dives into it; a white flash, the intro is recorded as done and the globe opens on the regions.
    /// <see cref="Role.Ending"/> (the museum, <c>AtlasEnding</c>): the tour, the title and the credits
    /// (<see cref="AtlasCredits"/>); the ending is recorded as seen and the game goes back to the title screen.
    /// </para>
    /// <para>
    /// No player control. Holding Esc / Start / B skips one stage (cards, tour, credits). Shots are two poses each
    /// (<see cref="Shot.from"/>, <see cref="Shot.to"/>), placed by <c>Atlas &gt; Story &gt; Build Intro Scene / Build
    /// Ending Scene</c>; moving those transforms in the scene re-frames a shot.
    /// </para>
    /// </summary>
    public sealed class CutsceneDirector : MonoBehaviour
    {
        public enum Role { Ending, Intro }
        [Serializable]
        public sealed class Line
        {
            public string speaker;
            [TextArea(2, 4)] public string text;
        }

        [Serializable]
        public sealed class Shot
        {
            public Transform from, to;
            [Min(1f)] public float seconds = 8f;
            public Line[] lines = Array.Empty<Line>();
            [Tooltip("Ligados quando o plano começa (o holograma da coordenadora, o Navin, o feixe). Um Materialize neles toca o efeito de surgir.")]
            public GameObject[] cues = Array.Empty<GameObject>();
            [Tooltip("Segundos depois do começo do plano em que os cues ligam.")]
            [Min(0f)] public float cueDelay;
            [Tooltip("Continua do plano anterior sem passar pelo preto: a câmera sai de onde o anterior parou.")]
            public bool continuous;
        }

        public Role role = Role.Ending;
        public Camera cam;
        [TextArea(1, 2)] public string[] openingCards = Array.Empty<string>();
        public Shot[] shots = Array.Empty<Shot>();
        public string finalTitle = "PROJECT ATLAS";
        public string finalSubtitle = "Fim";
        public TMP_FontAsset titleFont;
        [Tooltip("Quem fala com a cor do Navin; os outros falam com a cor da coordenação.")]
        public string navinName = "Navin";
        [Min(10f)] public float creditsSpeed = 60f;
        public string nextScene = AtlasProgress.GlobeScene;

        private const float HoldToSkip = 1.1f;
        private const float TypeRate = 40f; // characters per second

        private Image black, flash;
        private TextMeshProUGUI card, subtitle, speaker, title, titleSub, skipLabel, credits;
        private CanvasGroup subtitleGroup, titleGroup, creditsGroup;
        private Image speakerBar, speakerTag;
        private readonly List<Image> bandRim = new List<Image>();

        // The museum is cream and white: a caption over it needs a box nearly as dark as the night, not a tint.
        private static readonly Color CaptionGlass = new Color(0.015f, 0.04f, 0.06f, 0.93f);
        private static readonly Color NavinTone = new Color(0.45f, 0.92f, 1f);
        private static readonly Color PersonTone = new Color(1f, 0.78f, 0.42f);
        private RectTransform creditsRoll;
        private Image skipBar;
        private float held;
        private bool skipRequested;

        private IEnumerator Start()
        {
            if (cam == null) cam = Camera.main;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
            Build();
            black.color = Color.black;

            yield return Skippable(Opening());
            skipRequested = false;
            yield return Skippable(Tour());
            skipRequested = false;
            if (role == Role.Ending) yield return Skippable(Credits());
            yield return Finish();
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            bool holding = keyboard != null && keyboard.escapeKey.isPressed ||
                           pad != null && (pad.startButton.isPressed || pad.buttonEast.isPressed);
            held = holding ? held + Time.unscaledDeltaTime : Mathf.Max(0f, held - Time.unscaledDeltaTime * 3f);
            if (held >= HoldToSkip)
            {
                skipRequested = true;
                held = 0f;
            }
            if (skipLabel != null)
            {
                skipLabel.alpha = Mathf.MoveTowards(skipLabel.alpha, holding || held > 0f ? 1f : 0.35f, Time.unscaledDeltaTime * 3f);
                skipBar.fillAmount = held / HoldToSkip;
            }
        }

        /// <summary>Runs <paramref name="routine"/> until it ends or the player holds skip, nested waits included.</summary>
        private IEnumerator Skippable(IEnumerator routine)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(routine);
            while (!skipRequested && Step(stack)) yield return null;
        }

        /// <summary>
        /// Advances a routine by one frame the way Unity would, entering any routine it yields. Two of these run side
        /// by side in a shot (the camera and the lines), which a plain coroutine cannot do.
        /// </summary>
        private static bool Step(Stack<IEnumerator> stack)
        {
            while (stack.Count > 0)
            {
                var top = stack.Peek();
                if (!top.MoveNext())
                {
                    stack.Pop();
                    continue;
                }
                if (top.Current is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }
                return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- parts

        private IEnumerator Opening()
        {
            foreach (var text in openingCards)
            {
                card.text = text;
                card.maxVisibleCharacters = 0;
                card.alpha = 1f;
                for (float shown = 0f; shown < text.Length; shown += Time.unscaledDeltaTime * TypeRate)
                {
                    card.maxVisibleCharacters = Mathf.FloorToInt(shown);
                    yield return null;
                }
                card.maxVisibleCharacters = text.Length;
                yield return Wait(1.6f);
                yield return FadeText(card, 1f, 0f, 0.5f);
            }
            card.text = "";
        }

        private IEnumerator Tour()
        {
            for (int i = 0; i < shots.Length; i++)
            {
                var shot = shots[i];
                if (shot.from == null || shot.to == null) continue;
                if (shot.cues != null && shot.cues.Length > 0) StartCoroutine(Cue(shot));
                if (!shot.continuous || i == 0)
                {
                    Place(shot.from);
                    yield return Fade(black.color.a, 0f, i == 0 ? 1.4f : 0.6f);
                }

                var move = new Stack<IEnumerator>();
                move.Push(Move(shot));
                var talk = new Stack<IEnumerator>();
                talk.Push(Talk(shot));
                bool moving = true, talking = true;
                while (moving || talking)
                {
                    if (moving) moving = Step(move);
                    if (talking) talking = Step(talk);
                    if (moving || talking) yield return null;
                }
                if (i < shots.Length - 1 && !shots[i + 1].continuous) yield return Fade(0f, 1f, 0.5f);
            }
        }

        private static IEnumerator Cue(Shot shot)
        {
            yield return Wait(shot.cueDelay);
            foreach (var cue in shot.cues)
                if (cue != null) cue.SetActive(true);
        }

        private IEnumerator Move(Shot shot)
        {
            for (float t = 0f; t < shot.seconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / shot.seconds);
                cam.transform.SetPositionAndRotation(Vector3.Lerp(shot.from.position, shot.to.position, k),
                    Quaternion.Slerp(shot.from.rotation, shot.to.rotation, k));
                yield return null;
            }
            Place(shot.to);
        }

        /// <summary>
        /// The lines share the shot by length (a short line is not held as long as a long one); each is typed, held,
        /// and faded before the next.
        /// </summary>
        private IEnumerator Talk(Shot shot)
        {
            int count = shot.lines?.Length ?? 0;
            if (count == 0) yield break;
            float weights = 0f;
            foreach (var line in shot.lines) weights += Weight(line);
            yield return Wait(0.4f);
            foreach (var line in shot.lines)
            {
                float slot = Mathf.Max(2f, (shot.seconds - 0.6f) * Weight(line) / weights);
                bool navin = line.speaker == navinName;
                var tone = navin ? NavinTone : PersonTone;
                speaker.text = line.speaker.ToUpperInvariant();
                speaker.color = tone;
                speakerBar.color = tone;
                speakerTag.color = HoloStyle.Tint(tone, 0.16f);
                foreach (var rim in bandRim) rim.color = HoloStyle.Tint(tone, 0.45f);
                subtitle.text = line.text;
                subtitle.maxVisibleCharacters = 0;
                yield return FadeGroup(subtitleGroup, 0f, 1f, 0.25f);
                float elapsed = 0.25f;
                for (float shown = 0f; shown < line.text.Length; shown += Time.unscaledDeltaTime * TypeRate)
                {
                    subtitle.maxVisibleCharacters = Mathf.FloorToInt(shown);
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                subtitle.maxVisibleCharacters = line.text.Length;
                while (elapsed < slot - 0.35f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                yield return FadeGroup(subtitleGroup, 1f, 0f, 0.35f);
            }
        }

        private static float Weight(Line line) => 2.2f + (line.text?.Length ?? 0) / 15f;

        private IEnumerator Credits()
        {
            subtitleGroup.alpha = 0f;
            title.text = finalTitle;
            titleSub.text = finalSubtitle;
            yield return Fade(black.color.a, 0.7f, 0.8f);
            yield return FadeGroup(titleGroup, 0f, 1f, 1.2f);
            yield return Wait(3f);
            yield return FadeGroup(titleGroup, 1f, 0f, 1f);

            yield return Fade(black.color.a, 0.8f, 1f);
            creditsGroup.alpha = 1f;
            float viewport = ((RectTransform)creditsRoll.parent).rect.height;
            float height = creditsRoll.rect.height;
            var p = new Vector2(0f, -viewport);
            creditsRoll.anchoredPosition = p;
            while (p.y < height)
            {
                var keyboard = Keyboard.current;
                bool fast = keyboard != null && (keyboard.enterKey.isPressed || keyboard.spaceKey.isPressed) ||
                            Gamepad.current != null && Gamepad.current.buttonSouth.isPressed;
                p.y += creditsSpeed * (fast ? 5f : 1f) * Time.unscaledDeltaTime;
                creditsRoll.anchoredPosition = p;
                yield return null;
            }
            yield return Wait(0.8f);
        }

        private IEnumerator Finish()
        {
            // Whatever was skipped, the cues are the world's state from here on: the globe stays open behind the flash.
            foreach (var shot in shots)
                if (shot.cues != null)
                    foreach (var cue in shot.cues)
                        if (cue != null) cue.SetActive(true);
            if (role == Role.Intro)
            {
                AtlasProgress.MarkCompleted(AtlasProgress.IntroScene);
                AtlasProgress.TitleRequested = false;
                AtlasProgress.RegionsRequested = true;
                subtitleGroup.alpha = 0f;
                // The transfer: the light of the beam fills the screen, then the planet.
                for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
                {
                    flash.color = new Color(1f, 1f, 1f, t / 0.9f);
                    yield return null;
                }
                flash.color = Color.white;
                black.color = Color.black;
                yield return Wait(0.3f);
                for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime)
                {
                    flash.color = new Color(1f, 1f, 1f, 1f - t / 0.6f);
                    yield return null;
                }
                flash.color = Color.clear;
            }
            else
            {
                AtlasProgress.EndingSeen = true;
                AtlasProgress.TitleRequested = true;
            }
            yield return Fade(black.color.a, 1f, 1f);
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            SceneManager.LoadScene(nextScene);
        }

        // ---------------------------------------------------------------- helpers

        private void Place(Transform pose) => cam.transform.SetPositionAndRotation(pose.position, pose.rotation);

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                black.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            black.color = new Color(0f, 0f, 0f, to);
        }

        private static IEnumerator FadeText(TMP_Text text, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                text.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            text.alpha = to;
        }

        private static IEnumerator FadeGroup(CanvasGroup group, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / seconds);
                yield return null;
            }
            group.alpha = to;
        }

        /// <summary>A thin dark outline: the letters keep their edge whatever the picture behind the box does.</summary>
        private static void Outline(TMP_Text text, float width)
        {
            text.outlineWidth = width;
            text.outlineColor = new Color32(0, 0, 0, 200);
        }

        private void Build()
        {
            var go = new GameObject("Ending UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var root = go.transform;

            // The fade is the first child: every text draws over it, so a line can finish while the picture dips to black.
            black = HoloStyle.Box(root, "Black", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.black).GetComponent<Image>();

            card = HoloStyle.Label(root, "", 34, TextAlignmentOptions.Center, new Vector2(200f, 0f), new Vector2(-200f, 0f));
            card.characterSpacing = 6f;
            card.color = new Color(0.86f, 0.96f, 1f);

            // The caption: a dark box low on the screen, its edge and name in the speaker's colour, white text with an
            // outline. Each line names who says it, so the two voices never need telling apart by the text's colour.
            var band = HoloStyle.Box(root, "Subtitle", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-700f, 56f), new Vector2(700f, 236f), CaptionGlass);
            subtitleGroup = band.gameObject.AddComponent<CanvasGroup>();
            subtitleGroup.alpha = 0f;
            bandRim.Clear();
            int before = band.childCount;
            HoloStyle.Border(band, 1f, Color.white);
            for (int i = before; i < band.childCount; i++)
                if (band.GetChild(i).TryGetComponent(out Image rim)) bandRim.Add(rim);
            speakerBar = HoloStyle.Box(band, "Speaker Bar", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(6f, 0f), PersonTone).GetComponent<Image>();
            var tag = HoloStyle.Box(band, "Speaker Tag", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -52f), new Vector2(420f, -18f), Color.clear);
            speakerTag = tag.GetComponent<Image>();
            speaker = HoloStyle.Label(tag, "", 21, TextAlignmentOptions.MidlineLeft, new Vector2(12f, 0f), new Vector2(-8f, 0f));
            speaker.fontStyle = FontStyles.Bold;
            speaker.characterSpacing = 5f;
            speaker.textWrappingMode = TextWrappingModes.NoWrap;
            subtitle = HoloStyle.Label(band, "", 32, TextAlignmentOptions.TopLeft, new Vector2(46f, 18f), new Vector2(-46f, -64f));
            subtitle.color = new Color(0.97f, 0.98f, 1f);
            subtitle.lineSpacing = 6f;
            Outline(subtitle, 0.14f);
            Outline(speaker, 0.1f);

            var titleBox = HoloStyle.Box(root, "Title", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -140f), new Vector2(0f, 160f), Color.clear);
            titleGroup = titleBox.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0f;
            title = HoloStyle.Label(titleBox, "", 120, TextAlignmentOptions.Top, Vector2.zero, Vector2.zero);
            title.characterSpacing = 24f;
            if (titleFont != null) title.font = titleFont;
            Outline(title, 0.08f);
            titleSub = HoloStyle.Label(titleBox, "", 30, TextAlignmentOptions.Bottom, Vector2.zero, Vector2.zero);
            titleSub.characterSpacing = 18f;
            titleSub.color = NavinTone;
            Outline(titleSub, 0.12f);

            var viewport = HoloStyle.Box(root, "Credits", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(-520f, 60f), new Vector2(520f, -60f), Color.clear);
            viewport.gameObject.AddComponent<RectMask2D>();
            creditsGroup = viewport.gameObject.AddComponent<CanvasGroup>();
            creditsGroup.alpha = 0f;
            creditsRoll = new GameObject("Roll", typeof(RectTransform)).GetComponent<RectTransform>();
            creditsRoll.SetParent(viewport, false);
            creditsRoll.anchorMin = new Vector2(0f, 1f);
            creditsRoll.anchorMax = new Vector2(1f, 1f);
            creditsRoll.pivot = new Vector2(0.5f, 1f);
            credits = HoloStyle.Label(creditsRoll, AtlasCredits.RichText(HoloStyle.AccentHex, HoloStyle.DimHex), 30, TextAlignmentOptions.Top, Vector2.zero, Vector2.zero);
            credits.rectTransform.anchorMin = new Vector2(0f, 1f);
            credits.rectTransform.anchorMax = new Vector2(1f, 1f);
            credits.rectTransform.pivot = new Vector2(0.5f, 1f);
            credits.lineSpacing = 10f;
            credits.ForceMeshUpdate();
            float height = credits.preferredHeight + 40f;
            credits.rectTransform.sizeDelta = new Vector2(0f, height);
            creditsRoll.sizeDelta = new Vector2(0f, height);

            var skip = HoloStyle.Box(root, "Skip", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-300f, 18f), new Vector2(-40f, 50f), new Color(0.015f, 0.04f, 0.06f, 0.7f));
            skipLabel = HoloStyle.Label(skip, "Segure Esc para pular", 16, TextAlignmentOptions.Center, Vector2.zero, Vector2.zero);
            skipLabel.color = new Color(0.82f, 0.9f, 0.94f);
            skipLabel.alpha = 0.75f;
            skipBar = HoloStyle.Box(skip, "Bar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(120f, -4f), new Vector2(0f, -2f), HoloStyle.Accent).GetComponent<Image>();
            skipBar.type = Image.Type.Filled;
            skipBar.fillMethod = Image.FillMethod.Horizontal;
            skipBar.fillOrigin = (int)Image.OriginHorizontal.Right;
            skipBar.sprite = HoloStyle.Disc(); // a Filled image needs a sprite to fill
            skipBar.fillAmount = 0f;

            // Over everything, captions included: the intro's transfer flash.
            flash = HoloStyle.Box(root, "Flash", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear).GetComponent<Image>();
        }
    }
}
