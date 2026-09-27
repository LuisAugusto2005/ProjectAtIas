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
        private readonly List<Button> choices = new List<Button>();
        private PlayerDialogueInteractor owner;
        private float reveal;
        private RectTransform canvasRect;
        private RectTransform panelRect;
        private GameObject lastSelected;
        private RectTransform promptBubble;
        private SpeechBubbleGraphic promptGraphic;
        private NpcDialogue promptNpc;
        private ThirdPersonCameraController promptCamera;

        private void Update()
        {
            if (owner == null || Keyboard.current == null) return;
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
            Vector3 head = owner.SpeakingNpc.transform.position + Vector3.up * 1.85f;
            Vector3 screen = worldCamera.WorldToScreenPoint(head);
            reveal = Mathf.MoveTowards(reveal, 1f, Time.unscaledDeltaTime / 0.2f);
            bubbleGroup.alpha = screen.z > 0f ? reveal : 0f;
            bubbleGroup.blocksRaycasts = screen.z > 0f;
            float width = Mathf.Min(bubbleWidth, canvasRect.rect.width - 40f);
            panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            LayoutBubble(width);
            PositionBubble(panelRect, speechSurface.GetComponent<SpeechBubbleGraphic>(), screen);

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
            responseViewport.anchoredPosition = new Vector2(0f, -speechHeight - 8f);
            responseViewport.sizeDelta = new Vector2(0f, responseHeight);
            float height = speechHeight + responseHeight + 50f;
            panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        private void Awake()
        {
            canvasRect = GetComponent<RectTransform>();
            panelRect = panel.GetComponent<RectTransform>();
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
            promptText.rectTransform.SetParent(promptBubble, false);
            promptText.rectTransform.anchorMin = Vector2.zero;
            promptText.rectTransform.anchorMax = Vector2.one;
            promptText.rectTransform.offsetMin = new Vector2(22f, 16f);
            promptText.rectTransform.offsetMax = new Vector2(-22f, -16f);
            promptText.fontSize = bodyText.fontSizeMax;
            promptText.text = "Press E / X to talk";
            promptText.gameObject.SetActive(true);
            var outline = promptText.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            promptBubble.sizeDelta = new Vector2(promptText.GetPreferredValues().x + 44f, 68f);
        }

        public void ShowPrompt(NpcDialogue npc, ThirdPersonCameraController camera = null)
        {
            promptNpc = npc;
            promptCamera = camera;
            promptBubble.gameObject.SetActive(npc != null && camera != null && owner == null);
        }

        private void UpdatePromptPosition()
        {
            if (promptNpc == null || !promptNpc.isActiveAndEnabled || promptCamera == null || owner != null)
            {
                promptBubble.gameObject.SetActive(false);
                return;
            }
            var worldCamera = promptCamera.GetComponent<Camera>();
            Vector3 head = promptNpc.transform.position + Vector3.up * 1.85f;
            Vector3 viewport = worldCamera.WorldToViewportPoint(head);
            bool visible = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
            promptBubble.gameObject.SetActive(visible);
            if (visible) PositionBubble(promptBubble, promptGraphic, worldCamera.WorldToScreenPoint(head));
        }

        public void Show(DialogueSession session, PlayerDialogueInteractor interactor)
        {
            owner = interactor;
            if (!panel.activeSelf) reveal = 0f;
            ClearChoices();
            panel.SetActive(true);
            speakerText.text = session.Asset.speakerName;
            bodyText.text = session.CurrentNode.text;
            var options = session.CurrentNode.choices;
            if (options != null)
                for (int i = 0; i < options.Length; i++)
                {
                    int index = i;
                    var button = Instantiate(choiceTemplate, choiceRoot);
                    button.gameObject.SetActive(true);
                    button.GetComponentInChildren<TMP_Text>().text = $"{i + 1}   {options[i].text}";
                    button.onClick.AddListener(() => owner.Choose(index));
                    choices.Add(button);
                }
            LayoutBubble(bubbleWidth);
            choiceRoot.anchoredPosition = Vector2.zero;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(choices.Count > 0 ? choices[0].gameObject : closeButton.gameObject);
        }

        public void Hide()
        {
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
        }
    }
}
