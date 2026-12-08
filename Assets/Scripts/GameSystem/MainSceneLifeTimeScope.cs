using VContainer;
using VContainer.Unity;
using UnityEngine;

public class MainSceneLifeTimeScope : LifetimeScope {
    [SerializeField] private PlayerInputReader _inputReader = default;
    protected override void Configure(IContainerBuilder builder) {
        builder.RegisterInstance<IPlayerMoveInput>(_inputReader);
    }
}