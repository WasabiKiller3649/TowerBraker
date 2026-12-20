using UnityEngine;

/// <summary>
/// 敵のAnimatorを管理する
/// パラメーターの値セットはUpdateAnimator()で一括で行い、LateUpdateで処理する
/// </summary>
public class EnemyAnimator : MonoBehaviour {
    [SerializeField] private Animator _animator = default;

    [Header("ParameterSetting")]
    [SerializeField] private string _horizontalSpeedName = default;
    [SerializeField, Range(0.0f, 1.0f)] private float _damping = 0.0f;

    private int _horizontalSpeedHash = 0;

    private float _horizontalSpeed = 0.0f;

    private void Awake() {
        _horizontalSpeedHash = Animator.StringToHash(_horizontalSpeedName);
    }

    private void LateUpdate() {
        if (_animator == null) {
            return;
        }

        UpdateAnimator(Time.deltaTime);
    }

    private void UpdateAnimator(float deltaTime) {
        _animator.SetFloat(_horizontalSpeedHash, _horizontalSpeed, _damping, deltaTime);
    }

    /// <summary>
    /// 水平方向の速度割合をセットする
    /// </summary>
    /// <param name="speedRatio"></param>
    public void SetHorizontalSpeed(float speedRatio) {
        _horizontalSpeed = speedRatio;
    }
}