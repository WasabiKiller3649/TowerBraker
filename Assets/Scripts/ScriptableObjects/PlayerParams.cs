using LitMotion;
using UnityEngine;

/// <summary>
/// <para>シーンに依存しないプレイヤーのパラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public sealed class PlayerParams : ScriptableObject, IMoveApplySetting
{
    [Header("Movement")]
    [SerializeField]
    [Min(0.0f)]
    [Tooltip("移動速度（ワールド単位/秒）")]
    private float _moveSpeed = 0.0f;

    [SerializeField]
    [Range(0.0f, 1.0f)]
    [Tooltip("回転の補間係数")]
    private float _rotateDamp = 0.0f;

    [SerializeField]
    [Range(0.0f, 1.0f)]
    [Tooltip("移動量の補間係数")]
    private float _movePolate = 0.0f;

    [Header("Dodge")]
    [SerializeField]
    [Min(0.0f)]
    [Tooltip("回避時間（秒）")]
    private float _dodgeTime = 0.0f;

    [SerializeField]
    [Tooltip("回避移動のイージング")]
    private Ease _dodgeEase = default;

    [SerializeField]
    [Min(0.0f)]
    [Tooltip("回避の移動距離")]
    private float _dodgeMoveDistance = 0.0f;

    [Header("Health")]
    [SerializeField]
    [Min(0.0f)]
    [Tooltip("初期体力")]
    private float _initialHealth = 0.0f;

    /// <summary>
    /// <para>移動速度を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float MoveSpeed => SanitizeNonNegative(_moveSpeed);

    /// <summary>
    /// <para>回転の補間係数を取得します。0から1の範囲に補正します。</para>
    /// </summary>
    public float RotateDamp => Mathf.Clamp01(SanitizeNonNegative(_rotateDamp));

    /// <summary>
    /// <para>回避時間（秒）を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float DodgeTime => SanitizeNonNegative(_dodgeTime);

    /// <summary>
    /// <para>回避移動のイージングを取得します。</para>
    /// </summary>
    public Ease DodgeEase => _dodgeEase;

    /// <summary>
    /// <para>回避の移動距離を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float DodgeMoveDistance => SanitizeNonNegative(_dodgeMoveDistance);

    /// <summary>
    /// <para>初期体力を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float InitialHealth => SanitizeNonNegative(_initialHealth);

    /// <summary>
    /// <para>移動量の補間係数を取得します。0から1の範囲に補正します。</para>
    /// </summary>
    public float MovePolate => Mathf.Clamp01(SanitizeNonNegative(_movePolate));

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
