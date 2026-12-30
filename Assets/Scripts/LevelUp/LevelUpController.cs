using R3;
using System;
using UnityEngine;
using VContainer.Unity;

/// <summary>
/// レベルアップの全体の処理の流れをコントロールする
/// </summary>
public class LevelUpController : IDisposable, IStartable {
    private readonly CompositeDisposable _disposables = default;
    private readonly LevelUpCountHoldQueue _countHolder = default;

    private bool _isInitialized = false;

    public LevelUpController(PlayerExperience experience, LevelUpCountHoldQueue countHolder) {
        _disposables = new CompositeDisposable();

        _countHolder = countHolder;

        Initialize(experience);
    }

    public void Dispose() {
        _disposables.Dispose();
    }

    public void Initialize(PlayerExperience experience) {
        if(_isInitialized) {
            return;
        }

        if(experience == null) {
            Debugger.LogError("PlayerExperience No Set");
            return;
        }

        experience.OnLevelUp
            .Subscribe(value => _countHolder.Increment())
            .AddTo(_disposables);

        _isInitialized = true;
    }

    public void Start() {

    }
}