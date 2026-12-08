using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// <para>メインシーンの移動入力を読み取ります。</para>
/// </summary>
public sealed class MainSceneInputReceiver : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveInput = default;

    private InputAction _moveAction = default;

    /// <summary>
    /// <para>現在の移動入力を取得します。未設定・無効時はゼロです。</para>
    /// </summary>
    public Vector2 MoveInput => _moveAction != null && _moveAction.enabled
        ? _moveAction.ReadValue<Vector2>()
        : Vector2.zero;

    private void OnEnable()
    {
        if (_moveInput == null || _moveInput.action == null)
        {
            Debug.LogError("移動入力のアクションが設定されていません。", this);
            return;
        }

        _moveAction = _moveInput.action;
        _moveAction.Enable();
    }

    private void OnDisable()
    {
        if (_moveAction != null)
        {
            _moveAction.Disable();
        }
    }
}
