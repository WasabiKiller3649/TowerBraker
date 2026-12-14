using UnityEngine;

/// <summary>
/// <para>ゲーム全体の時間の進み方を制御します。</para>
/// </summary>
public sealed class TimeScaleController : MonoBehaviour
{
    [SerializeField] [Min(0.0f)] private float _timeScale = 1.0f;

    /// <summary>
    /// <para>初期化済みのインスタンスを取得します。</para>
    /// </summary>
    public static TimeScaleController Instance { get; private set; }

    /// <summary>
    /// <para>設定されている時間倍率を取得します。</para>
    /// </summary>
    public float TimeScale => _timeScale;

    /// <summary>
    /// <para>シングルトンとして初期化し、設定した時間倍率を適用します。</para>
    /// </summary>
    /// <returns>有効なインスタンス。</returns>
    public TimeScaleController Initialize()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return Instance;
        }

        Instance = this;
        SetTimeScale(_timeScale);
        return Instance;
    }

    /// <summary>
    /// <para>時間倍率を設定します。負の値、NaN、無限大の場合は0として扱います。</para>
    /// </summary>
    /// <param name="timeScale">時間倍率。</param>
    public void SetTimeScale(float timeScale)
    {
        if (float.IsNaN(timeScale) || float.IsInfinity(timeScale))
        {
            _timeScale = 0.0f;
            Time.timeScale = 0.0f;
            return;
        }

        _timeScale = Mathf.Max(0.0f, timeScale);
        Time.timeScale = _timeScale;
    }

    /// <summary>
    /// <para>設定されている時間倍率を取得します。インスタンスが無い場合は1.0を返します。</para>
    /// </summary>
    /// <returns>時間倍率。</returns>
    public static float GetTimeScale()
    {
        return Instance != null ? Instance.TimeScale : 1.0f;
    }

    /// <summary>
    /// <para>破棄時にシングルトンの参照を解除します。</para>
    /// </summary>
    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
}
