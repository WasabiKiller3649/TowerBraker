using UnityEngine;

public class RotateContext {
    private Quaternion _rotation = default;

    public void AddRotation(Quaternion rotate) {
        _rotation *= rotate;
    }

    public Quaternion ConsumeRotation() {
        Quaternion rotation = _rotation;
        _rotation = default;

        return rotation;
    }
}