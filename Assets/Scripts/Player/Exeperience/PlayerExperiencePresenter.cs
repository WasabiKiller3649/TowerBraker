/// <summary>
/// 経験値の実体と表示の仲を持つクラス
/// 表示クラスの差し替えを容易にする
/// </summary>
public class PlayerExperiencePresenter {
    private readonly PlayerExperienceDisplay _display = default;

    public PlayerExperiencePresenter(PlayerExperienceDisplay display) {
        _display = display;
    }

    public void OnLevelUp(int currentLevel, float nextRequiredExperience) {
        if (_display == null) {
            return;
        }

        _display.OnLevelUp(currentLevel, nextRequiredExperience);
    }

    public void UpdateExperience(float currentExperience) {
        if (_display == null) {
            return;
        }

        _display.UpdateExperienceGauge(currentExperience);
    }


}