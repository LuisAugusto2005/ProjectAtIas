/// <summary>
/// Classe base para todos os estados do personagem (Idle, Walk, e futuros como Run, Jump, Interact, etc)
/// Cada estado decide, no próprio Tick, se deve transicionar para outro estado — assim toda a lógica de 
/// "quando mudar de estado" fica dentro do próprio estado, e não espalhada pelo PlayerController
/// </summary>
public abstract class PlayerState
{
    protected readonly PlayerController player;

    protected PlayerState(PlayerController player)
    {
        this.player = player;
    }

    /// <summary>
    /// Velocidade máxima que o PlayerController pode atingir neste estado
    /// </summary>
    public virtual float MaxSpeed => player.WalkSpeed;

    /// <summary>
    /// Chamado uma única vez ao entrar neste estado
    /// </summary>
    public virtual void Enter() { }

    /// <summary>
    /// Chamado todo frame (Update) enquanto este estado está ativo
    /// </summary>
    public virtual void Tick() { }

    /// <summary>
    /// Chamado todo FixedUpdate
    /// Util futuramente para física
    /// </summary>
    public virtual void FixedTick() { }

    /// <summary>
    /// Chamado uma única vez ao sair deste estado
    /// </summary>
    public virtual void Exit() { }
}
