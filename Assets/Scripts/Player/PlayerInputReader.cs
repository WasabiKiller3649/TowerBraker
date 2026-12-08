using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// <para>キーボードとコントローラーからプレイヤーの移動入力を読み取ります。</para>
/// <para>移動そのものは担当せず、現在の値と変化の通知だけを提供します。</para>
/// <para>InspectorでMoveアクションが設定されている場合はそれを使用し、未設定の場合はWASD・矢印キー・左スティックの入力を自身で作成します。</para>
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerInputReader : MonoBehaviour, IPlayerMoveInput
{
    #region Fields

    [SerializeField]
    [Tooltip("移動入力のMoveアクション。未設定の場合はWASD・矢印キー・左スティックを使用します")]
    private InputActionReference _moveActionReference;

    private InputAction _moveAction;
    private Vector2 _moveInput = Vector2.zero;
    private bool _isOwnMoveAction;
    private bool _hasEnabledMoveAction;

    #endregion

    #region Events

    /// <summary>
    /// <para>移動入力が変化したときに通知します。引数は変化後の移動入力です。</para>
    /// </summary>
    public event Action<Vector2> MoveInputChanged = delegate { };

    #endregion

    #region Properties

    /// <summary>
    /// <para>現在の移動入力を取得します。Xが左右、Yが前後に対応します。</para>
    /// </summary>
    public Vector2 MoveInput => _moveInput;

    #endregion

    #region Unity Events

    private void Awake()
    {
        _moveAction = ResolveMoveAction();
    }

    private void OnEnable()
    {
        if (_moveAction == null)
        {
            return;
        }

        _moveAction.performed += HandleMoveActionChanged;
        _moveAction.canceled += HandleMoveActionChanged;

        if (!_moveAction.enabled)
        {
            _moveAction.Enable();
            _hasEnabledMoveAction = true;
        }

        SetMoveInput(_moveAction.ReadValue<Vector2>());
    }

    private void OnDisable()
    {
        if (_moveAction == null)
        {
            return;
        }

        _moveAction.performed -= HandleMoveActionChanged;
        _moveAction.canceled -= HandleMoveActionChanged;

        if (_isOwnMoveAction || _hasEnabledMoveAction)
        {
            _moveAction.Disable();
        }

        _hasEnabledMoveAction = false;
        SetMoveInput(Vector2.zero);
    }

    private void OnDestroy()
    {
        if (_isOwnMoveAction && _moveAction != null)
        {
            _moveAction.Dispose();
        }
    }

    #endregion

    #region Private Methods

    private InputAction ResolveMoveAction()
    {
        if (_moveActionReference != null)
        {
            if (_moveActionReference.action != null)
            {
                return _moveActionReference.action;
            }

            Debug.LogError("Moveアクションの参照が不正なため、既定の移動入力を使用します。", this);
        }

        _isOwnMoveAction = true;
        return CreateMoveAction();
    }

    private static InputAction CreateMoveAction()
    {
        InputAction moveAction = new InputAction(
            "Move",
            InputActionType.Value,
            expectedControlType: "Vector2");

        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Up", "<Keyboard>/upArrow")
            .With("Down", "<Keyboard>/s")
            .With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/a")
            .With("Left", "<Keyboard>/leftArrow")
            .With("Right", "<Keyboard>/d")
            .With("Right", "<Keyboard>/rightArrow");
        moveAction.AddBinding("<Gamepad>/leftStick");

        return moveAction;
    }

    private void HandleMoveActionChanged(InputAction.CallbackContext context)
    {
        SetMoveInput(context.ReadValue<Vector2>());
    }

    private void SetMoveInput(Vector2 moveInput)
    {
        if (_moveInput == moveInput)
        {
            return;
        }

        _moveInput = moveInput;
        MoveInputChanged.Invoke(_moveInput);
    }

    #endregion
}
