using System;
using UnityEngine;

/// <summary>
/// <para>アニメーション制御の基底クラスです。</para>
/// </summary>
public abstract class BaseAnimatorController
{
    protected readonly Animator _animator;

    /// <summary>
    /// <para>制御対象のAnimatorを指定して初期化します。</para>
    /// </summary>
    /// <param name="animator">制御対象のAnimator。</param>
    /// <exception cref="ArgumentNullException"><paramref name="animator"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    protected BaseAnimatorController(Animator animator)
    {
        if (animator == null)
        {
            throw new ArgumentNullException(nameof(animator));
        }

        _animator = animator;
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="horizontalSpeed">左右と前後の速度割合。</param>
    public virtual void SetHorizontalSpeed(Vector2 horizontalSpeed)
    {
    }

    /// <summary>
    /// <para>アニメーションを再生します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public virtual void PlayAnimation(float deltaTime)
    {
    }
}
