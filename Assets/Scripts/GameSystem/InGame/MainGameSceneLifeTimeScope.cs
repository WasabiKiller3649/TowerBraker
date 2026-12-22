using UnityEngine;
using VContainer;
using VContainer.Unity;

public class MainGameSceneLifeTimeScope : LifetimeScope {
    [SerializeField] private PlayerExperienceDisplay _experienceDisplay = default;

    protected override void Configure(IContainerBuilder builder) {
        if (_experienceDisplay != null) {
            builder.RegisterComponent(_experienceDisplay);
            builder.Register<PlayerExperiencePresenter>(Lifetime.Singleton);
        } else {
            builder.RegisterInstance(new PlayerExperiencePresenter(null));
        }

        builder.Register<PlayerExperience>(Lifetime.Singleton);
        builder.Register<LevelUpCountHoldQueue>(Lifetime.Singleton);
        builder.Register<LevelUpController>(Lifetime.Singleton);

        builder.RegisterEntryPoint<LevelUpController>(Lifetime.Singleton);
    }
}
