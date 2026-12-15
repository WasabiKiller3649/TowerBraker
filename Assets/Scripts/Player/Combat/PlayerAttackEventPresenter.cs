using R3;
using System;

/// <summary>
/// Animationの進行によるイベント通知と
/// 攻撃処理との橋渡しクラス
/// Disposablesもここで持っている
/// </summary>
public class PlayerAttackEventPresenter : IDisposable{
    private readonly CompositeDisposable _disposables = default;
    
    public PlayerAttackEventPresenter() {

    }

    public void Register(PlayerCombat combat) {

    }

    public void Dispose() {

    }
}