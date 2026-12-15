using UnityEngine;

/// <summary>
/// Playerのアニメーションを更新する
/// </summary>
public class PlayerAnimator : MonoBehaviour {
    [SerializeField] private Animator _animator = default;
    [SerializeField] private AnimatorParams _animatorParams = default;

    private float _horizontalSpeed = default;
    private PlayerAttack _currentAttackType = default;
    private void LateUpdate() {
        float deltaTime = Time.deltaTime;

        UpdateAnimator(deltaTime);
    }

    public void SetHorizontalSpeed(float speed) {
        _horizontalSpeed = speed;
    }

    /// <summary>
    /// 毎フレーム行う、各状態をAnimatorに流し再生する
    /// </summary>
    /// <param name="deltaTime"></param>
    public void UpdateAnimator(float deltaTime) {
        _animator.SetFloat(_animatorParams.HorizontalXName, _horizontalSpeed, _animatorParams.Damping, deltaTime);
        int animatorAttackType = _animatorParams.AnimatorAttackType(_currentAttackType);
        _animator.SetInteger(_animatorParams.AnimatorAttackTypeName, animatorAttackType);
    }

    public void SetPlayerAttack(PlayerAttack attackType) {
        _currentAttackType = attackType;
        _animator.SetTrigger(_animatorParams.AttackTriggerName);
    }

    public PlayerAttackAnimationState GetAttackAnimationState(PlayerAttack attackType) {
        PlayerAttackAnimationState[] states = _animator.GetBehaviours<PlayerAttackAnimationState>();

        if (states == null) {
            Debug.LogError("Null!!!");
            return null;
        }

        foreach (PlayerAttackAnimationState state in states) {
            if (state.AttackType == attackType) {
                state.Initialize();
                return state;
            }
        }

        return null;
    }

    public bool IsInTransition(int layerIndex = 0) {
        return _animator.IsInTransition(layerIndex);
    }

    public bool CompareState(int stateHash) {
        AnimatorStateInfo stateInfo = GetStateInfo();

        return stateInfo.shortNameHash == stateHash;
    }

    public AnimatorStateInfo GetAnimatorStateInfo() {
        return _animator.GetCurrentAnimatorStateInfo(0);
    }

    private AnimatorStateInfo GetStateInfo () {
        return _animator.GetCurrentAnimatorStateInfo(0);
    }
}