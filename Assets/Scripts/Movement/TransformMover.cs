using UnityEngine;

public class TransformMover : IMoveApply{
    private readonly Transform _transform = default;

    public TransformMover(Transform transform) {
        _transform = transform;
    }

    public void Move(Vector3 moveValue) {
        _transform.position += moveValue;
    }
}