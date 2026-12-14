using LitMotion;
using UnityEngine;

/// <summary>
/// <para>LitMotionのEaseUtilityでイージング後の値を取得し、位置へ反映する最小サンプル。</para>
/// <para>事前にLitMotion（com.annulusgames.lit-motion）をプロジェクトへ導入すること。</para>
/// </summary>
public sealed class LitMotionEasingValueSample : MonoBehaviour {
    private const float MIN_DURATION = 0.01f;

    [SerializeField]
    private Ease _ease = Ease.OutCubic;

    [SerializeField]
    private float _duration = 1f;

    [SerializeField]
    private Vector3 _startPosition = Vector3.zero;

    [SerializeField]
    private Vector3 _endPosition = new Vector3(0f, 1f, 0f);

    private float _elapsedTime;

    /// <summary>
    /// <para>正規化時間（0～1）に対するイージング後の値を取得する。</para>
    /// <para>入力は0～1に丸めるが、BackやElasticの行き過ぎを保つため出力は丸めない。</para>
    /// </summary>
    /// <param name="normalizedTime">正規化時間（0～1）</param>
    /// <returns>イージング後の値</returns>
    public float EvaluateEasing(float normalizedTime) {
        return EaseUtility.Evaluate(Mathf.Clamp01(normalizedTime), _ease);
    }

    private void Awake() {
        transform.localPosition = _startPosition;
    }

    private void Update() {
        _elapsedTime += Time.deltaTime;

        float normalizedTime = Mathf.Clamp01(_elapsedTime / Mathf.Max(_duration, MIN_DURATION));
        float easedValue = EvaluateEasing(normalizedTime);

        // LerpではなくLerpUnclampedを使い、0～1を超えるイージング結果を保つ。
        transform.localPosition = Vector3.LerpUnclamped(_startPosition, _endPosition, easedValue);
    }
}
