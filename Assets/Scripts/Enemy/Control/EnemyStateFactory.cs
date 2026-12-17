using VContainer;

public class EnemyStateFactory {
    private readonly IObjectResolver _objectResolver = default;

    public BaseEnemyState GetState(EnemyState state) {
        switch (state) {
            case EnemyState.Idle:
                return _objectResolver.Resolve<EnemyIdleState>();
            case EnemyState.Chase:
                return _objectResolver.Resolve<EnemyMoveState>();
            default:
                return null;
        }
    }
}