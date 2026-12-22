using R3;

public class PlayerDeadState : BasePlayerState {
    public Observable<Unit> OnDead => _onDead;

    private readonly Subject<Unit> _onDead = default;
    private readonly CompositeDisposable _disposables = default;

    public PlayerDeadState(PlayerContext context, PlayerStateFactory stateFactory) 
        : base(context, stateFactory) {
        _disposables = new CompositeDisposable();

        _onDead = new Subject<Unit>().AddTo(_disposables);
    }

    public override void OnEnter() {
        _onDead.OnNext(default);
    }

    public override void OnExit() {
        _disposables.Dispose();
    }
}