using VContainer;
using VContainer.Unity;
using UnityEngine;

/// <summary>
/// Playerクラスに依存先をVContainerに登録するクラス
/// </summary>
public class PlayerLifeTimeScope : LifetimeScope {
    [SerializeField] private PlayerController _playerController = default;

    [Header("PlayerComponent")]
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;
    [SerializeField] private CharacterController _characterController = default;
    [SerializeField] private PlayerAnimator _playerAnimator = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private PlayerAttackCaster _attackCaster = default;
    [SerializeField] private PlayerAnimationEventReceiver _animationEventReceiver = default;
    [SerializeField] private PlayerHitbox _hitbox = default;

    [Header("Reference")]
    [SerializeField] private PlayerParams _playerParams = default;
    [SerializeField] private AttackStepData _firstAttackComboData = default;    
    [SerializeField] private PlayerAttackData[] _playerAttacks = default;
    [SerializeField] private AttackStepData[] _attackStepDatas = default;
    [SerializeField] private InputBufferData[] _inputBufferDatas = default;
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private LayerMasksSettings _layerMasksSettings = default;

    protected override void Configure(IContainerBuilder builder) {
        // UnityComponent
        builder.RegisterComponent(_inputReceiver);
        builder.RegisterComponent(_characterController);
        builder.RegisterComponent(_playerAnimator);
        builder.RegisterComponent(_attackCaster);
        builder.RegisterComponent(_animationEventReceiver);
        builder.RegisterComponent(_hitbox);
        builder.RegisterComponent(_playerTransform)
            .Keyed(PlayerKey.PlayerTransform);
        builder.RegisterComponent(_cameraTransform)
            .Keyed(PlayerKey.CameraTransform);
        builder.RegisterComponent(_playerTransform)
            .As<Component>();

        // ScriptableObject
        builder.RegisterInstance(_playerParams)
            .As<IMoveApplySetting>();
        builder.RegisterInstance(_inputBufferDatas);
        builder.RegisterInstance(_playerAttacks);
        builder.RegisterInstance(_layerMasksSettings);
        builder.RegisterInstance(_attackStepDatas);
        builder.RegisterInstance(_firstAttackComboData);

        // PureC#
        builder.Register<PlayerMovement>(Lifetime.Scoped);
        builder.Register<PlayerContext>(Lifetime.Scoped);
        builder.Register<CameraReleationalDirection>(Lifetime.Scoped);
        builder.Register<PlayerInputProvider>(Lifetime.Singleton);
        builder.Register<InputBuffer>(Lifetime.Singleton);
        builder.Register<PlayerCombat>(Lifetime.Scoped);
        builder.Register<PlayerAttackDataFactory>(Lifetime.Scoped);

        builder.RegisterInstance(new HealthContainer(_playerParams.InitialHealth));

        // Context
        builder.Register<MoveContext>(Lifetime.Scoped);
        builder.Register<RotateContext>(Lifetime.Scoped);

        // Interface
        builder.Register<IMoveApply, IVelocityProvider, CharacterControllerMover>(Lifetime.Scoped);
        builder.Register<IRotateApply, TransformRotater>(Lifetime.Scoped)
            .WithParameter("transform", _playerTransform);
        builder.Register<IObjectResolver, Container>(Lifetime.Scoped);

        // States
        builder.Register<PlayerIdleState>(Lifetime.Transient);
        builder.Register<PlayerAttackState>(Lifetime.Transient);
        builder.Register<PlayerMoveState>(Lifetime.Transient);
        builder.Register<PlayerDodgeState>(Lifetime.Transient);

        //StateControllerの登録
        builder.Register<PlayerStateMachine>(Lifetime.Singleton);
        builder.Register<PlayerStateFactory>(Lifetime.Singleton);

        builder.RegisterComponent(_playerController);
    }
}