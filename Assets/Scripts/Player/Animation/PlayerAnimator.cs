using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーのアニメーションを制御します。</para>
/// </summary>
public sealed class PlayerAnimator : BaseAnimatorController
{
    private readonly AnimatorParams _animatorParams;
    private readonly int _horizontalXHash;
    private readonly bool _hasHorizontalX;
    private readonly int _attackTriggerHash;
    private readonly bool _hasAttackTrigger;
    private readonly int _animatorAttackTypeHash;
    private readonly bool _hasAnimatorAttackType;

    private float _horizontalSpeed;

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

        // 未設定、またはAnimator Controllerに存在しないパラメーターは、
        // 毎フレーム警告を出さないよう初期化時に一度だけ報告して無効化する。
        _horizontalXHash = Animator.StringToHash(animatorParams.HorizontalXName);
        _hasHorizontalX = HasParameter(animator, animatorParams.HorizontalXName, _horizontalXHash);
        _attackTriggerHash = Animator.StringToHash(animatorParams.AttackTriggerName);
        _hasAttackTrigger = HasParameter(animator, animatorParams.AttackTriggerName, _attackTriggerHash);
        _animatorAttackTypeHash = Animator.StringToHash(animatorParams.AnimatorAttackTypeName);
        _hasAnimatorAttackType = HasParameter(animator, animatorParams.AnimatorAttackTypeName,
            _animatorAttackTypeHash);

        if (!_hasHorizontalX)
        {
            Debug.LogError("Animatorの速度パラメーターが未設定、またはControllerに存在しません。", animatorParams);
        }

        if (!_hasAttackTrigger || !_hasAnimatorAttackType)
        {
            Debug.LogError("Animatorの攻撃パラメーターが未設定、またはControllerに存在しません。", animatorParams);
        }
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="speed">水平方向の速度割合。</param>
    public override void SetHorizontalSpeed(float speed)
    {
        _horizontalSpeed = SanitizeFinite(speed);
    }

    /// <summary>
    /// <para>攻撃アニメーションの種別を設定し、攻撃トリガーを発火します。</para>
    /// </summary>
    /// <param name="attackType">発生した攻撃のコンボ段階。</param>
    public void SetPlayerAttack(PlayerAttack attackType)
    {
        // 攻撃イベントの購読側で例外を出すと攻撃処理自体が中断するため、破棄済みの場合は何もしない。
        if (_animator == null)
        {
            return;
        }

        // トリガーが消費される前に攻撃種別が反映されるよう、種別とトリガーを同時に設定する。
        if (_hasAnimatorAttackType
            && _animatorParams.TryGetAnimatorAttackType(attackType, out int animatorAttackType))
        {
            _animator.SetInteger(_animatorAttackTypeHash, animatorAttackType);
        }

        if (_hasAttackTrigger)
        {
            _animator.SetTrigger(_attackTriggerHash);
        }
    }

    /// <summary>
    /// <para>速度割合をAnimatorへ反映し、アニメーションを進めます。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public override void UpdateAnimator(float deltaTime)
    {
        // LateUpdateから毎フレーム呼ばれるため、破棄済みや不正な経過時間では例外を出さずに何もしない。
        if (_animator == null || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            return;
        }

        if (_hasHorizontalX)
        {
            _animator.SetFloat(_horizontalXHash, _horizontalSpeed, _animatorParams.Damping, deltaTime);
        }

        // 更新タイミングを速度反映の直後に固定するため手動で進める。
        // 二重に進まないよう、Animatorコンポーネント自体は無効化されている前提とする。
        _animator.Update(deltaTime);
    }

    /// <summary>
    /// <para>指定したパラメーターがAnimator Controllerに存在するか確認します。</para>
    /// </summary>
    /// <param name="animator">確認対象のAnimator。</param>
    /// <param name="parameterName">パラメーター名。</param>
    /// <param name="parameterHash">パラメーター名のハッシュ。</param>
    /// <returns>名前が設定され、Controllerに存在する場合は true。</returns>
    private static bool HasParameter(Animator animator, string parameterName, int parameterHash)
    {
        if (string.IsNullOrEmpty(parameterName) || animator.runtimeAnimatorController == null)
        {
            return false;
        }

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == parameterHash)
            {
                return true;
            }
        }

        return false;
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
}
