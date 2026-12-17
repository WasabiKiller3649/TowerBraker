using UnityEngine;

public class MoveContext {
    private Vector3 _moveValue = default;
    private Vector3 _nockbackValue = default;

    /// <summary>
    /// 通常移動の移動量を加算する
    /// </summary>
    /// <param name="value"></param>
    public void AddMoveValue(Vector3 value) {
        _moveValue += value;
    }

    /// <summary>
    /// ノックバックの移動量を加算する
    /// </summary>
    /// <param name="value"></param>
    public void AddNockbackValue(Vector3 value) {
        _nockbackValue += value;
    }

    /// <summary>
    /// 通常の移動量を取得する
    /// </summary>
    /// <returns></returns>
    public Vector3 ConsumeMoveValue() {
        Vector3 moveValue = _moveValue;
        _moveValue = default;

        return moveValue;
    }

    public Vector3 ConsumeNockbackValue() {
        Vector3 value = _nockbackValue;
        _nockbackValue = default;

        return value;
    }
}