using UnityEngine;

public class EnemyContext {
    private readonly MoveContext _moveContext = default;
    private readonly IMoveApply _moveApply = default;
    private readonly IMoveApplySetting _moveApplySetting = default;

    public EnemyContext(MoveContext moveContext, IMoveApply moveApply,
        IMoveApplySetting moveApplySetting) {
        _moveContext = moveContext;
        _moveApply = moveApply;
        _moveApplySetting = moveApplySetting;
    }

    public void AddMoveValue(Vector3 value) {
        _moveContext.AddMoveValue(value);
    }


    public void ApplyMove() {
        Vector3 value = _moveContext.ConsumeMoveValue();
        Vector3 nockbackTarget = _moveContext.ConsumeNockbackValue();
        Vector3 nockback = Vector3.Lerp(Vector3.zero, nockbackTarget, _moveApplySetting.MovePolate) * Time.deltaTime;

        _moveContext.AddNockbackValue(nockbackTarget - nockback);
        value += nockback;

        _moveApply.Move(value);
    }
}