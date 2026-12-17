public class EnemyIdleState : BaseEnemyState {
    private EnemyParams _params = default;
    private readonly TargetFinder _targetFinder = default;

    public EnemyIdleState(EnemyContext context, EnemyStateFactory stateFactory, TargetFinder targetFinder, 
        EnemyParams enemyParams) : base(context, stateFactory) {
        _targetFinder = targetFinder;
        _params = enemyParams;
    }

    protected override BaseEnemyState OnStateUpdate(float deltaTime) {
        if (_targetFinder.IsInRange(_params.TargetFindRange)) {
            return _stateFactory.GetState(EnemyState.Chase);
        }

        return this;
    }
}