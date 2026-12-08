using VContainer.Unity;
using UnityEngine;
using VContainer;

public class TestLifeTimeScope : LifetimeScope {
    [SerializeField] private Tester tester = default;
    [SerializeField] private PlayerInputReader inputReader = default;

    protected override void Configure(IContainerBuilder builder) {
        base.Configure(builder);

        builder.RegisterInstance<ITestExcute>(new DebugLogTest());
        builder.RegisterInstance(inputReader);

    }

    protected override void Awake() {
        base.Awake();
        IObjectResolver objectResolver = Container;

        objectResolver.InjectGameObject(tester.gameObject);
    }
}