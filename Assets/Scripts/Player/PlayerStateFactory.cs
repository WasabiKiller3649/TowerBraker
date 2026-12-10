using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの状態を生成します。状態は内部状態を持たないため、生成したものを再利用します。</para>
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

    private PlayerIdleState _idleState;
    private PlayerAttackState _attackState;
    private PlayerMoveState _moveState;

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
    /// <para>指定した種類の状態を取得します。</para>
    /// </summary>
    /// <param name="state">取得する状態の種類。</param>
    /// <returns>状態。未実装の種類の場合は null。</returns>
    public BasePlayerState GetPlayerState(PlayerState state)
    {
        switch (state)
        {
            case PlayerState.Idle:
                return _idleState ??= new PlayerIdleState(_context, this, _animator);
            case PlayerState.Attack:
                return _attackState ??= new PlayerAttackState(_context, this, _animator);
            case PlayerState.Move:
                return _moveState ??= new PlayerMoveState(_context, this, _animator, _moveContext,
                    _movement, _rotateContext, _moveApply, _rotateApply);
            default:
                // DamagedとDeadは未実装のため、遷移が握りつぶされたことに気付けるよう警告する。
                Debug.LogWarning($"未実装のプレイヤー状態 {state} への遷移は行われませんでした。");
                return null;
        }
    }
}
