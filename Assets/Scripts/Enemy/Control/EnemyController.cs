using UnityEngine;
using VContainer;

/// <summary>
/// 敵一体をコントロールするクラス
/// </summary>
public class EnemyController : MonoBehaviour {
    private EnemyStateMachine _stateMachine = default;
    private EnemyAnimator _animator = default;
    private EnemyMovement _movement = default;
    private IVelocityProvider _velocityProvider = default;

    [Inject]
    public void Construct(EnemyStateMachine stateMachine, EnemyAnimator animator,
        EnemyMovement movement, IVelocityProvider velocityProvider) {
        _stateMachine = stateMachine;
        _animator = animator;
        _movement = movement;
        _velocityProvider = velocityProvider;
    }

    private void Update() {
        if(_stateMachine == null) {
            Debug.LogError("EnemySM None");
            return;
        }

        float deltaTime = Time.deltaTime;

        _stateMachine.OnUpdate(deltaTime);

        Vector2 velocityRatio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animator.SetHorizontalSpeed(velocityRatio.sqrMagnitude);
    }
}