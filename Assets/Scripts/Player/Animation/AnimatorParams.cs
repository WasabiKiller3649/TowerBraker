using UnityEngine;

/// <summary>
/// <para>シーンに依存しないアニメーションのパラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "AnimatorParams", menuName = "Game/AnimatorParams")]
public sealed class AnimatorParams : ScriptableObject
{
    [SerializeField] private string _horizontalSpeedName = string.Empty;
    [SerializeField] private string _horizontalSpeedZName = string.Empty;

    [SerializeField]
    [Range(0.0f, 1.0f)]
    private float _damping = 0.0f;

    /// <summary>
    /// <para>左右方向の速度パラメーター名を取得します。</para>
    /// </summary>
    public string HorizontalXName => _horizontalSpeedName ?? string.Empty;

    /// <summary>
    /// <para>前後方向の速度パラメーター名を取得します。</para>
    /// </summary>
    public string HorizontalZName => _horizontalSpeedZName ?? string.Empty;

    /// <summary>
    /// <para>パラメーターの補間係数を取得します。0から1の範囲に補正します。</para>
    /// </summary>
    public float Damping => Mathf.Clamp01(float.IsNaN(_damping) || float.IsInfinity(_damping) ? 0.0f : _damping);
}
