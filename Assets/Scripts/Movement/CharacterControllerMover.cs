using UnityEngine;
using VContainer;

/// <summary>
/// CharacterControllerコンポーネントによる移動を行う
/// </summary>
public class CharacterControllerMover : IMoveApply , IVelocityProvider {
    private readonly CharacterController _characterController = default;

    public Vector3 Velocity {
        get { return _characterController.velocity; }
    }

    public CharacterControllerMover(CharacterController characterController) {
        _characterController = characterController;
    }

    public void Move(Vector3 moveValue) {
        _characterController.Move(moveValue);
    }
}