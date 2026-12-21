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
    [SerializeField] private string _attackAnimationStateName = default;
    [SerializeField] private string _hitAnimationStateName = default;
    [SerializeField] private string _deadTriggerName = default;
    [SerializeField] private string _deadNumName = default;

    private int _horizontalSpeedHash = 0;
    private int _attackAnimationStateHash = 0;
    private int _hitAnimationStateHash = 0;
    private int _deadTriggerHash = 0;
    private int _deadNumHash = 0;

    private float _horizontalSpeed = 0.0f;

    /// <summary>
    /// 死亡アニメーションをランダムで再生するときに使う
    /// </summary>
    private const int DEAD_RANDOM = 2;


    private void Awake() {
        _horizontalSpeedHash = Animator.StringToHash(_horizontalSpeedName);
        _attackAnimationStateHash = Animator.StringToHash(_attackAnimationStateName);
        _hitAnimationStateHash = Animator.StringToHash(_hitAnimationStateName);
        _deadTriggerHash = Animator.StringToHash(_deadTriggerName);
        _deadNumHash = Animator.StringToHash(_deadNumName);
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

    /// <summary>
    /// 攻撃のアニメーションを再生する
    /// </summary>
    public void PlayAttackAnimation() {
        _animator.Play(_attackAnimationStateHash);
    }

    public void PlayHitAnimation() {
        _animator.Play(_hitAnimationStateHash);
    }

    public void PlayDeadAnimation() {
        int deadNum = Random.Range(0, DEAD_RANDOM);

        _animator.SetTrigger(_deadTriggerHash);
        _animator.SetInteger(_deadNumHash, deadNum);
    }
}