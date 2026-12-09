using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーのアニメーションを制御します。</para>
/// </summary>
public sealed class PlayerAnimator : BaseAnimatorController
{
    private readonly AnimatorParams _animatorParams;
    private readonly int _horizontalXHash;
    private readonly int _horizontalZHash;
    private readonly bool _hasHorizontalX;
    private readonly bool _hasHorizontalZ;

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

        // 未設定・重複したパラメーター名は毎フレームエラーを出さないよう、初期化時に一度だけ報告して無効化する。
        _hasHorizontalX = !string.IsNullOrEmpty(animatorParams.HorizontalXName);
        _hasHorizontalZ = !string.IsNullOrEmpty(animatorParams.HorizontalZName)
            && animatorParams.HorizontalZName != animatorParams.HorizontalXName;
        _horizontalXHash = _hasHorizontalX ? Animator.StringToHash(animatorParams.HorizontalXName) : 0;
        _horizontalZHash = _hasHorizontalZ ? Animator.StringToHash(animatorParams.HorizontalZName) : 0;

        if (!_hasHorizontalX || !_hasHorizontalZ)
        {
            Debug.LogError("Animatorの速度パラメーター名が未設定、または重複しています。", animatorParams);
        }
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="horizontalSpeed">左右と前後の速度割合。</param>
    public override void SetHorizontalSpeed(Vector2 horizontalSpeed)
    {
        _horizontalSpeed = new Vector2(SanitizeFinite(horizontalSpeed.x), SanitizeFinite(horizontalSpeed.y));
    }

    /// <summary>
    /// <para>NaNと無限大を0に補正します。</para>
    /// </summary>
    /// <param name="value">補正する値。</param>
    /// <returns>有限値。</returns>
    private static float SanitizeFinite(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return 0.0f;
        }

        return value;
    }

    /// <summary>
    /// <para>速度割合をAnimatorへ反映します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    /// <exception cref="ArgumentException"><paramref name="deltaTime"/> が負の値、NaN、または無限大の場合。</exception>
    /// <exception cref="InvalidOperationException">Animatorが破棄されている場合。</exception>
    public override void PlayAnimation(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            throw new ArgumentException("経過時間には0以上の有限値を指定してください。", nameof(deltaTime));
        }

        if (_animator == null)
        {
            throw new InvalidOperationException("Animatorが破棄されています。");
        }

        if (_hasHorizontalX)
        {
            _animator.SetFloat(_horizontalXHash, _horizontalSpeed.x, _animatorParams.Damping, deltaTime);
        }

        if (_hasHorizontalZ)
        {
            _animator.SetFloat(_horizontalZHash, _horizontalSpeed.y, _animatorParams.Damping, deltaTime);
        }
    }
}
