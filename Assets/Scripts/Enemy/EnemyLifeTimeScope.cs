using UnityEngine;
using VContainer;
using VContainer.Unity;

public class EnemyLifeTimeScope : LifetimeScope {
    [SerializeField] private float _maxHealth = 0.0f;
    [Header("EnemyComponent")]
    [SerializeField] private EnemyHitbox _hitbox = default;

    [Header("UI")]
    [SerializeField] private HealthView _healthView = default;

    protected override void Configure(IContainerBuilder builder) {
        // Component
        builder.RegisterComponent(_hitbox);
        builder.RegisterComponent(_healthView)
            .As<IHealthView>();

        HealthContainer healthContainer = new HealthContainer(_maxHealth);

        // PureC#
        builder.Register<EnemyHealthPresenter>(Lifetime.Scoped);
        //builder.RegisterInstance(healthContainer);
        builder.RegisterInstance(healthContainer)
            .As<IHealthModel>();
    }
}