using VContainer;
using VContainer.Unity;

public class MainGameSceneLifeTimeScope : LifetimeScope {
    protected override void Configure(IContainerBuilder builder) {
        builder.Register<PlayerExperience>(Lifetime.Singleton);
    }
}
