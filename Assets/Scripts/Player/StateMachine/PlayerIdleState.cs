public class PlayerIdleState : BasePlayerState {
    public PlayerIdleState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator) 
        : base(context, stateFactory, playerAnimator) {
    }

    public override void OnEnter() {
        base.OnEnter();
    }
    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        //移動入力があったらMove
        if(_context.MoveInput.sqrMagnitude >= PlayerConstants.MOVE_INPUT_THRESHOLD) {
            return _stateFactory.GetPlaeyrState(PlayerState.Move);
        }

        //攻撃入力があったらAttack
        if(_context.ShouldAttack) {
            return _stateFactory.GetPlaeyrState(PlayerState.Attack);
        }

        return this;
    }
    public override void OnExit() {
        base.OnExit();
    }
}