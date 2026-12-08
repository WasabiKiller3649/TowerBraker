/// <summary>
/// <para>敵の攻撃に必要なパラメーターを表します。</para>
/// </summary>
public interface IEnemyAttackSettings
{
    /// <summary>
    /// <para>1回の攻撃で与えるダメージを取得します。</para>
    /// </summary>
    int AttackDamage { get; }

    /// <summary>
    /// <para>攻撃間隔（秒）を取得します。</para>
    /// </summary>
    float AttackInterval { get; }
}
