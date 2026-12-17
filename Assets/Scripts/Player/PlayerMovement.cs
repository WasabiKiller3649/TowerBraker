using LitMotion;
using UnityEngine;

public class PlayerMovement {
    private MainSceneInputReceiver _inputReceiver = default;
    private CameraReleationalDirection _cameraDirection = default;
    private PlayerParams _params = default;

    public PlayerMovement(MainSceneInputReceiver inputReceiver, 
        CameraReleationalDirection cameraReleational, 
        PlayerParams playerParams) {
        _inputReceiver = inputReceiver;
        _cameraDirection = cameraReleational;
        _params = playerParams;
    }

    /// <summary>
    /// フレームごとの移動量を取得する
    /// </summary>
    /// <returns></returns>
    public Vector3 GetMoveValue(float deltaTime) {
        Vector3 moveDirection = GetMoveDirection();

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

    /// <summary>
    /// 移動方向・回避方向を取得する
    /// </summary>
    /// <returns></returns>
    public Vector3 GetMoveDirection() {
        Vector2 moveInput = _inputReceiver.MoveInput;
        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        return moveDirection;
    }

    /// <summary>
    /// 回避の移動量を取得する
    /// </summary>
    /// <returns></returns>
    public Vector3 GetDodgeMoveValue(float elapsedTime, Vector3 direction, out bool isDodgeEnd) {
        isDodgeEnd = false;

        float normalizedElapsedTime = elapsedTime / _params.DodgeTime;

        if (normalizedElapsedTime > 1.0f) {
            isDodgeEnd = true;
            return Vector3.zero;
        }

        float easedTime = EaseUtility.Evaluate(normalizedElapsedTime, _params.DodgeEase);

        Vector3 moveValue = direction * easedTime * Time.deltaTime * _params.DodgeMoveDistance;

        return moveValue;
    }
}