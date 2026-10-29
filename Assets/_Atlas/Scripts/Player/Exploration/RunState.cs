/// <summary>
/// Estado de corrida
/// O movimento e a animação já são tratados de forma centralizada no PlayerController,
/// este estado só aumenta a velocidade máxima e decide quando voltar para o WalkState ou IdleState
/// </summary>
public class RunState : PlayerState
{
    public RunState(PlayerController player) : base(player) { }

    public override float MaxSpeed => player.RunSpeed;

    public override void Tick()
    {
        bool moving = player.MoveInput.sqrMagnitude > 0.01f;

        if (!moving && player.CurrentSpeed <= 0.05f)
            player.StateMachine.ChangeState(new IdleState(player));
        else if (moving && !player.RunHeld)
            player.StateMachine.ChangeState(new WalkState(player));
    }
}
