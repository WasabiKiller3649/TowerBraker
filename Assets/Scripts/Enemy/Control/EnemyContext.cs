using UnityEngine;

public class EnemyContext {
    private readonly MoveContext _moveContext = default;
    private readonly IMoveApply _moveApply = default;

    public EnemyContext(MoveContext moveContext, IMoveApply moveApply) {
        _moveContext = moveContext;
        _moveApply = moveApply;
    }

    public void AddMoveValue(Vector3 value) {
        _moveContext.AddMoveValue(value);
    }

    public void ApplyMove() {
        _moveApply.Move(_moveContext.ConsumeMoveValue());
    }
}