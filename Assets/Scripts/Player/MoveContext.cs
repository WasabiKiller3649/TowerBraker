using UnityEngine;

public class MoveContext {
    private Vector3 _moveValue = default;

    public void AddMoveValue(Vector3 value) {
        _moveValue += value;
    }

    public Vector3 ConsumeMoveValue() {
        Vector3 moveValue = _moveValue;
        _moveValue = default;

        return moveValue;
    }
}