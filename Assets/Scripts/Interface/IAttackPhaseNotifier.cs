using R3;
using System;

/// <summary>
/// 攻撃判定を出すタイミング、
/// 硬直時間
/// 移動受付時間
/// 次攻撃受付時間
/// AttackStateの終了
/// などのタイミングを通知するクラス
/// </summary>
public interface IAttackPhaseNotifier : IDisposable {
    public Observable<Unit> OnAttackCast { get; }
    public Observable<Unit> OnReceptionMove { get; }
    public Observable<Unit> OnReceptionAttack { get; }
    public Observable<Unit> OnStateEnd { get; }
}