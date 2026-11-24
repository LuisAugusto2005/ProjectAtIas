using System;
using System.Collections;
using Atlas.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Atlas.UI
{
    /// <summary>
    /// Before the exit portal loads the next scene: a closing card that recaps the player's decisions
    /// (<see cref="LevelDefinition.recapLines"/>), then a fade to black. Hooks <see cref="LevelExit"/>; without a
    /// recap title it only fades. Unscaled time throughout.
    /// </summary>
    public sealed class LevelRecapCard : MonoBehaviour
    {
        [Min(0.1f)] public float fadeSeconds = 0.8f;
        [Min(1f)] public float maxHoldSeconds = 20f;

        private Canvas canvas;
        private Image fade;
        private bool running;

        private void OnEnable() => LevelExit.Interceptor = Intercept;

        private void OnDisable()
        {
            if (LevelExit.Interceptor == Intercept) LevelExit.Interceptor = null;
        }

        private bool Intercept(Action load)
        {
            if (running) return true;
            var session = LevelSession.Current;
            if (session == null || session.Definition == null) return false;
            StartCoroutine(Sequence(session, load));
            return true;
        }

        private IEnumerator Sequence(LevelSession session, Action load)
        {
            running = true;
            // The player cannot walk or press E on the king beside the portal while the card shows (the card also draws above the pause menu).
            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.ScriptedControl = true;
            BuildUi();
            var lines = session.Definition.RecapFor(session.State);
            var holder = canvas.transform.Find("Card");
            if (!string.IsNullOrWhiteSpace(session.Definition.recapTitle) && lines.Count > 0)
            {
                holder.gameObject.SetActive(true);
                var label = holder.GetComponentInChildren<TextMeshProUGUI>();
                label.text = $"<color={HoloStyle.AccentHex}><size=30><b>{session.Definition.recapTitle}</b></size></color>\n\n" +
                             "<size=19>" + string.Join("\n\n", lines) + "</size>\n\n" +
                             $"<color={HoloStyle.DimHex}><size=14>Pressione E para continuar</size></color>";
                yield return Fade(0f, 0.85f);
                float t = 0f;
                while (t < maxHoldSeconds && !Continue())
                {
                    t += Time.unscaledDeltaTime;
                    yield return null;
                }
                holder.gameObject.SetActive(false);
            }
            yield return Fade(fade.color.a, 1f);
            load();
        }

        private static bool Continue() =>
            Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame ||
                                         Keyboard.current.spaceKey.wasPressedThisFrame) ||
            Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

        private IEnumerator Fade(float from, float to)
        {
            for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / fadeSeconds));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, to);
        }

        private void BuildUi()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            var go = new GameObject("Level Recap", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120; // above the pause menu: nothing draws over the way out
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var black = HoloStyle.Box(go.transform, "Fade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            fade = black.GetComponent<Image>();
            fade.raycastTarget = true; // block clicks while leaving

            var card = HoloStyle.Box(go.transform, "Card", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-380f, -230f), new Vector2(380f, 230f), Color.clear);
            HoloStyle.Panel(card, HoloStyle.Accent, 1.5f, out var scanlines);
            scanlines.uvRect = new Rect(0f, 0f, 1f, 460f / 4f); // one lit line every 4 px, like the other HUDs
            HoloStyle.Label(card, string.Empty, 19f, TextAlignmentOptions.Center, new Vector2(30f, 24f), new Vector2(-30f, -24f));
            card.gameObject.SetActive(false);
        }
    }
}
