using UnityEngine;
using VContainer;

public class CameraReleationalDirection {
    private readonly Transform _cameraTransform = default;

    [Inject]
    public CameraReleationalDirection([Key(PlayerKey.CameraTransform)] Transform cameraTransform) {
        _cameraTransform = cameraTransform;
    }

    public Vector3 GetCameraReleationalDirection(Vector3 direction) {
        Vector3 right = _cameraTransform.right;
        Vector3 forward = _cameraTransform.forward;

        right.y = 0.0f;
        forward.y = 0.0f;

        Vector3 cameraDirection = direction.x * right + direction.z * forward;
        cameraDirection.y = direction.y;

        return cameraDirection.normalized;
    }
}