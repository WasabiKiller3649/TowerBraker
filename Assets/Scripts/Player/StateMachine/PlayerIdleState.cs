/// <summary>
/// <para>プレイヤーの待機状態。</para>
/// </summary>
public sealed class PlayerIdleState : BasePlayerState
{
    /// <summary>
    /// <para>この状態に入ったときに呼ばれます。</para>
    /// </summary>
    public override void OnEnter()
    {
        base.OnEnter();
    }

    /// <summary>
    /// <para>この状態の間、更新のたびに呼ばれます。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    public override BaseState OnStateUpdate(float deltaTime)
    {
        return base.OnStateUpdate(deltaTime);
    }

    /// <summary>
    /// <para>この状態から出るときに呼ばれます。</para>
    /// </summary>
    public override void OnExit()
    {
        base.OnExit();
    }
}
