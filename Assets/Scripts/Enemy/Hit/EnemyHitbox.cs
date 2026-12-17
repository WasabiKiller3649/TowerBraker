using R3;
using UnityEngine;
using VContainer;

/// <summary>
/// Enemyの当たり判定を管理する
/// </summary>
public class EnemyHitbox : MonoBehaviour, IDamageable {
    public Observable<Unit> OnHit => _onHit;

    private HealthContainer _healthContainer = default;
    private MoveContext _moveContext = default;
    private EnemyParams _params = default;
    private ViewTransformShaker _transformShaker = default;
    private Subject<Unit> _onHit = default;
    private bool _isDead = false;

    [Inject]
    public EnemyHitbox Construct(HealthContainer healthContainer, EnemyParams enemyParams,
        MoveContext moveContext, ViewTransformShaker transformShaker) {
        _onHit = new Subject<Unit>().AddTo(this);

        _healthContainer = healthContainer;
        _moveContext = moveContext;
        _params = enemyParams;
        _transformShaker = transformShaker;

        return this;
    }

    public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin) {
        if(_isDead) {
            return AttackHitResult.Dead;
        }

        if(_healthContainer.TryTakeDamage(damage)) {
            // ノックバック処理
            Vector3 nockbackForce = (transform.position - hitOrigin).normalized * _params.NockBackDistance;
            nockbackForce.y = 0.0f;
            _moveContext.AddNockbackValue(nockbackForce);
            Debug.Log("Nock");

            _transformShaker.OnHit();

            return AttackHitResult.Hit;
        }
        else {
            _isDead = true;
            return AttackHitResult.Killed;
        }
    }
}