public class PlayerIdleState : BasePlayerState {
    public PlayerIdleState(PlayerContext context, PlayerStateFactory stateFactory) 
        : base(context, stateFactory) {
    }

    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        //移動入力があったらMove
        if(_context.ShouldMove) {
            return _stateFactory.GetPlayerState(PlayerState.Move);
        }

        //攻撃入力があったらAttack
        if(_context.ShouldAttack) {
            return _stateFactory.GetPlayerState(PlayerState.Attack);
        }

        if(_context.ShouldDodge) {
            return _stateFactory.GetPlayerState(PlayerState.Dodge);
        }

        return this;
    }
    public override void OnExit() {
        base.OnExit();
    }
}