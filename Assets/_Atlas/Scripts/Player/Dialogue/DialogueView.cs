using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Atlas.Dialogue
{
    [DefaultExecutionOrder(100)]
    public sealed class DialogueView : MonoBehaviour
    {
        public GameObject panel;
        public TMP_Text speakerText;
        public TMP_Text bodyText;
        public TMP_Text promptText;
        public RectTransform choiceRoot;
        public Button choiceTemplate;
        public Button closeButton;
        public RectTransform speechSurface;
        public RectTransform responseViewport;
        public CanvasGroup bubbleGroup;
        [Min(280f)] public float bubbleWidth = 540f;
        [Min(1f)] public float charactersPerSecond = 34f;
        [Min(0f)] public float bubbleEntranceDuration = 0.28f;
        [Min(0f)] public float responseEntranceDuration = 0.3f;
        public bool IsRevealing => textReveal != null && textReveal.IsRevealing;
        public bool CanChoose => owner != null && choicesAvailable;
        private DialogueTextReveal textReveal;
        private bool choicesAvailable;
        private CanvasGroup responseGroup;
        private CanvasGroup closeGroup;
        private float responseReveal;
        private bool responsesStarted;
        private readonly List<Button> choices = new List<Button>();
        private PlayerDialogueInteractor owner;
        private float reveal;
        private RectTransform canvasRect;
        private RectTransform panelRect;
        private GameObject lastSelected;
        private RectTransform promptBubble;
        private SpeechBubbleGraphic promptGraphic;
        private CanvasGroup promptGroup;
        private float promptReveal;
        private InteractableTarget promptNpc;
        private ThirdPersonCameraController promptCamera;

        private void Update()
        {
            if (owner == null) return;
            textReveal.Tick(Time.unscaledDeltaTime, charactersPerSecond);
            if (textReveal.Progress >= 0.85f) responsesStarted = true;
            if (responsesStarted)
                responseReveal = responseEntranceDuration <= 0f ? 1f :
                    Mathf.MoveTowards(responseReveal, 1f, Time.unscaledDeltaTime / responseEntranceDuration);
            UpdateResponsePresentation();
            if (!CanChoose || Keyboard.current == null) return;
            for (int i = 0; i < Mathf.Min(choices.Count, 9); i++)
                if (Keyboard.current[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                {
                    owner.Choose(i);
                    return;
                }
        }

        private void LateUpdate()
        {
            UpdatePromptPosition();
            if (owner == null || owner.SpeakingNpc == null) return;
            var worldCamera = owner.explorationCamera.GetComponent<Camera>();
            Vector3 head = owner.SpeakingNpc.SpeechPoint;
            Vector3 screen = worldCamera.WorldToScreenPoint(head);
            bubbleGroup.blocksRaycasts = screen.z > 0f;
            float width = Mathf.Min(bubbleWidth, canvasRect.rect.width - 40f);
            panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            LayoutBubble(width);
            PositionBubble(panelRect, speechSurface.GetComponent<SpeechBubbleGraphic>(), screen);
            AnimateEntrance(panelRect, bubbleGroup, ref reveal, screen.z > 0f);

            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected != lastSelected && selected.transform.IsChildOf(choiceRoot))
            {
                // Keep keyboard/controller selection visible when an authored list needs scrolling.
                var selectedRect = selected.GetComponent<RectTransform>();
                float top = -selectedRect.anchoredPosition.y - selectedRect.rect.height * (1f - selectedRect.pivot.y);
                float scrollOffset = choiceRoot.anchoredPosition.y;
                if (top < scrollOffset) scrollOffset = top;
                if (top + selectedRect.rect.height > scrollOffset + responseViewport.rect.height)
                    scrollOffset = top + selectedRect.rect.height - responseViewport.rect.height;
                choiceRoot.anchoredPosition = new Vector2(0f, Mathf.Max(0f, scrollOffset));
            }
            lastSelected = selected;
        }

        private static void ResetEntrance(RectTransform rect, CanvasGroup group, ref float progress)
        {
            progress = 0f;
            group.alpha = 0f;
            rect.localScale = Vector3.one * 0.94f;
        }

        private void AnimateEntrance(RectTransform rect, CanvasGroup group, ref float progress, bool visible)
        {
            progress = bubbleEntranceDuration <= 0f ? 1f :
                Mathf.MoveTowards(progress, 1f, Time.unscaledDeltaTime / bubbleEntranceDuration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            group.alpha = visible ? Mathf.SmoothStep(0f, 1f, progress) : 0f;
            rect.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, eased);
            // PositionBubble supplies a fresh anchor each frame, so the offset never accumulates.
            rect.anchoredPosition += Vector2.down * (12f * (1f - eased));
        }

        private void PositionBubble(RectTransform rect, SpeechBubbleGraphic graphic, Vector3 screen)
        {
            var canvas = GetComponent<Canvas>();
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, uiCamera, out var anchor);
            float width = rect.rect.width;
            float height = rect.rect.height;
            Rect bounds = canvasRect.rect;
            bool left = anchor.x + 42f + width > bounds.xMax - 20f;
            Vector2 position = new Vector2(left ? anchor.x - width - 42f : anchor.x + 42f, anchor.y + 48f);
            position.x = Mathf.Clamp(position.x, bounds.xMin + 20f, bounds.xMax - width - 20f);
            position.y = Mathf.Clamp(position.y, bounds.yMin + height + 20f, bounds.yMax - 20f);
            rect.anchoredPosition = position;
            if (graphic.tailOnRight != left)
            {
                graphic.tailOnRight = left;
                graphic.SetVerticesDirty();
            }
        }

        private void LayoutBubble(float width)
        {
            float speechHeight = Mathf.Clamp(bodyText.GetPreferredValues(bodyText.text, width - 44f, 0f).y + 32f, 68f, 210f);
            speechSurface.sizeDelta = new Vector2(0f, speechHeight);
            float responseHeight = Mathf.Min(choices.Count * 46f, 184f);
            float entranceOffset = 10f * Mathf.Pow(1f - responseReveal, 3f);
            responseViewport.anchoredPosition = new Vector2(0f, -speechHeight - 8f - entranceOffset);
            responseViewport.sizeDelta = new Vector2(0f, responseHeight);
            float height = speechHeight + responseHeight + 50f;
            panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private void Awake()
        {
            canvasRect = GetComponent<RectTransform>();
            panelRect = panel.GetComponent<RectTransform>();
            textReveal = new DialogueTextReveal(bodyText);
            responseGroup = responseViewport.GetComponent<CanvasGroup>();
            if (responseGroup == null) responseGroup = responseViewport.gameObject.AddComponent<CanvasGroup>();
            closeGroup = closeButton.GetComponent<CanvasGroup>();
            if (closeGroup == null) closeGroup = closeButton.gameObject.AddComponent<CanvasGroup>();
            var closeColors = closeButton.colors;
            closeColors.disabledColor = closeColors.normalColor;
            closeButton.colors = closeColors;
            CreatePromptBubble();
            panel.SetActive(false);
            choiceTemplate.gameObject.SetActive(false);
            ShowPrompt(null);
            closeButton.onClick.AddListener(() => owner?.EndDialogue());
        }

        private void CreatePromptBubble()
        {
            promptBubble = new GameObject("Interaction Prompt Bubble", typeof(RectTransform)).GetComponent<RectTransform>();
            promptBubble.SetParent(transform, false);
            promptBubble.anchorMin = promptBubble.anchorMax = new Vector2(0.5f, 0.5f);
            promptBubble.pivot = new Vector2(0f, 1f);
            promptGraphic = promptBubble.gameObject.AddComponent<SpeechBubbleGraphic>();
            var speechGraphic = speechSurface.GetComponent<SpeechBubbleGraphic>();
            promptGraphic.color = speechGraphic.color;
            promptGraphic.radius = speechGraphic.radius;
            promptGraphic.raycastTarget = false;
            promptGroup = promptBubble.gameObject.AddComponent<CanvasGroup>();
            promptGroup.interactable = false;
            promptGroup.blocksRaycasts = false;
            promptText.rectTransform.SetParent(promptBubble, false);
            promptText.rectTransform.anchorMin = Vector2.zero;
            promptText.rectTransform.anchorMax = Vector2.one;
            promptText.rectTransform.offsetMin = new Vector2(22f, 16f);
            promptText.rectTransform.offsetMax = new Vector2(-22f, -16f);
            promptText.fontSize = bodyText.fontSizeMax;
            promptText.text = "Aperte E / X para conversar";
            promptText.gameObject.SetActive(true);
            var outline = promptText.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            promptBubble.sizeDelta = new Vector2(promptText.GetPreferredValues().x + 44f, 68f);
        }

        public void ShowPrompt(InteractableTarget npc, ThirdPersonCameraController camera = null)
        {
            if (promptNpc != npc || promptCamera != camera)
                ResetEntrance(promptBubble, promptGroup, ref promptReveal);
            promptNpc = npc;
            promptCamera = camera;
            // Uma pessoa pede "conversar", um braseiro pede "usar": o alvo diz o que a bolha fala.
            if (npc != null && promptText != null && promptText.text != npc.PromptText)
            {
                promptText.text = npc.PromptText;
                promptBubble.sizeDelta = new Vector2(promptText.GetPreferredValues().x + 44f, 68f);
            }
            if (npc == null || camera == null || owner != null)
                promptBubble.gameObject.SetActive(false);
        }

        private void UpdatePromptPosition()
        {
            if (promptNpc == null || !promptNpc.isActiveAndEnabled || promptCamera == null || owner != null)
            {
                promptBubble.gameObject.SetActive(false);
                return;
            }
            var worldCamera = promptCamera.GetComponent<Camera>();
            Vector3 head = promptNpc.SpeechPoint;
            Vector3 viewport = worldCamera.WorldToViewportPoint(head);
            // In front of the camera is enough: an anchor above the frame (a tall rock, a low camera close to it) keeps
            // the prompt pinned inside the edge instead of hiding it. Hidden, the E worked but nothing said so.
            bool visible = viewport.z > 0f;
            viewport.x = Mathf.Clamp(viewport.x, 0.08f, 0.92f);
            viewport.y = Mathf.Clamp(viewport.y, 0.12f, 0.72f); // under the tracker and the objects strip
            if (visible && !promptBubble.gameObject.activeSelf)
                ResetEntrance(promptBubble, promptGroup, ref promptReveal);
            promptBubble.gameObject.SetActive(visible);
            if (visible)
            {
                PositionBubble(promptBubble, promptGraphic, worldCamera.ViewportToScreenPoint(viewport));
                AnimateEntrance(promptBubble, promptGroup, ref promptReveal, true);
            }
        }

        public void Show(DialogueSession session, PlayerDialogueInteractor interactor)
        {
            owner = interactor;
            if (!panel.activeSelf) ResetEntrance(panelRect, bubbleGroup, ref reveal);
            ClearChoices();
            responseReveal = 0f;
            responsesStarted = false;
            panel.SetActive(true);
            speakerText.text = session.Asset.speakerName;
            bodyText.text = session.CurrentText;
            var options = session.VisibleChoices();
            if (options != null)
                for (int i = 0; i < options.Length; i++)
                {
                    int index = i;
                    var button = Instantiate(choiceTemplate, choiceRoot);
                    var colors = button.colors;
                    colors.disabledColor = colors.normalColor;
                    button.colors = colors;
                    button.gameObject.SetActive(true);
                    var label = button.GetComponentInChildren<TMP_Text>();
                    label.text = $"{i + 1}   {options[i].text}";
                    if (session.IsRead(options[i])) label.alpha = 0.5f; // already heard: dimmed, still pickable
                    button.onClick.AddListener(() => owner.Choose(index));
                    choices.Add(button);
                }
            LayoutBubble(bubbleWidth);
            choiceRoot.anchoredPosition = Vector2.zero;
            textReveal.Begin(session.CurrentText);
            SetChoicesAvailable(false);
            UpdateResponsePresentation();
        }

        public void CompleteCurrentLine()
        {
            if (owner == null || !IsRevealing) return;
            textReveal.Complete();
            responsesStarted = true;
            UpdateResponsePresentation();
        }

        private void UpdateResponsePresentation()
        {
            responseGroup.alpha = Mathf.SmoothStep(0f, 1f, responseReveal);
            closeGroup.alpha = responseGroup.alpha;
            responseViewport.localScale = Vector3.one * Mathf.Lerp(0.97f, 1f,
                1f - Mathf.Pow(1f - responseReveal, 3f));
            closeButton.transform.localScale = responseViewport.localScale;
            bool available = !IsRevealing && responseReveal >= 1f;
            if (choicesAvailable != available) SetChoicesAvailable(available);
        }

        private void SetChoicesAvailable(bool available)
        {
            choicesAvailable = available;
            responseGroup.interactable = available;
            responseGroup.blocksRaycasts = available;
            closeGroup.interactable = available;
            closeGroup.blocksRaycasts = available;
            closeButton.interactable = available;
            foreach (var button in choices) button.interactable = available;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(available ?
                    (choices.Count > 0 ? choices[0].gameObject : closeButton.gameObject) : null);
        }

        public void Hide()
        {
            textReveal.Clear();
            SetChoicesAvailable(false);
            responseReveal = 0f;
            responsesStarted = false;
            responseGroup.alpha = 0f;
            closeGroup.alpha = 0f;
            ClearChoices();
            panel.SetActive(false);
            owner = null;
        }

        private void ClearChoices()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            foreach (var button in choices)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
            choices.Clear();
        }

        private void OnDisable()
        {
            if (owner != null) owner.EndDialogue();
            if (promptBubble != null) promptBubble.gameObject.SetActive(false);
        }
    }
}
