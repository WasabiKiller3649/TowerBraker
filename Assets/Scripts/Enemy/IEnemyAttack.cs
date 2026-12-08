/// <summary>
/// <para>敵の攻撃方法を表します。</para>
/// </summary>
public interface IEnemyAttack
{
    /// <summary>
    /// <para>攻撃までの待ち時間を進めます。</para>
    /// </summary>
    /// <param name="deltaTime">前回更新からの経過時間（秒）。</param>
    void UpdateCooldown(float deltaTime);

    /// <summary>
    /// <para>攻撃可能であれば対象へ攻撃します。</para>
    /// </summary>
    /// <param name="target">攻撃対象。</param>
    /// <returns>攻撃を実行した場合は true、それ以外は false。</returns>
    bool TryAttack(IAttackTarget target);

    /// <summary>
    /// <para>攻撃までの待ち時間を初期化します。</para>
    /// </summary>
    void ResetCooldown();
}
