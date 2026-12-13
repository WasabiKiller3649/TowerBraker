public class PlayerIdleState : BasePlayerState {
    public PlayerIdleState(PlayerContext context, PlayerStateFactory stateFactory) 
        : base(context, stateFactory) {
    }

    public override void OnEnter() {
        _context.ResetAttackType();
    }
    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        //移動入力があったらMove
        if(_context.ShouldMove) {
            return _stateFactory.GetPlaeyrState(PlayerState.Move);
        }

        //攻撃入力があったらAttack
        if(_context.ShouldAttack) {
            return _stateFactory.GetPlaeyrState(PlayerState.Attack);
        }

        if(_context.ShouldDodge) {
            return _stateFactory.GetPlaeyrState(PlayerState.Dodge);
        }

        return this;
    }
    public override void OnExit() {
        base.OnExit();
    }
}