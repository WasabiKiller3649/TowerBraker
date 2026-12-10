using R3;
using UnityEngine;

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

    public PlayerHitbox Initialize(Flincher flincher, GuardDecision guardDecision, HealthController healthController)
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

    public bool TakeDamage(float damage, Vector3 hitOrigin)
    {
        _onTakeDamage.OnNext(new TakeDamageInfo()
        {
            Damage = damage,
            HitOrigin = hitOrigin
        });

        //ガード中はダメージをガードできているかをチェックする
        if (_guardDecision.IsBrocked(hitOrigin))
        {
            if (_guardDecision.IsJustGuard())
            {
                //ジャストガード処理
                _onJustGuardSuccess.OnNext(default);
                //Debug.Log("JustGuard");
                return false;
            }
            else
            {
                //通常ガード処理
                _onGuardSuccess.OnNext(default);
                //Debug.Log("Guard");
                return true;
            }
        }

        _onFlinch.OnNext(hitOrigin);
        _flincher.Flinch(hitOrigin);

        _healthController.TakeDamage(damage);

        return true;
    }
}