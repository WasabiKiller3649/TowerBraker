using UnityEngine;

public class EnemyMoveState : BaseEnemyState {
    private readonly EnemyMovement _movement = default;

    public EnemyMoveState(EnemyContext context, EnemyStateFactory stateFactory, EnemyMovement movement)
        : base(context, stateFactory) {
        _movement = movement;
    }

    protected override BaseEnemyState OnStateUpdate(float deltaTime) {
        Vector3 moveValue = _movement.GetMoveValue(deltaTime);
        _context.AddMoveValue(moveValue);

        if(_context.CanStartAttack()) {
            return _stateFactory.GetState(EnemyState.Attack);
        }

        return this;
    }
}