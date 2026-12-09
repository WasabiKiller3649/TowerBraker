using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーのアニメーションを制御します。</para>
/// </summary>
public sealed class PlayerAnimator : BaseAnimatorController
{
    private readonly AnimatorParams _animatorParams;

    private Vector2 _horizontalSpeed;

    /// <summary>
    /// <para>Animatorとパラメーターを指定して初期化します。</para>
    /// </summary>
    /// <param name="animator">制御対象のAnimator。</param>
    /// <param name="animatorParams">アニメーションのパラメーター。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerAnimator(Animator animator, AnimatorParams animatorParams) : base(animator)
    {
        if (animatorParams == null)
        {
            throw new ArgumentNullException(nameof(animatorParams));
        }

        _animatorParams = animatorParams;
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="horizontalSpeed">左右と前後の速度割合。</param>
    public override void SetHorizontalSpeed(Vector2 horizontalSpeed)
    {
        _horizontalSpeed = horizontalSpeed;
    }

    /// <summary>
    /// <para>速度割合をAnimatorへ反映します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public override void PlayAnimation(float deltaTime)
    {
        _animator.SetFloat(_animatorParams.HorizontalXName, _horizontalSpeed.x, _animatorParams.Damping, deltaTime);
        _animator.SetFloat(_animatorParams.HorizontalZName, _horizontalSpeed.y, _animatorParams.Damping, deltaTime);
    }
}
