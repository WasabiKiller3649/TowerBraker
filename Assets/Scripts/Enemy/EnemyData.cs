using UnityEngine;

/// <summary>
/// <para>シーンに依存しない敵のパラメーターを保持します。</para>
/// <para>敵の種類ごとにアセットを作成し、敵制御コンポーネントから参照します。</para>
/// <para>共有アセットを実行中に変更すると、最大体力を除く値は参照中の敵へ反映されます。</para>
/// </summary>
[CreateAssetMenu(fileName = "EnemyData", menuName = "Game/Enemy Data")]
public sealed class EnemyData : ScriptableObject, IEnemyAttackSettings
{
    #region Constants

    private const float DEFAULT_MOVE_SPEED = 3f;
    private const float DEFAULT_ROTATION_SPEED = 360f;
    private const float DEFAULT_DETECTION_RANGE = 10f;
    private const float DEFAULT_LOSE_TARGET_RANGE = 12f;
    private const float DEFAULT_ATTACK_RANGE = 1.5f;
    private const float DEFAULT_ATTACK_ANGLE = 90f;
    private const float DEFAULT_ATTACK_INTERVAL = 1f;

    #endregion

    #region Fields

    [Header("Health")]
    [SerializeField]
    [Min(1)]
    [Tooltip("最大体力")]
    private int _maxHealth = 10;

    [Header("Movement")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("移動速度（ワールド単位/秒）")]
    private float _moveSpeed = DEFAULT_MOVE_SPEED;

    [SerializeField]
    [Min(0f)]
    [Tooltip("回転速度（度/秒）")]
    private float _rotationSpeed = DEFAULT_ROTATION_SPEED;

    [Header("Detection")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("プレイヤーを発見する3D距離")]
    private float _detectionRange = DEFAULT_DETECTION_RANGE;

    [SerializeField]
    [Min(0f)]
    [Tooltip("発見後にプレイヤーを見失う3D距離。発見距離未満の場合は発見距離として扱います")]
    private float _loseTargetRange = DEFAULT_LOSE_TARGET_RANGE;

    [Header("Attack")]
    [SerializeField]
    [Min(0f)]
    [Tooltip("攻撃が届く3D距離。発見距離を超える場合は発見距離として扱います")]
    private float _attackRange = DEFAULT_ATTACK_RANGE;

    [SerializeField]
    [Range(0f, 180f)]
    [Tooltip("正面を中心とする攻撃可能な水平角度。回転速度が0の場合、背後のプレイヤーは攻撃できません")]
    private float _attackAngle = DEFAULT_ATTACK_ANGLE;

    [SerializeField]
    [Min(0)]
    [Tooltip("1回の攻撃で与えるダメージ")]
    private int _attackDamage = 1;

    [SerializeField]
    [Min(0f)]
    [Tooltip("攻撃間隔（秒）。0の場合は毎フレーム攻撃します")]
    private float _attackInterval = DEFAULT_ATTACK_INTERVAL;

    #endregion

    #region Properties

    /// <summary>
    /// <para>最大体力を取得します。</para>
    /// </summary>
    public int MaxHealth => Mathf.Max(1, _maxHealth);

    /// <summary>
    /// <para>移動速度を取得します。</para>
    /// </summary>
    public float MoveSpeed => SanitizeNonNegative(_moveSpeed, DEFAULT_MOVE_SPEED);

    /// <summary>
    /// <para>回転速度を取得します。</para>
    /// </summary>
    public float RotationSpeed => SanitizeNonNegative(_rotationSpeed, DEFAULT_ROTATION_SPEED);

    /// <summary>
    /// <para>プレイヤーを発見する3D距離を取得します。</para>
    /// </summary>
    public float DetectionRange => SanitizeNonNegative(_detectionRange, DEFAULT_DETECTION_RANGE);

    /// <summary>
    /// <para>発見後にプレイヤーを見失う3D距離を取得します。</para>
    /// </summary>
    public float LoseTargetRange =>
        Mathf.Max(DetectionRange, SanitizeNonNegative(_loseTargetRange, DEFAULT_LOSE_TARGET_RANGE));

    /// <summary>
    /// <para>攻撃が届く3D距離を取得します。</para>
    /// </summary>
    public float AttackRange =>
        Mathf.Min(DetectionRange, SanitizeNonNegative(_attackRange, DEFAULT_ATTACK_RANGE));

    /// <summary>
    /// <para>正面を中心とする攻撃可能な水平角度を取得します。</para>
    /// </summary>
    public float AttackAngle => Mathf.Clamp(
        SanitizeNonNegative(_attackAngle, DEFAULT_ATTACK_ANGLE),
        0f,
        180f);

    /// <summary>
    /// <para>1回の攻撃で与えるダメージを取得します。</para>
    /// </summary>
    public int AttackDamage => Mathf.Max(0, _attackDamage);

    /// <summary>
    /// <para>攻撃間隔を取得します。</para>
    /// </summary>
    public float AttackInterval => SanitizeNonNegative(_attackInterval, DEFAULT_ATTACK_INTERVAL);

    #endregion

    #region Private Methods

    private static float SanitizeNonNegative(float value, float fallbackValue)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return fallbackValue;
        }

        return Mathf.Max(0f, value);
    }

    #endregion
}
