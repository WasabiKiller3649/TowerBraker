using UnityEngine;

/// <summary>
/// Enemyの当たり判定を管理する
/// </summary>
public class EnemyHitbox : MonoBehaviour, IDamageable {
    private HealthContainer _healthContainer = default;
    private bool _isDead = false;

    public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin) {
        if(_isDead) {
            return AttackHitResult.Dead;
        }

        if(_healthContainer.TryTakeDamage(damage)) {
            return AttackHitResult.Hit;
        }
        else {
            _isDead = true;
            return AttackHitResult.Killed;
        }
    }
}