using R3;
using UnityEngine;
using VContainer;

public class PlayerHitbox : MonoBehaviour, IDamageable, IOverHitGuard
{
    public Observable<TakeDamageInfo> OnTakeDamage => _onTakeDamage;
    public Observable<Vector3> OnFlinch => _onFlinch;
    public Observable<Unit> OnGuardSuccess => _onGuardSuccess;
    public Observable<Unit> OnJustGuardSuccess => _onJustGuardSuccess;

    private Subject<TakeDamageInfo> _onTakeDamage = default;
    private Subject<Vector3> _onFlinch = default;
    private Subject<Unit> _onGuardSuccess = default;
    private Subject<Unit> _onJustGuardSuccess = default;

    private GuardDecision _guardDecision = default;
    private Flincher _flincher = default;
    private HealthController _healthController = default;
    private HealthContainer _healthContainer = default;

    [Inject]
    public PlayerHitbox Construct(Flincher flincher, GuardDecision guardDecision, HealthController healthController)
    {
        _onTakeDamage = new Subject<TakeDamageInfo>().AddTo(this);
        _onFlinch = new Subject<Vector3>().AddTo(this);
        _onGuardSuccess = new Subject<Unit>().AddTo(this);
        _onJustGuardSuccess = new Subject<Unit>().AddTo(this);

        _flincher = flincher;
        _guardDecision = guardDecision;
        _healthController = healthController;

        return this;
    }

    /// <summary>
    /// ダメージが入ったらTrue
    /// ダメージが入らなかったらFalse
    /// </summary>
    public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin)
    {
        _onTakeDamage.OnNext(new TakeDamageInfo()
        {
            Damage = damage,
            HitOrigin = hitOrigin
        });

        // ガード中はダメージをガードできているかをチェックする
        if (_guardDecision.IsBrocked(hitOrigin))
        {
            if (_guardDecision.IsJustGuard())
            {
                // ジャストガード処理
                _onJustGuardSuccess.OnNext(default);
                //Debug.Log("JustGuard");
            }
            else
            {
                // 通常ガード処理
                _onGuardSuccess.OnNext(default);
                //Debug.Log("Guard");
            }
            return AttackHitResult.Guarded;
        }

        
        if(_healthContainer.TryTakeDamage(damage)) {
            _onFlinch.OnNext(hitOrigin);
            _flincher.Flinch(hitOrigin);
            return AttackHitResult.Hit;
        }
        else {
            return AttackHitResult.Killed;
        }
    }
}