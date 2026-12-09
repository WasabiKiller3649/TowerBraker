using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// <para>メインシーンの移動入力を読み取ります。</para>
/// </summary>
public sealed class MainSceneInputReceiver : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveInput;

    private InputAction _moveAction;
    private bool _isMoveActionEnabledByThis;

    /// <summary>
    /// <para>現在の移動入力を取得します。未設定・無効時はゼロです。</para>
    /// </summary>
    public Vector2 MoveInput => _moveAction != null && _moveAction.enabled
        ? _moveAction.ReadValue<Vector2>()
        : Vector2.zero;

    /// <summary>
    /// <para>移動入力のアクションを有効化します。</para>
    /// </summary>
    private void OnEnable()
    {
        if (_moveInput == null || _moveInput.action == null)
        {
            _moveAction = null;
            _isMoveActionEnabledByThis = false;
            Debug.LogError("移動入力のアクションが設定されていません。", this);
            return;
        }

        _moveAction = _moveInput.action;
        _isMoveActionEnabledByThis = !_moveAction.enabled;
        _moveAction.Enable();
    }

    /// <summary>
    /// <para>自身が有効化した移動入力のアクションを無効化します。</para>
    /// </summary>
    private void OnDisable()
    {
        if (_moveAction != null && _isMoveActionEnabledByThis)
        {
            _moveAction.Disable();
        }

        _moveAction = null;
        _isMoveActionEnabledByThis = false;
    }
}
