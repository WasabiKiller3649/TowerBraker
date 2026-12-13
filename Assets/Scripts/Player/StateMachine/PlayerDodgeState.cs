using UnityEngine;

/// <summary>
/// Playerの回避時のState
/// </summary>
public class PlayerDodgeState : BasePlayerState {
    private readonly PlayerMovement _movement = default;
    private readonly MoveContext _moveContext = default;
    private readonly RotateContext _rotateContext = default;

    private Vector3 _dodgeDirection = default;
    private float _elapsedTime = 0.0f;
    public PlayerDodgeState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerMovement movement, MoveContext moveContext, 
        RotateContext rotateContext) 
        : base(context, stateFactory) {
        _movement = movement;
        _moveContext = moveContext;
        _rotateContext = rotateContext;
    }

    public override void OnEnter() {
        // StateEnter時移動方向を回避方向とする
        _dodgeDirection = _movement.GetMoveDirection();

        if(_dodgeDirection.sqrMagnitude <= PlayerConstants.MOVE_INPUT_THRESHOLD) {
            _dodgeDirection = _context.Forward;
        }
    }

    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        _elapsedTime += deltaTime;

        Vector3 dodgeMoveValue = _movement.GetDodgeMoveValue(_elapsedTime, _dodgeDirection, out bool isEnd);
        _moveContext.AddMoveValue(dodgeMoveValue);

        if(isEnd) {
            if (_context.ShouldMove) {
                return _stateFactory.GetPlaeyrState(PlayerState.Move);
            }
            if (_context.ShouldAttack) {
                return _stateFactory.GetPlaeyrState(PlayerState.Attack);
            }
            return _stateFactory.GetPlaeyrState(PlayerState.Idle);
        }

        return this;
    }
}