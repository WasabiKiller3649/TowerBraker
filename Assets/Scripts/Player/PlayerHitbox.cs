using R3;
using UnityEngine;
using VContainer;

/// <summary>
/// PlayerのHit判定を管理する
/// </summary>
public class PlayerHitbox : MonoBehaviour, IDamageable, IOverHitGuard
{
    public Observable<TakeDamageInfo> OnTakeDamage => _onTakeDamage;
    public Observable<Vector3> OnFlinch => _onFlinch;

    private Subject<TakeDamageInfo> _onTakeDamage = default;
    private Subject<Vector3> _onFlinch = default;
    private Flincher _flincher = default;
    private HealthContainer _healthContainer = default;
    private bool _isDead = false;

    public PlayerHitbox Construct(Flincher flincher,
        HealthContainer healthContainer)
    {
        _onTakeDamage = new Subject<TakeDamageInfo>().AddTo(this);
        _onFlinch = new Subject<Vector3>().AddTo(this);

        _flincher = flincher;
        _healthContainer = healthContainer;

        return this;
    }

    [Inject]
    public PlayerHitbox Construct(HealthContainer healthContainer) {
        _onTakeDamage = new Subject<TakeDamageInfo>().AddTo(this);
        _onFlinch = new Subject<Vector3>().AddTo(this);

        _healthContainer = healthContainer;

        return this;
    }

    /// <summary>
    /// Playerへダメージを与える，
    /// </summary>
    public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin)
    {
        if(_isDead) {
            return AttackHitResult.Dead;
        }
        
        if(_healthContainer.TryTakeDamage(damage)) {
            _onFlinch.OnNext(hitOrigin);
            _flincher?.Flinch(hitOrigin);
            _onTakeDamage.OnNext(new TakeDamageInfo() {
                Damage = damage,
                HitOrigin = hitOrigin
            });
            return AttackHitResult.Hit;
        }
        else {
            _isDead = true;
            return AttackHitResult.Killed;
        }
    }
}