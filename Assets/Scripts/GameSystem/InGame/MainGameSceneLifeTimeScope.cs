using VContainer;
using VContainer.Unity;

public class MaingameSceneLifeTimeScope : LifetimeScope {
    protected override void Configure(IContainerBuilder builder) {
        builder.Register<PlayerExperience>(Lifetime.Singleton);
    }
}
