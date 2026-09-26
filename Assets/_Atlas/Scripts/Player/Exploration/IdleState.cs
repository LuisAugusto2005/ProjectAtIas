/// <summary>
/// Estado parado
/// O movimento e a animação já são tratados de forma
/// centralizada no PlayerController — este estado só decide quando é hora de ir para o WalkState
/// </summary>
public class IdleState : PlayerState
{
    public IdleState(PlayerController player) : base(player) { }

    public override void Tick()
    {
        if (player.MoveInput.sqrMagnitude > 0.01f)
        {
            player.StateMachine.ChangeState(new WalkState(player));
        }
    }
}