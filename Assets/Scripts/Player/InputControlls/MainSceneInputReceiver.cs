using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// <para>メインシーンの移動入力、攻撃入力、回避入力を読み取ります。</para>
/// </summary>
public sealed class MainSceneInputReceiver : MonoBehaviour
{
    [SerializeField] private InputActionReference _moveInput;
    [SerializeField] private InputActionReference _attackInput;
    [SerializeField] private InputActionReference _dodgeInput;

    private InputAction _moveAction;
    private InputAction _attackAction;
    private InputAction _dodgeAction;
    private bool _isMoveActionEnabledByThis;
    private bool _isAttackActionEnabledByThis;
    private bool _isDodgeActionEnabledByThis;

    /// <summary>
    /// <para>現在の移動入力を取得します。未設定・無効時はゼロです。</para>
    /// </summary>
    public Vector2 MoveInput => _moveAction != null && _moveAction.enabled
        ? _moveAction.ReadValue<Vector2>()
        : Vector2.zero;

    /// <summary>
    /// <para>このフレームに攻撃入力が押されたかどうかを取得します。未設定・無効時はfalseです。</para>
    /// </summary>
    public bool WasPressedAttack => _attackAction != null && _attackAction.enabled
        && _attackAction.WasPressedThisFrame();

    /// <summary>
    /// <para>このフレームに回避入力が押されたかどうかを取得します。未設定・無効時はfalseです。</para>
    /// </summary>
    public bool WasPressedDodge => _dodgeAction != null && _dodgeAction.enabled
        && _dodgeAction.WasPressedThisFrame();

    /// <summary>
    /// <para>移動入力、攻撃入力、回避入力のアクションを有効化します。</para>
    /// </summary>
    private void OnEnable()
    {
        _isMoveActionEnabledByThis = TryEnableAction(_moveInput, "移動入力", out _moveAction);
        _isAttackActionEnabledByThis = TryEnableAction(_attackInput, "攻撃入力", out _attackAction);
        _isDodgeActionEnabledByThis = TryEnableAction(_dodgeInput, "回避入力", out _dodgeAction);

        if (_moveAction != null && _moveAction == _attackAction)
        {
            Debug.LogError("移動入力と攻撃入力に同じアクションが設定されています。", this);
        }
    }

    /// <summary>
    /// <para>自身が有効化した入力アクションを無効化します。</para>
    /// </summary>
    private void OnDisable()
    {
        DisableAction(_moveAction, _isMoveActionEnabledByThis);
        DisableAction(_attackAction, _isAttackActionEnabledByThis);
        DisableAction(_dodgeAction, _isDodgeActionEnabledByThis);

        _moveAction = null;
        _attackAction = null;
        _dodgeAction = null;
        _isMoveActionEnabledByThis = false;
        _isAttackActionEnabledByThis = false;
        _isDodgeActionEnabledByThis = false;
    }

    /// <summary>
    /// <para>入力アクションを解決して有効化します。</para>
    /// </summary>
    /// <param name="input">解決する入力アクション参照。</param>
    /// <param name="inputName">エラーログに表示する入力名。</param>
    /// <param name="action">解決した入力アクション。未設定時はnullです。</param>
    /// <returns>自身が有効化した場合はtrue、未設定の場合や既に有効だった場合はfalse。</returns>
    private bool TryEnableAction(InputActionReference input, string inputName, out InputAction action)
    {
        action = input != null ? input.action : null;

        if (action == null)
        {
            Debug.LogError($"{inputName}のアクションが設定されていません。", this);
            return false;
        }

        bool isEnabledByThis = !action.enabled;
        action.Enable();
        return isEnabledByThis;
    }

    /// <summary>
    /// <para>自身が有効化した入力アクションだけを無効化します。</para>
    /// </summary>
    /// <param name="action">無効化する入力アクション。</param>
    /// <param name="isEnabledByThis">自身が有効化したかどうか。</param>
    private static void DisableAction(InputAction action, bool isEnabledByThis)
    {
        if (action != null && isEnabledByThis)
        {
            action.Disable();
        }
    }
}
