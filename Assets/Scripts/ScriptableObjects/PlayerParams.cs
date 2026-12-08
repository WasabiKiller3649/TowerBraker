using UnityEngine;

/// <summary>
/// <para>シーンに依存しないプレイヤーのパラメーターを保持します。</para>
/// <para>アセットを作成し、プレイヤー制御コンポーネントから参照します。</para>
/// </summary>
[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/Player Params")]
public class PlayerParams : ScriptableObject
{
    [SerializeField]
    [Min(0f)]
    [Tooltip("移動速度（ワールド単位/秒）")]
    private float _moveSpeed;

    /// <summary>
    /// <para>移動速度を取得します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    public float MoveSpeed => SanitizeNonNegative(_moveSpeed);

    private static float SanitizeNonNegative(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0f;
        }

        return Mathf.Max(0f, value);
    }
}
