using UnityEngine;
using VContainer;

public class EnemyMovement {
    private readonly EnemyParams _params = default;
    private readonly Transform _playerTransform = default;
    private readonly Transform _enemyTransform = default;

    public EnemyMovement(EnemyParams enemyParams, [Key("PlayerTransform")]Transform playerTransform,
        [Key("EnemyTransform")]Transform enemyTransform) {
        _params = enemyParams;
        _playerTransform = playerTransform;
        _enemyTransform = enemyTransform;
    }

    public Vector3 GetMoveDirection() {
        Vector3 direction = _playerTransform.position - _enemyTransform.position;
        direction.y = 0.0f;
        direction.Normalize();
        return direction;
    }

    /// <summary>
    /// 移動方向を渡し、移動量を取得する
    /// </summary>
    /// <param name="direction"></param>
    /// <returns></returns>
    public Vector3 GetMoveValue(float deltaTime) {
        float moveSpeed = _params.MoveSpeed;
        Vector3 direction = GetMoveDirection();

        Vector3 value = direction * moveSpeed * deltaTime;
        return value;
    }

    public Vector2 GetVelocityRatio(Vector3 velocity, in Transform transform) {
        Vector3 local = transform.InverseTransformDirection(velocity / _params.MoveSpeed);
        Vector2 ratio = new Vector2(local.x, local.z);

        return ratio;
    }
}