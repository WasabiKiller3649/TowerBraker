using UnityEngine;
using UnityEngine.InputSystem;

public class MainSceneInputReceiver : MonoBehaviour {
    [SerializeField] private InputActionReference _moveInput = default;
    [SerializeField] private InputActionReference _attackInput = default;

    private InputAction _moveAction = default;
    private InputAction _attackAction = default;

    public Vector2 MoveInput => _moveAction.ReadValue<Vector2>();
    public bool WasPressedAttack => _attackAction.WasPressedThisFrame();

    private void OnEnable() {
        _moveAction = _moveInput.action;
        _attackAction = _attackInput.action;
        _moveAction.Enable();
        _attackAction.Enable();
    }

    private void OnDisable() {
        _moveAction.Disable();
        _attackAction.Disable();
    }
}