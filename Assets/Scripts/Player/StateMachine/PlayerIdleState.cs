/// <summary>
/// <para>プレイヤーの待機状態です。</para>
/// </summary>
public sealed class PlayerIdleState : BasePlayerState
{
    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    public PlayerIdleState(PlayerContext context, PlayerStateFactory stateFactory)
        : base(context, stateFactory)
    {
    }

    /// <summary>
    /// <para>コンボ段階を最初の段階に戻します。</para>
    /// </summary>
    public override void OnEnter()
    {
        _context.ResetAttackType();
    }

    /// <summary>
    /// <para>移動入力があれば移動状態へ、攻撃入力があれば攻撃状態へ、
    /// 回避入力があれば回避状態へ遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        if (_context.ShouldMove)
        {
            return _stateFactory.GetPlayerState(PlayerState.Move);
        }

        if (_context.ShouldAttack)
        {
            return _stateFactory.GetPlayerState(PlayerState.Attack);
        }

        if (_context.ShouldDodge)
        {
            return _stateFactory.GetPlayerState(PlayerState.Dodge);
        }

        return this;
    }
}
