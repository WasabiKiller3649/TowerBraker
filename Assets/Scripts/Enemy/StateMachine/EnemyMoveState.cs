using UnityEngine;

public class EnemyMoveState : BaseEnemyState {
    private readonly EnemyMovement _movement = default;

    public EnemyMoveState(EnemyContext context, EnemyMovement movement)
        : base(context) {
        _movement = movement;
    }

    protected override BaseEnemyState OnStateUpdate(float deltaTime) {
        Vector3 moveValue = _movement.GetMoveValue(deltaTime);
        _context.AddMoveValue(moveValue);

        return this;
    }
}