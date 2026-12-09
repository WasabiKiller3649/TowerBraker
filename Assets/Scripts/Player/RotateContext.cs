using UnityEngine;

public class RotateContext {
    private Quaternion _rotation = Quaternion.identity;

    public void AddRotation(Quaternion rotate) {
        _rotation *= rotate;
    }

    public Quaternion ConsumeRotation() {
        Quaternion rotation = _rotation;
        _rotation = Quaternion.identity;

        return rotation;
    }
}