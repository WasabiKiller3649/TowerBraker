using UnityEngine;

public class PlayerAnimator : BaseAnimatorController {
    private readonly AnimatorParams _animatorParams = default;

    private float _horizontalSpeed = default;
    private PlayerAttack _currentAttackType = default;

    public PlayerAnimator(Animator animator, AnimatorParams param) : base(animator) {
        _animatorParams = param;
    }

    public override void SetHorizontalSpeed(float speed) {
        _horizontalSpeed = speed;
    }

    public override void PlayAnimation(float deltaTime) {
        _animator.SetFloat(_animatorParams.HorizontalXName, _horizontalSpeed, _animatorParams.Damping, deltaTime);
        int animatorAttackType = _animatorParams.AnimatorAttackType(_currentAttackType);
        _animator.SetInteger(_animatorParams.AnimatorAttackTypeName, animatorAttackType);

        _animator.Update(deltaTime);
    }

    public void SetPlayerAttack(PlayerAttack attackType) {
        _currentAttackType = attackType;
        _animator.SetTrigger(_animatorParams.AttackTriggerName);
    }
}