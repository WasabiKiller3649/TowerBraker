public class PlayerStateFactory {
    private readonly PlayerAnimator _animator = default;
    private readonly PlayerContext _context = default;
    private readonly PlayerMovemet _movement = default;
    private readonly MoveContext _moveContext = default;
    private readonly RotateContext _rotateContext = default;
    private readonly IMoveApply _moveApply = default;
    private readonly IRotateApply _rotateApply = default;

    public PlayerStateFactory(PlayerAnimator animator, PlayerContext playerContext,
        PlayerMovemet movement, IMoveApply moveApply, 
        IRotateApply rotateApply) {
        _animator = animator;
        _context = playerContext;
        _movement = movement;
        _moveApply = moveApply;
        _rotateApply = rotateApply;

        _moveContext = new MoveContext();
        _rotateContext = new RotateContext();
    }

    public BasePlayerState GetPlaeyrState(PlayerState state) {
        switch(state) {
            case PlayerState.Idle:
                return new PlayerIdleState(_context, this, _animator);
            case PlayerState.Attack:
                return new PlayerAttackState(_context, this, _animator);
            case PlayerState.Move:
                return new PlayerMoveState(_context, this, _animator, _moveContext, _movement,
                    _rotateContext, _moveApply, _rotateApply);
            default:
                return null;
        }
    }
}