using UnityEngine;

/// <summary>
/// <para>コンボ段階ごとの攻撃パラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerAttackData", menuName = "ScriptableObjects/PlayerAttackData", order = 1)]
public sealed class PlayerAttackData : ScriptableObject
{
    [SerializeField] private PlayerAttack _attackType = PlayerAttack.Attack1;

    [Header("Shape")]
    [SerializeField] [Min(0.0f)] private float _attackCastRadius;
    [SerializeField] [Min(0.0f)] private float _attackCastDistance;
    [SerializeField] [Min(0.0f)] private float _attackCoolTime;

    [Header("Damage")]
    [SerializeField] [Min(0.0f)] private float _attackDamage;

    [Header("Times")]
    [SerializeField] [Min(0.0f)] [Tooltip("攻撃後の硬直時間の最低限の値。")]
    private float _stiffeningTime;

    [SerializeField] [Min(0.0f)] [Tooltip("硬直後、再び攻撃が可能になる時間")]
    private float _attackInputReceptionTime;

    [SerializeField] [Min(0.0f)] [Tooltip("硬直後、移動が可能になる時間")]
    private float _moveInputReceptionTime;

    [SerializeField] [Min(0.0f)] [Tooltip("AttackStateが終わる時間")]
    private float _stateEndTime;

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
    /// <para>攻撃後の硬直時間（秒）を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float StiffeningTime => SanitizeNonNegative(_stiffeningTime);

    /// <summary>
    /// <para>攻撃開始から再び攻撃入力を受け付けるまでの時間（秒）を取得します。</para>
    /// <para>硬直時間に、硬直後の攻撃入力受付時間を加えた値です。</para>
    /// </summary>
    public float AttackInputReceptionTime => SanitizeNonNegative(_attackInputReceptionTime) + StiffeningTime;

    /// <summary>
    /// <para>攻撃開始から移動入力を受け付けるまでの時間（秒）を取得します。</para>
    /// <para>硬直時間に、硬直後の移動入力受付時間を加えた値です。</para>
    /// </summary>
    public float MoveInputReceptionTime => SanitizeNonNegative(_moveInputReceptionTime) + StiffeningTime;

    /// <summary>
    /// <para>AttackStateが終わる時間（秒）を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float StateEndTime => SanitizeNonNegative(_stateEndTime);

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
