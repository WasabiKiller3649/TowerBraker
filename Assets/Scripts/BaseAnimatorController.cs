using UnityEngine;

public abstract class BaseAnimatorController {
    protected readonly Animator _animator = default;

    public BaseAnimatorController(Animator animator) {
        _animator = animator;
    }

    public virtual void SetHorizontalSpeed(Vector2 horizontalSpeed) { }
    public virtual void PlayAnimation(float deltaTime) { }
}