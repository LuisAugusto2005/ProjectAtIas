using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

/// <summary>
/// Core do menu de seleção de região.
/// Overview: o planeta gira e o jogador escolhe uma região (mouse, teclado ou gamepad).
/// Focusing/RegionSelected: a câmera voa em arco até a região e o painel mostra os dados dela.
/// Entering: a câmera mergulha na região enquanto a tela escurece e a cena carrega em segundo plano.
/// </summary>
public class RegionSelector : MonoBehaviour
{
    private enum MenuState { Overview, Focusing, RegionSelected, Returning, Entering }

    // Regions facing away from the camera more than this are hidden and cannot be picked.
    private const float MinFacing = 0.1f;
    // Shifts the focused region left of center, away from the info card on the right.
    private const float FramingOffset = 0.45f;

    [Header("Referências")]
    public Camera mainCamera;
    public CameraOrbitController orbitController;
    public PlanetRotator planetRotator;
    public RegionUIPanel uiPanel;
    public Transform planetCenter; // geralmente o transform do próprio planeta

    [Header("Seleção")]
    [Tooltip("Distância máxima (em pixels) entre apertar e soltar o mouse para contar como clique e não arrasto de câmera")]
    public float clickMoveThreshold = 8f;
    [Tooltip("Raio em pixels (numa tela 1080p) ao redor de um marcador que ainda conta como 'em cima' dele")]
    public float pickRadius = 40f;

    [Header("Transição de foco")]
    public float focusDistance = 3f; // distância padrão da câmera até a região
    public float transitionDuration = 1f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Entrada na região")]
    [Tooltip("Duração do mergulho da câmera até a região antes de trocar de cena")]
    public float enterDuration = 1.4f;

    private MenuState currentState = MenuState.Overview;
    private RegionHotspot[] regions = Array.Empty<RegionHotspot>();
    private Vector2 mouseDownPosition;

    // Pose de "visão geral" salva ao focar uma região, para o botão de voltar
    private Vector3 overviewPosition;
    private Quaternion overviewRotation;

    public RegionHotspot CurrentRegion { get; private set; }
    public RegionHotspot HoveredRegion { get; private set; }
    public RegionHotspot[] Regions => regions;
    public bool IsFocused => currentState == MenuState.RegionSelected;
    private bool IsBusy => currentState is MenuState.Focusing or MenuState.Returning or MenuState.Entering;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        // West to east, so left/right input travels across the globe the way the map reads.
        regions = FindObjectsByType<RegionHotspot>(FindObjectsSortMode.None);
        Array.Sort(regions, (a, b) => a.longitude.CompareTo(b.longitude));

        overviewPosition = mainCamera.transform.position;
        overviewRotation = mainCamera.transform.rotation;
        uiPanel.Init(this);
    }

    void Update()
    {
        if (IsBusy)
        {
            HoveredRegion = null;
            return;
        }

        var mouse = Mouse.current;
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;

        if (mouse != null)
        {
            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            HoveredRegion = overUi ? null : PickAt(pointer);

            if (mouse.leftButton.wasPressedThisFrame)
                mouseDownPosition = pointer;
            if (mouse.leftButton.wasReleasedThisFrame && HoveredRegion != null
                && Vector2.Distance(mouseDownPosition, pointer) <= clickMoveThreshold)
                FocusOnRegion(HoveredRegion);
            if (mouse.rightButton.wasPressedThisFrame)
                GoBackToOverview();
        }

        if (Pressed(keyboard?.rightArrowKey, keyboard?.dKey, pad?.dpad.right, pad?.rightShoulder)) Cycle(1);
        else if (Pressed(keyboard?.leftArrowKey, keyboard?.aKey, pad?.dpad.left, pad?.leftShoulder)) Cycle(-1);
        else if (Pressed(keyboard?.enterKey, keyboard?.numpadEnterKey, keyboard?.spaceKey, pad?.buttonSouth))
        {
            if (IsFocused) EnterRegion();
            else Cycle(1);
        }
        else if (Pressed(keyboard?.escapeKey, keyboard?.backspaceKey, pad?.buttonEast))
            GoBackToOverview();
    }

    private static bool Pressed(params ButtonControl[] controls)
    {
        foreach (var control in controls)
            if (control != null && control.wasPressedThisFrame) return true;
        return false;
    }

    /// <summary>1 = de frente para a câmera, 0 = na borda do planeta, negativo = do outro lado.</summary>
    public float FacingCamera(RegionHotspot region)
    {
        Vector3 position = region.transform.position;
        Vector3 normal = (position - planetCenter.position).normalized;
        return Vector3.Dot(normal, (mainCamera.transform.position - position).normalized);
    }

    // Screen-space picking: a generous radius around each visible marker instead of tiny colliders.
    private RegionHotspot PickAt(Vector2 pointer)
    {
        float maxDistance = pickRadius * Screen.height / 1080f;
        RegionHotspot best = null;
        foreach (var region in regions)
        {
            if (FacingCamera(region) < MinFacing) continue;
            Vector3 screen = mainCamera.WorldToScreenPoint(region.transform.position);
            float distance = Vector2.Distance(pointer, screen);
            if (screen.z > 0f && distance < maxDistance)
            {
                best = region;
                maxDistance = distance;
            }
        }
        return best;
    }

    /// <summary>Foca a região anterior/seguinte, de oeste para leste.</summary>
    public void Cycle(int step)
    {
        if (regions.Length == 0 || IsBusy) return;
        int index = CurrentRegion != null ? Array.IndexOf(regions, CurrentRegion) : (step > 0 ? -1 : 0);
        FocusOnRegion(regions[(index + step + regions.Length) % regions.Length]);
    }

    public void FocusOnRegion(RegionHotspot hotspot)
    {
        if (hotspot == null || hotspot == CurrentRegion || IsBusy) return;

        if (currentState == MenuState.Overview)
        {
            overviewPosition = mainCamera.transform.position;
            overviewRotation = mainCamera.transform.rotation;
            planetRotator.StopRotationSmooth(transitionDuration);
            orbitController.SetOrbitEnabled(false);
        }

        CurrentRegion = hotspot;
        currentState = MenuState.Focusing;
        uiPanel.Hide();
        StartCoroutine(FocusRoutine(hotspot));
    }

    /// <summary>Botão "Voltar" da UI</summary>
    public void GoBackToOverview()
    {
        if (currentState != MenuState.RegionSelected) return;

        currentState = MenuState.Returning;
        uiPanel.Hide();
        StartCoroutine(ReturnRoutine());
    }

    /// <summary>Botão "Entrar" da UI</summary>
    public void EnterRegion()
    {
        if (currentState != MenuState.RegionSelected || CurrentRegion == null || !CurrentRegion.CanEnter) return;

        currentState = MenuState.Entering;
        uiPanel.Hide();
        StartCoroutine(EnterRoutine(CurrentRegion));
    }

    private IEnumerator FocusRoutine(RegionHotspot hotspot)
    {
        // The pose is re-evaluated every frame because the planet is still slowing down.
        yield return MoveCamera(() => FocusPose(hotspot), transitionDuration);
        currentState = MenuState.RegionSelected;
        uiPanel.Show(hotspot);
    }

    private IEnumerator ReturnRoutine()
    {
        var overview = new Pose(overviewPosition, overviewRotation);
        yield return MoveCamera(() => overview, transitionDuration);
        orbitController.SyncAnglesFromCurrentTransform();
        orbitController.SetOrbitEnabled(true);
        planetRotator.ResumeRotationSmooth(transitionDuration);
        CurrentRegion = null;
        currentState = MenuState.Overview;
    }

    private IEnumerator EnterRoutine(RegionHotspot hotspot)
    {
        AsyncOperation load = SceneManager.LoadSceneAsync(hotspot.sceneToLoad);
        if (load == null) // scene missing from Build Settings; Unity already logged why
        {
            currentState = MenuState.RegionSelected;
            uiPanel.Show(hotspot);
            yield break;
        }
        load.allowSceneActivation = false;

        Transform cam = mainCamera.transform;
        Vector3 startPosition = cam.position;
        Quaternion startRotation = cam.rotation;
        Vector3 target = hotspot.transform.position;
        for (float elapsed = 0f; elapsed < enterDuration; elapsed += Time.deltaTime)
        {
            float t = elapsed / enterDuration;
            Vector3 position = Vector3.Lerp(startPosition, target, t * t * 0.9f); // accelerates into the surface
            cam.SetPositionAndRotation(position, Quaternion.Slerp(startRotation, Quaternion.LookRotation(target - position, cam.up), t));
            uiPanel.SetFade(Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f));
            yield return null;
        }

        uiPanel.SetFade(1f);
        load.allowSceneActivation = true;
    }

    private Pose FocusPose(RegionHotspot hotspot)
    {
        Vector3 normal = (hotspot.transform.position - planetCenter.position).normalized;
        float distance = hotspot.customFocusDistance > 0f ? hotspot.customFocusDistance : focusDistance;
        Quaternion rotation = Quaternion.LookRotation(-normal, Vector3.up);
        Vector3 position = hotspot.transform.position + normal * distance + rotation * Vector3.right * (distance * FramingOffset);
        return new Pose(position, rotation);
    }

    // Flies along an arc around the planet (never through it), lifting a little on long hops.
    private IEnumerator MoveCamera(Func<Pose> targetPose, float duration)
    {
        Transform cam = mainCamera.transform;
        Vector3 center = planetCenter.position;
        Vector3 startOffset = cam.position - center;
        Quaternion startRotation = cam.rotation;

        for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
        {
            float t = transitionCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
            Pose end = targetPose();
            Vector3 endOffset = end.position - center;
            float lift = Mathf.Sin(t * Mathf.PI) * Vector3.Angle(startOffset, endOffset) / 180f * endOffset.magnitude;
            Vector3 direction = Vector3.Slerp(startOffset.normalized, endOffset.normalized, t);
            float distance = Mathf.Lerp(startOffset.magnitude, endOffset.magnitude, t) + lift;
            cam.SetPositionAndRotation(center + direction * distance, Quaternion.Slerp(startRotation, end.rotation, t));
            yield return null;
        }

        Pose final = targetPose();
        cam.SetPositionAndRotation(final.position, final.rotation);
    }
}
