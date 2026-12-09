using UnityEngine;

public class PlayerAnimator : BaseAnimatorController {
    private readonly AnimatorParams _animatorParams = default;

    private Vector2 _horizontalSpeed = default;

    public PlayerAnimator(Animator animator, AnimatorParams param) : base(animator) {
        _animatorParams = param;
    }

    public override void SetHorizontalSpeed(Vector2 horizontalSpeed) {
        _horizontalSpeed = horizontalSpeed;
    }

    public override void PlayAnimation(float deltaTime) {
        _animator.SetFloat(_animatorParams.HorizontalXName, _horizontalSpeed.x, _animatorParams.Damping, deltaTime);
        _animator.SetFloat(_animatorParams.HorizontalZName, _horizontalSpeed.y, _animatorParams.Damping, deltaTime);
    }
}