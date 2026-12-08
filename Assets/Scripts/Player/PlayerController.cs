using UnityEngine;

/// <summary>
/// <para>プレイヤーのパラメーターと入力を参照してプレイヤーを制御します。</para>
/// <para>移動処理は未実装で、現時点では参照の保持のみを行います。</para>
/// </summary>
public class PlayerController : MonoBehaviour
{
    [SerializeField]
    [Tooltip("プレイヤーのパラメーター")]
    private PlayerParams _params;

    [SerializeField]
    [Tooltip("移動入力を読み取るコンポーネント")]
    private PlayerInputReader _inputReader;

    private MoveValueAccumulator _moveValueAccumulator;

    /// <summary>
    /// <para>初期化します。現時点では処理を行わず、自身を返します。</para>
    /// </summary>
    /// <returns>自身。</returns>
    public PlayerController Initialize()
    {
        return this;
    }
}
