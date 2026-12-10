using System;

/// <summary>
/// <para>プレイヤーの状態を生成します。</para>
/// </summary>
public sealed class PlayerStateFactory
{
    private readonly PlayerAnimator _animator;
    private readonly PlayerContext _context;
    private readonly PlayerMovement _movement;
    private readonly MoveContext _moveContext;
    private readonly RotateContext _rotateContext;
    private readonly IMoveApply _moveApply;
    private readonly IRotateApply _rotateApply;

    /// <summary>
    /// <para>状態の生成に必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="animator">アニメーションの制御。</param>
    /// <param name="playerContext">プレイヤー共通のデータと操作。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerStateFactory(PlayerAnimator animator, PlayerContext playerContext,
        PlayerMovement movement, IMoveApply moveApply, IRotateApply rotateApply)
    {
        _animator = animator ?? throw new ArgumentNullException(nameof(animator));
        _context = playerContext ?? throw new ArgumentNullException(nameof(playerContext));
        _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        _moveApply = moveApply ?? throw new ArgumentNullException(nameof(moveApply));
        _rotateApply = rotateApply ?? throw new ArgumentNullException(nameof(rotateApply));
        _moveContext = new MoveContext();
        _rotateContext = new RotateContext();
    }

    /// <summary>
    /// <para>指定した種類の状態を生成します。</para>
    /// </summary>
    /// <param name="state">生成する状態の種類。</param>
    /// <returns>生成した状態。未実装の種類の場合は null。</returns>
    public BasePlayerState GetPlayerState(PlayerState state)
    {
        switch (state)
        {
            case PlayerState.Idle:
                return new PlayerIdleState(_context, this, _animator);
            case PlayerState.Attack:
                return new PlayerAttackState(_context, this, _animator);
            case PlayerState.Move:
                return new PlayerMoveState(_context, this, _animator, _moveContext, _movement,
                    _rotateContext, _moveApply, _rotateApply);
            default:
                // DamagedとDeadは未実装のため、遷移先なしとして扱う。
                return null;
        }
    }
}
