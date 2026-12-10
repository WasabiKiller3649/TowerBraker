public abstract class BasePlayerState {
    protected readonly PlayerContext _context = default;
    protected readonly PlayerStateFactory _stateFactory = default;
    protected readonly PlayerAnimator _animator = default;

    public BasePlayerState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator) {
        _context = context;
        _stateFactory = stateFactory;
        _animator = playerAnimator;
    }

    public virtual void OnEnter() { }

    public virtual BasePlayerState OnUpdate(float deltaTime) {
        _animator.UpdateAnimator(deltaTime);

        return OnStateUpdate(deltaTime);
    }

    protected virtual BasePlayerState OnStateUpdate(float deltaTime) {
        return this;
    }

    public virtual void OnExit() { }
}