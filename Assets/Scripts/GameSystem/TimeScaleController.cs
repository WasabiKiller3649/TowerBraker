using UnityEngine;

public class TimeScaleController : MonoBehaviour {
    [SerializeField] private float _timeScale = 1.0f;

    public static TimeScaleController Instance { get; private set; } = default;

    public TimeScaleController Initialize() {
        if(Instance != null) {
            Destroy(gameObject);
            return Instance;
        }

        Time.timeScale = _timeScale;

        return Instance;
    }

    public void SetTimeScale(float timeScale) {
        Time.timeScale = timeScale;
    }
}