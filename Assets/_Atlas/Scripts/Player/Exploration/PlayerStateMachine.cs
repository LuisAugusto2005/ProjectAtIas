/// <summary>
/// Máquina de estados simples: guarda qual estado está ativo agora e cuida de chamar Exit/Enter corretamente ao trocar de estado
/// Não é um MonoBehaviour — é só uma classe C# comum, instanciada e controlada pelo PlayerController
/// </summary>
public class PlayerStateMachine
{
    public PlayerState CurrentState { get; private set; }

    public void Initialize(PlayerState startingState)
    {
        CurrentState = startingState;
        CurrentState.Enter();
    }

    public void ChangeState(PlayerState newState)
    {
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState.Enter();
    }

    public void Tick() => CurrentState?.Tick();

    public void FixedTick() => CurrentState?.FixedTick();
}
