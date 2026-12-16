using UnityEngine;

public class PlayerMoveState : BasePlayerState {
    private readonly MoveContext _moveContext = default;
    private readonly RotateContext _rotateContext = default;
    private readonly PlayerMovement _movement = default;

    public PlayerMoveState(PlayerContext context, PlayerStateFactory stateFactory,
        MoveContext moveContext, 
        PlayerMovement movemet, RotateContext rotateContext) 
        : base(context, stateFactory) {
        _moveContext = moveContext;
        _movement = movemet;
        _rotateContext = rotateContext;
    }

    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _context.Rotation));

        if (_context.ShouldAttack) {
            return _stateFactory.GetPlayerState(PlayerState.Attack);
        }
        if(!_context.ShouldMove) {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }
        if(_context.ShouldDodge) {
            return _stateFactory.GetPlayerState(PlayerState.Dodge);
        }

        return this;
    }
}