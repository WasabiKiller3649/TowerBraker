using UnityEngine;

/// <summary>
/// <para>シーンに依存しないプレイヤーのパラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public sealed class PlayerParams : ScriptableObject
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

    /// <summary>
    /// <para>移動速度を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float MoveSpeed => SanitizeNonNegative(_moveSpeed);

    /// <summary>
    /// <para>回転の補間係数を取得します。0から1の範囲に補正します。</para>
    /// </summary>
    public float RotateDamp => Mathf.Clamp01(SanitizeNonNegative(_rotateDamp));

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
