/// <summary>
/// 状態を表すクラスの基底クラス。
/// </summary>
public abstract class BaseState
{
    /// <summary>
    /// この状態に入ったときに呼ばれる。
    /// </summary>
    public virtual void OnEnter()
    {
    }

    /// <summary>
    /// この状態の間、更新のたびに呼ばれる。
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返す。</returns>
    public virtual BaseState OnStateUpdate(float deltaTime)
    {
        return this;
    }

    /// <summary>
    /// この状態から出るときに呼ばれる。
    /// </summary>
    public virtual void OnExit()
    {
    }
}
