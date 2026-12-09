using UnityEngine;

public class TransformRotater : IRotateApply {
    private readonly Transform _transform = default;

    public TransformRotater(Transform transform) {
        _transform = transform;
    }

    public void ApplyRotation(Quaternion rotate) {
        Debug.Log(rotate);

        if(rotate == Quaternion.identity) {
            return;
        }

        _transform.rotation = rotate;
    }
}