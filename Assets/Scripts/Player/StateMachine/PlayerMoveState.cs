using System;

/// <summary>
/// <para>プレイヤーの移動状態です。</para>
/// </summary>
public sealed class PlayerMoveState : BasePlayerState
{
    private readonly MoveContext _moveContext;
    private readonly RotateContext _rotateContext;
    private readonly PlayerMovement _movement;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerMoveState(PlayerContext context, PlayerStateFactory stateFactory,
        MoveContext moveContext, PlayerMovement movement, RotateContext rotateContext)
        : base(context, stateFactory)
    {
        _moveContext = moveContext ?? throw new ArgumentNullException(nameof(moveContext));
        _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        _rotateContext = rotateContext ?? throw new ArgumentNullException(nameof(rotateContext));
    }

    /// <summary>
    /// <para>移動量と回転を累積し、攻撃入力があれば攻撃状態へ、
    /// 移動入力が無ければ待機状態へ、回避入力があれば回避状態へ遷移します。</para>
    /// <para>累積した移動量と回転の適用は、基底クラスの更新で行われます。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _context.Rotation));

        if (_context.ShouldAttack)
        {
            return _stateFactory.GetPlayerState(PlayerState.Attack);
        }

        if (!_context.ShouldMove)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        if (_context.ShouldDodge)
        {
            return _stateFactory.GetPlayerState(PlayerState.Dodge);
        }

        return this;
    }
}
