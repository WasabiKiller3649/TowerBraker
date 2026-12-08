/// <summary>
/// <para>ダメージを受けることができる対象を表します。</para>
/// </summary>
public interface IDamageable
{
    /// <summary>
    /// <para>生存しているかどうかを取得します。</para>
    /// </summary>
    bool IsAlive { get; }

    /// <summary>
    /// <para>ダメージを受けます。</para>
    /// </summary>
    /// <param name="damage">受けるダメージ量。0以上である必要があります。</param>
    void TakeDamage(int damage);
}
