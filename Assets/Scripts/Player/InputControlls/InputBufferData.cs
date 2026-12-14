using UnityEngine;

/// <summary>
/// <para>入力ごとのバッファ時間を設定します。</para>
/// </summary>
[CreateAssetMenu(fileName = "InputBufferData", menuName = "ScriptableObjects/InputBufferData")]
public sealed class InputBufferData : ScriptableObject
{
    [SerializeField] private PlayerInput _inputType;
    [SerializeField] private float _bufferTime = 0.2f;

    /// <summary>
    /// <para>対象の入力を取得します。</para>
    /// </summary>
    public PlayerInput InputType => _inputType;

    /// <summary>
    /// <para>入力を有効として扱う時間（秒）を取得します。</para>
    /// </summary>
    public float BufferTime => _bufferTime;
}
