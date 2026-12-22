using R3;
using System;

/// <summary>
/// レベルアップの全体の処理の流れをコントロールする
/// </summary>
public class LevelUpController : IDisposable {
    private readonly CompositeDisposable _disposables = default;
    private readonly LevelUpCountHoldQueue _countHolder = default;

    public LevelUpController(PlayerExperience experience) {
        _disposables = new CompositeDisposable();

        Initialize(experience);
    }

    public void Dispose() {
        _disposables.Dispose();
    }

    public void Initialize(PlayerExperience experience) {
        experience.OnLevelUp
            .Subscribe(value => _countHolder.Increment())
            .AddTo(_disposables);
    }
}