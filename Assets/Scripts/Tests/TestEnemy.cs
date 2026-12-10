using UnityEngine;

public class TestEnemy : MonoBehaviour, IDamageable {
    [SerializeField] private float _health = 100f;

    public bool TakeDamage(float damage, Vector3 hitPoint) {
        _health -= damage;
        Debug.Log($"Enemy took {damage} damage at {hitPoint}. Remaining health: {_health}");
        if (_health <= 0) {
            Die();
            return true;
        }
        return false;
    }
    private void Die() {
        Debug.Log("Enemy died.");
        // Here you can add logic for what happens when the enemy dies, like playing an animation or destroying the game object.
    }
}