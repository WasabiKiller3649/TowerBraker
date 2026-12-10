/// <summary>
/// <para>プレイヤーの攻撃状態です。</para>
/// </summary>
public sealed class PlayerAttackState : BasePlayerState
{
    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="playerAnimator">アニメーションの制御。</param>
    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator)
        : base(context, stateFactory, playerAnimator)
    {
    }

    /// <summary>
    /// <para>攻撃を開始します。</para>
    /// </summary>
    public override void OnEnter()
    {
        _context.Attack();
    }

    /// <summary>
    /// <para>攻撃クールタイムを進め、終了したら待機状態へ遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        if (!_context.IsAttacked)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        _context.UpdateAttackCool(deltaTime);

        return this;
    }
}
