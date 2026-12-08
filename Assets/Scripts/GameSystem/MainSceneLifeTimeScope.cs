using VContainer;
using VContainer.Unity;
using UnityEngine;

public class MainSceneLifeTimeScope : LifetimeScope {
    [Header("Player")]
    [SerializeField] private PlayerInputReader _inputReader = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private Transform _cameraTransform = default;
    protected override void Configure(IContainerBuilder builder) {
        builder.RegisterInstance<IPlayerMoveInput>(_inputReader);

        CameraReleationalDirection cameraReleational = 
            new CameraReleationalDirection(_cameraTransform);

        builder.RegisterInstance(cameraReleational);

    }
}