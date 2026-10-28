using UnityEngine;

/// <summary>
/// Começa a animação num ponto aleatório e com velocidade levemente diferente,
/// para vários NPCs com a mesma animação não se mexerem todos em sincronia
/// </summary>
[RequireComponent(typeof(Animator))]
public class AnimatorRandomStart : MonoBehaviour
{
    [SerializeField] private Vector2 speedRange = new Vector2(0.9f, 1.1f);

    private void Start()
    {
        var animator = GetComponent<Animator>();
        if (animator.runtimeAnimatorController == null) return;

        animator.Play(0, 0, Random.value); // hash 0 = estado atual, só muda o tempo
        animator.speed = Random.Range(speedRange.x, speedRange.y);
    }
}
