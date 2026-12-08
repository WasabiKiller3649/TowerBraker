using UnityEngine;
using VContainer;

public class ApplyTransformReleationalCamera : IMoveTarget {
    private readonly Transform _applyTarget = default;

    private readonly CameraReleationalDirection _cameraReleationalDirection = default;

    [Inject]
    public ApplyTransformReleationalCamera(Transform applyTarget,
        CameraReleationalDirection cameraReleational) {
        _applyTarget = applyTarget;
        _cameraReleationalDirection = cameraReleational;
    }


    public void Move(Vector3 moveValue) {
        moveValue = _cameraReleationalDirection.GetCameraReleationalDirection(
            moveValue.normalized);

        _applyTarget.position += moveValue;
    }
}