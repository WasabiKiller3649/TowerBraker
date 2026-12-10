using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// MainGameSceneの入力を外部公開する
/// </summary>
public class MainSceneInputReceiver : MonoBehaviour {
    [SerializeField] private InputActionReference _moveInput = default;
    [SerializeField] private InputActionReference _attackInput = default;

    private InputAction _moveAction = default;
    private InputAction _attackAction = default;

    public Vector2 MoveInput => _moveAction.ReadValue<Vector2>();
    public bool WasPressedAttack => _attackAction.WasPressedThisFrame();

    private void OnEnable() {        
        if (TryGetInputAction(_moveInput, out _moveAction)) {
            EnableAction(_moveAction);
        }

        if (TryGetInputAction(_attackInput, out _attackAction)) {
            EnableAction(_attackAction);
        }
    }

    private void OnDisable() {
        DisableAction(_moveAction);
        DisableAction(_attackAction);
    }

    private bool TryGetInputAction(InputActionReference inputActionReference, out InputAction inputAction) {
        inputAction = null;
        if (inputActionReference == null) {
            return false;
        }

        inputAction = inputActionReference.action;
        return inputAction != null;
    }

    private void EnableAction(InputAction action) {
        if (action == null || action.enabled) {
            return;
        }

        action.Enable();
    }

    private void DisableAction(InputAction action) {
        if (action == null || !action.enabled) {
            return;
        }

        action.Disable();
    }
}