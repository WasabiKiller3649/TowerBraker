public class PlayerExeperienceHolder {
    /// <summary>
    /// 現在の保持経験値
    /// </summary>
    private float _currentExeperienceValue = 0.0f;

    /// <summary>
    /// レベルアップに必要な経験値量
    /// </summary>
    private float _levelUpRequire = 0.0f;

    /// <summary>
    /// レベルアップ必要量に掛ける係数、レベルアップのたびに大きくなる
    /// </summary>
    private float _levelUpRequireFactor = 0.0f;
}