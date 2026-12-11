using UnityEngine;

[CreateAssetMenu(fileName = "InputBufferData", menuName = "ScriptableObjects/InputBufferData")]
public class InputBufferData : ScriptableObject {
    [SerializeField] private PlayerInput _inputType = default;
    [SerializeField] private float _bufferTime = 0.2f; // バッファ時間（秒）

    public PlayerInput InputType => _inputType;
    public float BufferTime => _bufferTime;
}