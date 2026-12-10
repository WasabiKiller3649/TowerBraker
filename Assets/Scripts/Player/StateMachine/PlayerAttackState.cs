public class PlayerAttackState : BasePlayerState {
    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator)
        : base(context, stateFactory, playerAnimator) {
    }

    public override void OnEnter() {
        _context.Attack();
    }

    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        //攻撃入力があった時、攻撃する
        if (_context.IsAttacked) {
            _context.UpdateAttackCool(deltaTime);
        } else {
            return _stateFactory.GetPlaeyrState(PlayerState.Idle);
        }

        return this;
    }
}