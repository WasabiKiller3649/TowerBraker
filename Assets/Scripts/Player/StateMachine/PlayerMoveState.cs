using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動状態です。</para>
/// </summary>
public sealed class PlayerMoveState : BasePlayerState
{
    private readonly MoveContext _moveContext;
    private readonly RotateContext _rotateContext;
    private readonly PlayerMovement _movement;
    private readonly IMoveApply _moveApply;
    private readonly IRotateApply _rotateApply;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="playerAnimator">アニメーションの制御。</param>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerMoveState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator, MoveContext moveContext, PlayerMovement movement,
        RotateContext rotateContext, IMoveApply moveApply, IRotateApply rotateApply)
        : base(context, stateFactory, playerAnimator)
    {
        _moveContext = moveContext ?? throw new ArgumentNullException(nameof(moveContext));
        _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        _rotateContext = rotateContext ?? throw new ArgumentNullException(nameof(rotateContext));
        _moveApply = moveApply ?? throw new ArgumentNullException(nameof(moveApply));
        _rotateApply = rotateApply ?? throw new ArgumentNullException(nameof(rotateApply));
    }

    /// <summary>
    /// <para>移動と回転を適用し、攻撃入力があれば攻撃状態へ、移動入力が無ければ待機状態へ遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _context.Rotation));

        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();

        if (!_context.IsAttacked)
        {
            _rotateApply.ApplyRotation(rotation);
            _moveApply.Move(moveValue);
        }

        if (_context.ShouldAttack)
        {
            return _stateFactory.GetPlayerState(PlayerState.Attack);
        }

        if (_context.MoveInput.sqrMagnitude < PlayerConstants.MOVE_INPUT_THRESHOLD)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        return this;
    }
}
