using LitMotion;
using UnityEngine;
using VContainer;
using VContainer.Unity;

public class EnemyLifeTimeScope : LifetimeScope {
    [SerializeField] private float _maxHealth = 0.0f;
    [Header("EnemyComponent")]
    [SerializeField] private EnemyHitbox _hitbox = default;
    [SerializeField] private CharacterController _characterController = default;
    [SerializeField] private Transform _enemyTransform = default;
    [SerializeField] private EnemyAttackCaster _attackCaster = default;
    [SerializeField] private EnemyAnimator _animator = default;

    [Header("Reference")]
    [SerializeField] private EnemyParams _params = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private LayerMasksSettings _layerMasksSettings = default;
    [SerializeField] private EnemyAttackData[] _attackDatas = default;

    [Header("View")]
    [SerializeField] private SerializableMotionSettings<Vector3, NoOptions> _shakeSettings = default;

    [Header("UI")]
    [SerializeField] private Transform _viewTransform = default;
    [SerializeField] private HealthView _healthView = default;

    protected override void Configure(IContainerBuilder builder) {
        // Component
        builder.RegisterComponent(_hitbox);
        builder.RegisterComponent(_characterController);
        builder.RegisterComponent(_attackCaster);
        builder.RegisterComponent(_animator);
        builder.RegisterComponent(_healthView)
            .As<IHealthView>();
        builder.RegisterComponent(_enemyTransform)
            .Keyed("EnemyTransform");
        builder.RegisterComponent(_playerTransform)
            .Keyed("PlayerTransform");
        builder.RegisterComponent(_viewTransform)
            .Keyed("ViewTransform");

        // ScriptableObject
        builder.RegisterInstance(_params)
            .As<IMoveApplySetting>();
        builder.RegisterInstance(_layerMasksSettings);
        builder.RegisterInstance(_attackDatas);

        HealthContainer healthContainer = new HealthContainer(_maxHealth);

        // PureC#
        builder.Register<EnemyHealthPresenter>(Lifetime.Scoped);
        builder.Register<EnemyContext>(Lifetime.Scoped);
        builder.Register<EnemyStateMachine>(Lifetime.Scoped);
        builder.Register<EnemyMovement>(Lifetime.Scoped);
        builder.Register<CharacterControllerMover>(Lifetime.Scoped)
            .As<IMoveApply, IVelocityProvider>();
        builder.Register<MoveContext>(Lifetime.Scoped);
        builder.RegisterInstance(healthContainer)
            .As<IHealthModel>();
        builder.RegisterInstance(_shakeSettings);
        builder.Register<ViewTransformShaker>(Lifetime.Scoped);
        builder.Register<EnemyMoveState>(Lifetime.Scoped)
            .As<BaseEnemyState>();
        builder.Register<EnemyStateFactory>(Lifetime.Scoped);
        builder.Register<TargetFinder>(Lifetime.Scoped);
        builder.Register<EnemyCombat>(Lifetime.Scoped);
    }
}