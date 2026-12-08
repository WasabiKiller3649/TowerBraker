using UnityEngine;
using UnityEngine.InputSystem;

public class MainSceneInputReceiver : MonoBehaviour {
    [SerializeField] private InputActionReference _moveInput = default;

    private InputAction _moveAction = default;

    public Vector2 MoveInput => _moveAction.ReadValue<Vector2>();

    private void OnEnable() {
        _moveAction = _moveInput.action;
        _moveAction.Enable();
    }

    private void OnDisable() {
        _moveAction.Disable();
    }
}