using System.Collections;
using Atlas.Dialogue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class DialogueInteractionTests
{
    private PlayerController player;
    private PlayerDialogueInteractor interactor;
    private ThirdPersonCameraController camera;
    private NpcDialogue npc;
#if UNITY_EDITOR
    private InputSettings.EditorInputBehaviorInPlayMode previousEditorInputBehavior;
#endif
    private InputSettings.BackgroundBehavior previousBackgroundBehavior;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        // Batch mode has no focused Game view. Route synthetic devices to the game.
#if UNITY_EDITOR
        previousEditorInputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        previousBackgroundBehavior = InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        yield return SceneManager.LoadSceneAsync("New Scene");
        player = Object.FindFirstObjectByType<PlayerController>();
        interactor = player.GetComponent<PlayerDialogueInteractor>();
        camera = Object.FindFirstObjectByType<ThirdPersonCameraController>();
        npc = Object.FindFirstObjectByType<NpcDialogue>();
        Assert.NotNull(npc);
        Assert.NotNull(interactor);
        Assert.IsFalse(player.enabled, "The original intro should still own player control.");
        Assert.IsFalse(interactor.TryBegin(npc), "Dialogue must not interrupt the intro.");
        float deadline = Time.realtimeSinceStartup + 20f;
        while ((!player.enabled || !camera.enabled) && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.IsTrue(player.enabled, "Player intro event did not release control.");
        Assert.IsTrue(camera.enabled, "Camera intro event did not release control.");
        yield return null;
        PlacePlayer(npc.transform.position + Vector3.back * 1.8f);
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        if (interactor != null) interactor.EndDialogue();
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInputBehavior;
#endif
        InputSystem.settings.backgroundBehavior = previousBackgroundBehavior;
        yield return null;
    }

    private void PlacePlayer(Vector3 position)
    {
        player.Controller.enabled = false;
        player.transform.position = position;
        player.Controller.enabled = true;
        Physics.SyncTransforms();
    }

    [UnityTest]
    public IEnumerator ConversationShowsChoicesAndRestoresControl()
    {
        Assert.AreEqual(npc, interactor.FindTarget());
        Assert.IsTrue(interactor.TryBegin(npc));
        Assert.IsTrue(player.IsDialogueActive);
        Assert.IsTrue(camera.IsDialogueActive);
        Assert.IsTrue(interactor.view.panel.activeSelf);
        Assert.AreEqual(3, interactor.view.choiceRoot.GetComponentsInChildren<Button>().Length);
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        yield return null;
        interactor.Choose(0);
        Assert.AreEqual(1, interactor.Session.NodeIndex);
        yield return null;
        interactor.EndDialogue();
        Assert.IsFalse(player.IsDialogueActive);
        Assert.IsFalse(camera.IsDialogueActive);
        Assert.IsFalse(interactor.view.panel.activeSelf);
        yield return null;
        Assert.IsTrue(interactor.TryBegin(npc));
        Assert.AreEqual(0, interactor.Session.NodeIndex);
        yield return null;
        interactor.Choose(2);
        Assert.IsFalse(interactor.Session.IsOpen);
        Assert.IsFalse(player.IsDialogueActive);
    }

    [UnityTest]
    public IEnumerator RangeAndWallsPreventConversation()
    {
        PlacePlayer(npc.transform.position + Vector3.back * 4f);
        Assert.IsFalse(interactor.TryBegin(npc));
        PlacePlayer(npc.transform.position + Vector3.back * 1.8f);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = npc.transform.position + new Vector3(0f, 1f, -0.9f);
        wall.transform.localScale = new Vector3(2f, 3f, 0.15f);
        Physics.SyncTransforms();
        Assert.IsNull(interactor.FindTarget());
        Assert.IsFalse(interactor.TryBegin(npc));
        Object.Destroy(wall);
        yield return null;
        Assert.IsTrue(interactor.TryBegin(npc));
    }

    [UnityTest]
    public IEnumerator DisablingNpcOrInteractorReleasesControl()
    {
        Assert.IsTrue(interactor.TryBegin(npc));
        npc.gameObject.SetActive(false);
        yield return null;
        Assert.IsFalse(player.IsDialogueActive);
        Assert.IsFalse(camera.IsDialogueActive);
        npc.gameObject.SetActive(true);
        Assert.IsTrue(interactor.TryBegin(npc));
        interactor.enabled = false;
        Assert.IsFalse(player.IsDialogueActive);
        Assert.IsFalse(camera.IsDialogueActive);
        Assert.IsFalse(interactor.view.panel.activeSelf);
    }

    [UnityTest]
    public IEnumerator KeyboardOpensCancelsAndMovementResumes()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            Assert.IsTrue(interactor.Session.IsOpen,
                $"Keyboard={Keyboard.current?.name}, expected={keyboard.name}, E={keyboard.eKey.isPressed}, target={interactor.CurrentTarget}, range={Vector3.Distance(player.transform.position, npc.transform.position)}");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
            yield return null;
            yield return null;
            Assert.AreEqual(1, interactor.Session.NodeIndex, "Enter should activate the selected response.");
            var position = player.transform.position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.AreEqual(position.x, player.transform.position.x, 0.01f);
            Assert.AreEqual(position.z, player.transform.position.z, 0.01f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return null;
            Assert.IsFalse(interactor.Session.IsOpen);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            for (int i = 0; i < 10; i++) yield return null;
            Assert.Greater(player.CurrentSpeed, 0f);
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    [UnityTest]
    public IEnumerator GamepadOpensAndCancels()
    {
        var pad = InputSystem.AddDevice<Gamepad>();
        try
        {
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.West));
            yield return null;
            yield return null;
            Assert.IsTrue(interactor.Session.IsOpen);
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            Assert.AreEqual(1, interactor.Session.NodeIndex, "A should activate the selected response.");
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
            yield return null;
            yield return null;
            Assert.IsFalse(interactor.Session.IsOpen);
            Assert.IsFalse(player.IsDialogueActive);
        }
        finally { InputSystem.RemoveDevice(pad); }
    }

    [UnityTest]
    public IEnumerator DialogueLayoutFitsAndRendersPreview()
    {
        Assert.IsTrue(interactor.TryBegin(npc));
        yield return new WaitForSecondsRealtime(camera.dialogueTransitionDuration + 0.1f);
        var canvas = interactor.view.GetComponent<Canvas>();
        var renderCamera = camera.GetComponent<Camera>();
        var target = new RenderTexture(1280, 720, 24);
        var previousTarget = renderCamera.targetTexture;
        var previousActive = RenderTexture.active;
        var pixels = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = renderCamera;
            canvas.planeDistance = 0.5f;
            renderCamera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.IsFalse(interactor.view.bodyText.isTextOverflowing);
            var viewport = interactor.view.choiceRoot.parent as RectTransform;
            Assert.LessOrEqual(interactor.view.choiceRoot.rect.height, viewport.rect.height + 1f);
            RenderPipeline.SubmitRenderRequest(renderCamera, new RenderPipeline.StandardRequest { destination = target });
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
            pixels.Apply();
            System.IO.Directory.CreateDirectory("Logs");
            System.IO.File.WriteAllBytes("Logs/dialogue-bubble-preview.png", pixels.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.worldCamera = null;
            renderCamera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(pixels);
        }
    }

    [UnityTest]
    public IEnumerator CloseUpInterpolatesAndReturnsToExploration()
    {
        Vector3 startPosition = camera.transform.position;
        Quaternion startRotation = camera.transform.rotation;
        Assert.IsTrue(interactor.TryBegin(npc));
        Assert.AreEqual(startPosition, camera.transform.position, "Starting a shot must not teleport the camera.");
        yield return new WaitForSecondsRealtime(camera.dialogueTransitionDuration + 0.1f);
        Assert.Greater(Vector3.Distance(startPosition, camera.transform.position), 0.3f);
        Vector3 head = camera.GetComponent<Camera>().WorldToViewportPoint(npc.transform.position + Vector3.up * 1.85f);
        Assert.That(head.x, Is.InRange(0.1f, 0.85f));
        Assert.That(head.y, Is.InRange(0.1f, 0.95f));
        Vector3 closeUp = camera.transform.position;
        interactor.EndDialogue();
        Assert.AreEqual(closeUp, camera.transform.position, "Closing a shot must not teleport the camera.");
        yield return new WaitForSecondsRealtime(camera.dialogueTransitionDuration + 0.15f);
        Assert.Less(Vector3.Distance(startPosition, camera.transform.position), 0.1f);
        Assert.Less(Quaternion.Angle(startRotation, camera.transform.rotation), 0.1f);
    }

    [UnityTest]
    public IEnumerator NumericShortcutAndMouseClickChooseResponses()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            Assert.IsTrue(interactor.TryBegin(npc));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2));
            yield return null;
            yield return null;
            Assert.AreEqual(2, interactor.Session.NodeIndex);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            interactor.EndDialogue();
            yield return null;
            Assert.IsTrue(interactor.TryBegin(npc));
            yield return new WaitForSecondsRealtime(camera.dialogueTransitionDuration + 0.2f);
            var button = interactor.view.choiceRoot.GetComponentsInChildren<Button>()[0];
            var rect = button.GetComponent<RectTransform>();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            yield return null;
            yield return null;
            Assert.AreEqual(1, interactor.Session.NodeIndex, "Click should activate the speech bubble response.");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
        }
    }
}
