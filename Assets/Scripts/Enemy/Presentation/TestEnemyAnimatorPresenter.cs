using TowerBraker.BetaEnemies;
using UnityEngine;

public class TestEnemyAnimatorPresenter : MonoBehaviour {
    [SerializeField] private CharacterController _characterController = default;
    [SerializeField] private EnemyAnimator _animator = default;
    [SerializeField] private BetaEnemyParams _params = default;

    private void Update() {
        float velocity = _characterController.velocity.magnitude;

        float velocityRatio = velocity / _params.MoveSpeed;
        _animator.SetHorizontalSpeed(velocityRatio);
    }
}