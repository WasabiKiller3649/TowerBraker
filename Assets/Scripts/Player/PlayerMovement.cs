using UnityEngine;

public class PlayerMovemet {
    private MainSceneInputReceiver _inputReceiver = default;
    private CameraReleationalDirection _cameraDirection = default;
    private PlayerParams _params = default;

    public PlayerMovemet(MainSceneInputReceiver inputReceiver, 
        CameraReleationalDirection cameraReleational, 
        PlayerParams playerParams) {
        _inputReceiver = inputReceiver;
        _cameraDirection = cameraReleational;
        _params = playerParams;
    }

    /// <summary>
    /// フレームごとの移動量を取得する
    /// </summary>
    /// <param name="deltaTime"></param>
    /// <returns></returns>
    public Vector3 GetMoveValue(float deltaTime) {
        Vector2 moveInput = _inputReceiver.MoveInput;
        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        Vector3 moveValue = moveDirection * _params.MoveSpeed * deltaTime;

        return moveValue;
    }

    public Quaternion GetRotation(float deltaTime, Quaternion currentRotate) {
        Vector2 moveInput = _inputReceiver.MoveInput;

        if (moveInput == Vector2.zero) {
            return Quaternion.identity;
        }

        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        Quaternion rotation = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
        rotation = Quaternion.Slerp(currentRotate, rotation, _params.RotateDamp);

        return rotation;
    }

    public Vector2 GetVelocityRatio(Vector3 velocity, in Transform transform) {
        Vector3 local = transform.InverseTransformDirection(velocity / _params.MoveSpeed);
        Vector2 ratio = new Vector2(local.x, local.z);

        return ratio;
    }
}