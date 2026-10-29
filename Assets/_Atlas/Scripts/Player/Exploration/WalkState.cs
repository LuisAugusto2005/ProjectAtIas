/// <summary>
/// Estado de caminhada
/// O movimento e a animação já são tratados de forma centralizada no PlayerController
/// este estado só decide quando voltar para o IdleState ou ir para o RunState
/// (espera a velocidade realmente chegar perto de zero, para não voltar pro Idle no meio de uma desaceleração ainda em andamento)
/// </summary>
public class WalkState : PlayerState
{
    public WalkState(PlayerController player) : base(player) { }

    public override void Tick()
    {
        bool moving = player.MoveInput.sqrMagnitude > 0.01f;

        if (!moving && player.CurrentSpeed <= 0.05f)
            player.StateMachine.ChangeState(new IdleState(player));
        else if (moving && player.RunHeld)
            player.StateMachine.ChangeState(new RunState(player));
    }
}