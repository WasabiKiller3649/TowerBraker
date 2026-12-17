using UnityEngine;
using VContainer;

/// <summary>
/// Enemyの当たり判定を管理する
/// </summary>
public class EnemyHitbox : MonoBehaviour, IDamageable {
    private HealthContainer _healthContainer = default;
    private MoveContext _moveContext = default;
    private EnemyParams _params = default;
    private bool _isDead = false;

    [Inject]
    public EnemyHitbox Construct(HealthContainer healthContainer, EnemyParams enemyParams,
        MoveContext moveContext) {
        _healthContainer = healthContainer;
        _moveContext = moveContext;
        _params = enemyParams;

        return this;
    }

    public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin) {
        if(_isDead) {
            return AttackHitResult.Dead;
        }

        if(_healthContainer.TryTakeDamage(damage)) {
            // ノックバック処理
            Vector3 nockbackForce = (transform.position - hitOrigin) * _params.NockBackDistance;
            nockbackForce.y = 0.0f;
            _moveContext.AddMoveValue(nockbackForce);
            Debug.Log("Nock");
            return AttackHitResult.Hit;
        }
        else {
            _isDead = true;
            return AttackHitResult.Killed;
        }
    }
}