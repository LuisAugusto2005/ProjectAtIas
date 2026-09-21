using System.Collections;
using UnityEngine;

/// <summary>
/// Gira o planeta continuamente no eixo Y
/// </summary>
public class PlanetRotator : MonoBehaviour
{
    [Tooltip("Velocidade de rotação em graus por segundo, na velocidade máxima")]
    public float rotationSpeed = 5f;

    [Tooltip("Curva usada para suavizar a transição de velocidade")]
    public AnimationCurve speedTransitionCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    // 1 = girando na velocidade normal, 0 = parado
    private float speedMultiplier = 1f;
    private Coroutine transitionCoroutine;

    void Update()
    {
        if (speedMultiplier > 0f)
        {
            transform.Rotate(Vector3.up, rotationSpeed * speedMultiplier * Time.deltaTime, Space.World);
        }
    }

    /// <summary>Para a rotação instantaneamente</summary>
    public void StopRotation() => SetSpeedMultiplier(0f, 0f);

    /// <summary>Retoma a rotação instantaneamente</summary>
    public void ResumeRotation() => SetSpeedMultiplier(1f, 0f);

    /// <summary>Reduz a velocidade até parar, ao longo de "duration" segundos</summary>
    public void StopRotationSmooth(float duration) => SetSpeedMultiplier(0f, duration);

    /// <summary>Aumenta a velocidade até o normal, ao longo de "duration" segundos</summary>
    public void ResumeRotationSmooth(float duration) => SetSpeedMultiplier(1f, duration);

    private void SetSpeedMultiplier(float target, float duration)
    {
        if (transitionCoroutine != null)
            StopCoroutine(transitionCoroutine);

        if (duration <= 0f)
        {
            speedMultiplier = target;
            return;
        }

        transitionCoroutine = StartCoroutine(FadeSpeedMultiplier(target, duration));
    }

    private IEnumerator FadeSpeedMultiplier(float target, float duration)
    {
        float start = speedMultiplier;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = speedTransitionCurve.Evaluate(Mathf.Clamp01(elapsed / duration));
            speedMultiplier = Mathf.Lerp(start, target, t); // i love larp
            yield return null;
        }

        speedMultiplier = target;
        transitionCoroutine = null;
    }

    public bool IsRotating => speedMultiplier > 0.001f;
}