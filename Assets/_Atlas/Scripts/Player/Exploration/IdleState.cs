/// <summary>
/// Estado parado
/// O movimento e a animação já são tratados de forma
/// centralizada no PlayerController — este estado só decide quando é hora de ir para o WalkState ou RunState
/// </summary>
public class IdleState : PlayerState
{
    public IdleState(PlayerController player) : base(player) { }

    public override void Tick()
    {
        if (player.MoveInput.sqrMagnitude > 0.01f)
        {
            player.StateMachine.ChangeState(player.RunHeld ? new RunState(player) : new WalkState(player));
        }
    }
}