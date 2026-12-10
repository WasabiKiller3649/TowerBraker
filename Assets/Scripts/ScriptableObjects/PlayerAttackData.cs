using UnityEngine;

/// <summary>
/// <para>コンボ段階ごとの攻撃パラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerAttackData", menuName = "ScriptableObjects/PlayerAttackData", order = 1)]
public sealed class PlayerAttackData : ScriptableObject
{
    [SerializeField] private PlayerAttack _attackType;
    [SerializeField] [Min(0.0f)] private float _attackDamage;
    [SerializeField] [Min(0.0f)] private float _attackCastRadius;
    [SerializeField] [Min(0.0f)] private float _attackCastDistance;
    [SerializeField] [Min(0.0f)] private float _attackCoolTime;

    /// <summary>
    /// <para>対応するコンボ段階を取得します。</para>
    /// </summary>
    public PlayerAttack AttackType => _attackType;

    /// <summary>
    /// <para>攻撃力を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float AttackDamage => SanitizeNonNegative(_attackDamage);

    /// <summary>
    /// <para>攻撃判定の半径を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float AttackCastRadius => SanitizeNonNegative(_attackCastRadius);

    /// <summary>
    /// <para>攻撃判定の距離を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float AttackCastDistance => SanitizeNonNegative(_attackCastDistance);

    /// <summary>
    /// <para>攻撃後のクールタイム（秒）を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float AttackCoolTime => SanitizeNonNegative(_attackCoolTime);

    /// <summary>
    /// <para>負の値、NaN、無限大を0に補正します。</para>
    /// </summary>
    /// <param name="value">補正する値。</param>
    /// <returns>0以上の有限値。</returns>
    private static float SanitizeNonNegative(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0.0f;
        }

        return Mathf.Max(0.0f, value);
    }
}
