using SimpleMan.VisualRaycast;
using UnityEngine;

public class TestEnemy : MonoBehaviour, IDamageable {
    [SerializeField] private float _health = 100f;
    [SerializeField] private bool _isAttackTest = false;
    [SerializeField] private float _damage = 0.0f;
    [SerializeField] private float _attackInterval = 0.0f;
    [SerializeField] private float _attackRadius = 0.0f;

    private float _prevAttackTime = 0.0f;

    private void Update() {
        AttackTest();
    }

    public AttackHitResult TakeDamage(float damage, Vector3 hitPoint) {
        _health -= damage;
        Debug.Log($"Enemy took {damage} damage at {hitPoint}. Remaining health: {_health}");
        if (_health <= 0) {
            Die();
            return AttackHitResult.Killed;
        }
        return AttackHitResult.Hit;
    }

    private void AttackTest() {
        float elapsedTime = Time.time - _prevAttackTime;

        if(elapsedTime >= _attackInterval) {
            _prevAttackTime = Time.time;

            foreach(RaycastHit hit in AttackCast().Hits) {
                Debug.Log(hit.collider.gameObject.name);
            }
        }
    }

    private CastResult AttackCast() {
        return this.SphereCast(true, transform.position, transform.forward, _attackRadius);
    }

    private void Die() {
        Debug.Log("Enemy died.");
    }
}