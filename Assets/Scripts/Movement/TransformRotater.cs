using UnityEngine;

public class TransformRotater : IRotateApply {
    private readonly Transform _transform = default;

    public TransformRotater(Transform transform) {
        _transform = transform;
    }

    public void ApplyRotation(Quaternion rotate) {
        _transform.rotation = rotate;
    }
}