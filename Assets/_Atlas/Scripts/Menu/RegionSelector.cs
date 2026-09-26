using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// Core do menu de seleção de região
/// Detecta cliques (diferenciando de arrastos de camera)
/// máquina de estados (Overview / Focusing / RegionSelected)
/// transição da camera até a região clicada
/// </summary>
public class RegionSelector : MonoBehaviour
{
    private enum MenuState { Overview, Focusing, RegionSelected, Returning }

    [Header("Referências")]
    public Camera mainCamera;
    public CameraOrbitController orbitController;
    public PlanetRotator planetRotator;
    public RegionUIPanel uiPanel;
    public Transform planetCenter; // geralmente o transform do próprio planeta

    [Header("Detecção de clique")]
    [Tooltip("Distância máxima (em pixels) que o mouse pode se mover entre o clique e o soltar para ainda contar como 'clique' e não 'arrasto de camera'")]
    public float clickMoveThreshold = 8f;
    public LayerMask hotspotLayerMask = ~0; // detectando todos os layers

    [Header("Transição de foco")]
    public float focusDistance = 3f; // distância padrão da câmera até a região
    public float transitionDuration = 1f;
    public AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    private MenuState currentState = MenuState.Overview;
    private Vector2 mouseDownPosition;
    private RegionHotspot currentRegion;

    // Guarda a posição/rotação de "visão geral" para poder voltar
    private Vector3 overviewPosition;
    private Quaternion overviewRotation;

    void Start()
    {
        if (mainCamera == null) mainCamera = Camera.main;

        // Salva a posição inicial da camera como "overview" para o botão de voltar
        overviewPosition = mainCamera.transform.position;
        overviewRotation = mainCamera.transform.rotation;
    }

    void Update()
    {
        // Só processa cliques quando livre para selecionar uma nova região
        if (currentState != MenuState.Overview) return;
        if (Mouse.current == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            mouseDownPosition = Mouse.current.position.ReadValue();
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            Vector2 mouseUpPosition = Mouse.current.position.ReadValue();
            float movedDistance = Vector2.Distance(mouseDownPosition, mouseUpPosition);

            if (movedDistance <= clickMoveThreshold)
            {
                TryClickOnHotspot();
            }
        }
    }

    private void TryClickOnHotspot()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        Ray ray = mainCamera.ScreenPointToRay(mousePos);
        if (Physics.Raycast(ray, out RaycastHit hit, 500f, hotspotLayerMask))
        {
            RegionHotspot hotspot = hit.collider.GetComponentInParent<RegionHotspot>();
            if (hotspot != null)
            {
                FocusOnRegion(hotspot);
            }
        }
    }

    public void FocusOnRegion(RegionHotspot hotspot)
    {
        if (currentState != MenuState.Overview) return;

        currentRegion = hotspot;
        currentState = MenuState.Focusing;

        planetRotator.StopRotationSmooth(transitionDuration);
        orbitController.SetOrbitEnabled(false);

        StartCoroutine(MoveCameraTo(hotspot, true));
    }

    /// <summary>
    /// Método do botão "Voltar" na UI
    /// </summary>
    public void GoBackToOverview()
    {
        if (currentState != MenuState.RegionSelected) return;

        currentState = MenuState.Returning;
        uiPanel.Hide();

        StartCoroutine(MoveCameraTo(null, false));
    }

    /// <summary>
    /// Método do botão "ENtrar" na UI
    /// </summary>
    public void EnterRegion()
    {
        if (currentRegion == null || string.IsNullOrEmpty(currentRegion.sceneToLoad))
        {
            Debug.LogWarning("Nenhuma cena configurada para esta região ainda.");
            return;
        }

        SceneManager.LoadScene(currentRegion.sceneToLoad);
    }

    private IEnumerator MoveCameraTo(RegionHotspot hotspot, bool focusing)
    {
        Vector3 startPos = mainCamera.transform.position;
        Quaternion startRot = mainCamera.transform.rotation;

        Vector3 endPos;
        Quaternion endRot;

        if (focusing)
        {
            // Direção do centro do planeta até a região, no espaço do mundo
            Vector3 dirFromCenter = (hotspot.transform.position - planetCenter.position).normalized;
            float dist = hotspot.customFocusDistance > 0f ? hotspot.customFocusDistance : focusDistance;

            endPos = hotspot.transform.position + dirFromCenter * dist;
            endRot = Quaternion.LookRotation(-dirFromCenter, Vector3.up);
        }
        else
        {
            endPos = overviewPosition;
            endRot = overviewRotation;
        }

        Vector3 center = planetCenter.position;
        Vector3 startDir = (startPos - center).normalized;
        Vector3 endDir = (endPos - center).normalized;
        float startDist = Vector3.Distance(startPos, center);
        float endDist = Vector3.Distance(endPos, center);

        float startAzimuth = Mathf.Atan2(startDir.x, startDir.z) * Mathf.Rad2Deg;
        float endAzimuth = Mathf.Atan2(endDir.x, endDir.z) * Mathf.Rad2Deg;
        float startElevation = Mathf.Asin(Mathf.Clamp(startDir.y, -1f, 1f)) * Mathf.Rad2Deg;
        float endElevation = Mathf.Asin(Mathf.Clamp(endDir.y, -1f, 1f)) * Mathf.Rad2Deg;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = transitionCurve.Evaluate(Mathf.Clamp01(elapsed / transitionDuration));

            float azimuth = Mathf.LerpAngle(startAzimuth, endAzimuth, t) * Mathf.Deg2Rad;
            float elevation = Mathf.Lerp(startElevation, endElevation, t) * Mathf.Deg2Rad;
            float dist = Mathf.Lerp(startDist, endDist, t);

            Vector3 dir = new Vector3(
                Mathf.Cos(elevation) * Mathf.Sin(azimuth),
                Mathf.Sin(elevation),
                Mathf.Cos(elevation) * Mathf.Cos(azimuth));

            mainCamera.transform.position = center + dir * dist;
            mainCamera.transform.rotation = Quaternion.Slerp(startRot, endRot, t);

            yield return null;
        }

        mainCamera.transform.position = endPos;
        mainCamera.transform.rotation = endRot;

        if (focusing)
        {
            currentState = MenuState.RegionSelected;
            uiPanel.Show(hotspot);
        }
        else
        {
            orbitController.SyncAnglesFromCurrentTransform();
            orbitController.SetOrbitEnabled(true);
            planetRotator.ResumeRotationSmooth(transitionDuration);
            currentRegion = null;
            currentState = MenuState.Overview;
        }
    }
}