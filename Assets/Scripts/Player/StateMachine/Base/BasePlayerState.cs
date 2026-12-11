public abstract class BasePlayerState {
    protected readonly PlayerContext _context = default;
    protected readonly PlayerStateFactory _stateFactory = default;

    public BasePlayerState(PlayerContext context, PlayerStateFactory stateFactory) {
        _context = context;
        _stateFactory = stateFactory;
    }

    public virtual void OnEnter() { }

    public virtual BasePlayerState OnUpdate(float deltaTime) {
        _context.ReadInput();
        _context.ApplyMovement();

        return OnStateUpdate(deltaTime);
    }

    protected virtual BasePlayerState OnStateUpdate(float deltaTime) {
        return this;
    }

    public virtual void OnExit() { }
}