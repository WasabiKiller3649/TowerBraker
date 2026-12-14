using UnityEngine;

/// <summary>
/// <para>Playerへダメージを与える動作確認用のテストEnemyです。</para>
/// <para>Playerを追跡し、攻撃範囲内に入ると一定間隔で<see cref="IDamageable.TakeDamage"/>を呼び出します。</para>
/// </summary>
public class TestDamageEnemy : MonoBehaviour
{
    [SerializeField] private PlayerHitbox _playerHitbox = default;
    [SerializeField] private float _damage = 10f;
    [SerializeField] private float _attackRange = 1.5f;
    [SerializeField] private float _attackInterval = 1f;
    [SerializeField] private float _moveSpeed = 2f;
    [SerializeField] private bool _shouldChasePlayer = true;

    private IDamageable _damageTarget = default;
    private Transform _targetTransform = default;
    private float _attackCooldown = 0f;

    private void Start()
    {
        if (_playerHitbox == null)
        {
            _playerHitbox = FindAnyObjectByType<PlayerHitbox>();
        }

        if (_playerHitbox == null)
        {
            Debug.LogWarning("TestDamageEnemy: PlayerHitboxが見つからないため、ダメージを与えられません。", this);
            enabled = false;
            return;
        }

        _damageTarget = _playerHitbox;
        _targetTransform = _playerHitbox.transform;
    }

    private void Update()
    {
        if (_damageTarget == null || _targetTransform == null)
        {
            return;
        }

        Vector3 toTarget = _targetTransform.position - transform.position;
        toTarget.y = 0f;

        if (toTarget.sqrMagnitude > _attackRange * _attackRange)
        {
            if (_shouldChasePlayer)
            {
                ChasePlayer(toTarget);
            }

            return;
        }

        FaceTarget(toTarget);
        AttackPlayer();
    }

    /// <summary>
    /// <para>Playerの方向へ移動します。</para>
    /// </summary>
    /// <param name="toTarget">Playerへの水平方向のベクトル。</param>
    private void ChasePlayer(Vector3 toTarget)
    {
        FaceTarget(toTarget);
        transform.position += toTarget.normalized * (_moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// <para>Playerの方向を向きます。</para>
    /// </summary>
    /// <param name="toTarget">Playerへの水平方向のベクトル。</param>
    private void FaceTarget(Vector3 toTarget)
    {
        if (toTarget.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);
    }

    /// <summary>
    /// <para>攻撃間隔ごとに、<see cref="IDamageable"/>経由でPlayerへダメージを与えます。</para>
    /// </summary>
    private void AttackPlayer()
    {
        _attackCooldown -= Time.deltaTime;

        if (_attackCooldown > 0f)
        {
            return;
        }

        _attackCooldown = _attackInterval;

        bool isDamageApplied = _damageTarget.TakeDamage(_damage, transform.position);
        Debug.Log($"TestDamageEnemy: Playerへ{_damage}ダメージを与えました。適用結果: {isDamageApplied}", this);
    }
}
