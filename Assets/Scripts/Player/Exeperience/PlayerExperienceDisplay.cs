using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Playerの現在保持経験値、現在レベルを表示するクラス
/// </summary>
public class PlayerExperienceDisplay : MonoBehaviour {
    [SerializeField] private Image _experienceGauge = default;
    [SerializeField] private TextMeshProUGUI _levelDisplayText = default;

    /// <summary>
    /// ゲージ表示用に使う
    /// </summary>
    private float _maxExperience = 0.0f;

    /// <summary>
    /// 経験値表示UIの更新
    /// </summary>
    /// <param name="current"></param>
    public void UpdateExperienceGauge(float current) {
        if(_experienceGauge == null) {
            Debug.LogError("GaugeNoSet");
            return;
        }

        if(_experienceGauge.type != Image.Type.Filled) {
            Debug.LogWarning("ShouldSetType Filled");
            _experienceGauge.type = Image.Type.Filled;
        }

        float fillAmount = current / _maxExperience;
        _experienceGauge.fillAmount = fillAmount;
    }

    /// <summary>
    /// レベルアップイベントに購読する
    /// 
    /// </summary>
    /// <param name="currentLevel"></param>
    /// <param name="nextRequwireExperience"></param>
    public void OnLevelUp(int currentLevel, float nextRequwireExperience) {
        if (_levelDisplayText != null) {
            _levelDisplayText.text = currentLevel.ToString();
        } else {
            Debug.LogError("LevelTextNoSet");
        }

        _maxExperience = nextRequwireExperience;
        UpdateExperienceGauge(0.0f);
    }
}