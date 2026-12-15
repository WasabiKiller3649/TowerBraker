using R3;
using UnityEngine;
using VContainer;

public class PlayerController : MonoBehaviour {
    private PlayerStateMachine _stateMachine = default;
    private PlayerAnimator _animator = default;
    private IVelocityProvider _velocityProvider = default;
    private PlayerMovement _movement = default;

    /// <summary>
    /// VContainer用の初期化メソッド
    /// </summary>
    /// <returns></returns>
    [Inject]
    public PlayerController Construct(PlayerStateMachine stateMachine, PlayerCombat combat,
        PlayerAnimator animator, PlayerMovement movement, PlayerAnimationEventReceiver animationEventReceiver,
        IVelocityProvider velocityProvider) {

        _stateMachine = stateMachine;
        _animator = animator;
        _movement = movement;
        _velocityProvider = velocityProvider;
        Debug.Log("Inject");

        animationEventReceiver.OnAttackCast
            .Subscribe(value => combat.Attack(value))
            .AddTo(this);
        combat.OnAttacked.Subscribe(value => animator.SetPlayerAttack(value))
            .AddTo(this);

        return this;
    }

    private void Update() {
        if(_stateMachine == null) {
            Debug.LogError("StateMachine None");
            return;
        }

        float deltaTime = Time.deltaTime;

        _stateMachine.OnUpdate(deltaTime);

        Vector2 velocityRatio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animator.SetHorizontalSpeed(velocityRatio.sqrMagnitude);
    }
}