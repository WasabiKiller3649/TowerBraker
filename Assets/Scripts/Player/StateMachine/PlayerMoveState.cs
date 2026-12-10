using UnityEngine;

public class PlayerMoveState : BasePlayerState {
    private readonly MoveContext _moveContext = default;
    private readonly RotateContext _rotateContext = default;
    private readonly PlayerMovemet _movement = default;
    private readonly IMoveApply _moveApply = default;
    private readonly IRotateApply _rotateApply = default;

    public PlayerMoveState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator, MoveContext moveContext, 
        PlayerMovemet movemet, RotateContext rotateContext, 
        IMoveApply moveApply, IRotateApply rotateApply) 
        : base(context, stateFactory, playerAnimator) {
        _moveContext = moveContext;
        _movement = movemet;
        _rotateContext = rotateContext;
        _moveApply = moveApply;
        _rotateApply = rotateApply;
    }

    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _context.Rotation));

        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        if (!_context.IsAttacked) {
            _rotateApply.ApplyRotation(rotation);
            _moveApply.Move(moveValue);
        }

        if(_context.ShouldAttack) {
            return _stateFactory.GetPlaeyrState(PlayerState.Attack);
        }
        if(_context.MoveInput.sqrMagnitude < PlayerConstants.MOVE_INPUT_THRESHOLD) {
            return _stateFactory.GetPlaeyrState(PlayerState.Idle);
        }

        return this;
    }
}