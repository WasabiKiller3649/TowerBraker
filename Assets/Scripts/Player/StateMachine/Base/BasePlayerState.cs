/// <summary>
/// <para>プレイヤーの状態を表すクラスの基底クラス。</para>
/// </summary>
public abstract class BasePlayerState : BaseState
{
    /// <summary>
    /// <para>この状態の間、更新のたびに呼ばれます。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    public override BaseState OnStateUpdate(float deltaTime)
    {
        return base.OnStateUpdate(deltaTime);
    }
}
