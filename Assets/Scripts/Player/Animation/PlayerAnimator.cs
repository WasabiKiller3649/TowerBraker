using UnityEngine;

/// <summary>
/// <para>プレイヤーのアニメーションを制御します。</para>
/// <para>Animatorの更新はAnimatorコンポーネント自体が行い、
/// ここではLateUpdateでパラメーターを反映するだけにします（二重更新の防止）。</para>
/// </summary>
public sealed class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private Animator _animator;
    [SerializeField] private PlayerAnimatorParams _animatorParams;

    private int _horizontalXHash;
    private bool _hasHorizontalX;
    private int _attackTriggerHash;
    private bool _hasAttackTrigger;
    private int _animatorAttackTypeHash;
    private bool _hasAnimatorAttackType;

    private float _horizontalSpeed;
    private PlayerAttack _currentAttackType = PlayerAttack.Attack1;

    /// <summary>
    /// <para>Animatorパラメーターの有無を初期化時に確認します。</para>
    /// </summary>
    private void Awake()
    {
        if (_animator == null || _animatorParams == null)
        {
            Debug.LogError("AnimatorまたはAnimatorParamsが設定されていません。", this);
            return;
        }

        // 未設定、またはAnimator Controllerに存在しないパラメーターは、
        // 毎フレーム警告を出さないよう初期化時に一度だけ報告して無効化する。
        _horizontalXHash = Animator.StringToHash(_animatorParams.HorizontalXName);
        _hasHorizontalX = HasParameter(_animator, _animatorParams.HorizontalXName, _horizontalXHash);
        _attackTriggerHash = Animator.StringToHash(_animatorParams.AttackTriggerName);
        _hasAttackTrigger = HasParameter(_animator, _animatorParams.AttackTriggerName, _attackTriggerHash);
        _animatorAttackTypeHash = Animator.StringToHash(_animatorParams.AnimatorAttackTypeName);
        _hasAnimatorAttackType = HasParameter(_animator, _animatorParams.AnimatorAttackTypeName,
            _animatorAttackTypeHash);

        if (!_hasHorizontalX)
        {
            Debug.LogError("Animatorの速度パラメーターが未設定、またはControllerに存在しません。", _animatorParams);
        }

        if (!_hasAttackTrigger || !_hasAnimatorAttackType)
        {
            Debug.LogError("Animatorの攻撃パラメーターが未設定、またはControllerに存在しません。", _animatorParams);
        }
    }

    /// <summary>
    /// <para>速度割合と攻撃種別をAnimatorへ反映します。</para>
    /// </summary>
    private void LateUpdate()
    {
        UpdateAnimator(Time.deltaTime);
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="speed">水平方向の速度割合。</param>
    public void SetHorizontalSpeed(float speed)
    {
        _horizontalSpeed = SanitizeFinite(speed);
    }

    /// <summary>
    /// <para>攻撃アニメーションの種別を設定し、攻撃トリガーを発火します。</para>
    /// </summary>
    /// <param name="attackType">発生した攻撃のコンボ段階。</param>
    public void SetPlayerAttack(PlayerAttack attackType)
    {
        _currentAttackType = attackType;

        // 攻撃イベントの購読側で例外を出すと攻撃処理自体が中断するため、未設定の場合は何もしない。
        if (_animator == null || _animatorParams == null)
        {
            return;
        }

        // トリガーが消費される前に攻撃種別が反映されるよう、種別とトリガーを同時に設定する。
        ApplyAttackType();

        if (_hasAttackTrigger)
        {
            _animator.SetTrigger(_attackTriggerHash);
        }
    }

    /// <summary>
    /// <para>速度割合と攻撃種別をAnimatorへ反映します。Animator自体は進めません。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public void UpdateAnimator(float deltaTime)
    {
        if (_animator == null || _animatorParams == null
            || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            return;
        }

        if (_hasHorizontalX)
        {
            _animator.SetFloat(_horizontalXHash, _horizontalSpeed, _animatorParams.Damping, deltaTime);
        }

        ApplyAttackType();
    }

    /// <summary>
    /// <para>現在のコンボ段階に対応する攻撃種別パラメーターを設定します。</para>
    /// <para>対応が未設定のコンボ段階では例外を出さず、設定を省略します。</para>
    /// </summary>
    private void ApplyAttackType()
    {
        if (!_hasAnimatorAttackType)
        {
            return;
        }

        if (_animatorParams.TryGetAnimatorAttackType(_currentAttackType, out int animatorAttackType))
        {
            _animator.SetInteger(_animatorAttackTypeHash, animatorAttackType);
        }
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

    /// <summary>
    /// <para>指定したコンボ段階に対応する攻撃アニメーションの通知元を取得し、初期化します。</para>
    /// </summary>
    /// <param name="attackType">発生した攻撃のコンボ段階。</param>
    /// <returns>対応する通知元。Animator未設定、または対応するStateが無い場合はnullです。</returns>
    public PlayerAttackAnimationState GetAttackAnimationState(PlayerAttack attackType)
    {
        if (_animator == null)
        {
            Debug.LogError("Animatorが設定されていません。", this);
            return null;
        }

        PlayerAttackAnimationState[] states = _animator.GetBehaviours<PlayerAttackAnimationState>();

        foreach (PlayerAttackAnimationState state in states)
        {
            if (state.AttackType == attackType)
            {
                state.Initialize();
                return state;
            }
        }

        Debug.LogError($"攻撃種別 {attackType} に対応するPlayerAttackAnimationStateがありません。", this);
        return null;
    }

    /// <summary>
    /// <para>指定したレイヤーがアニメーション遷移中かどうかを取得します。</para>
    /// </summary>
    /// <param name="layerIndex">確認するレイヤーの番号。</param>
    /// <returns>遷移中の場合は true。Animator未設定の場合は false です。</returns>
    public bool IsInTransition(int layerIndex = 0)
    {
        return _animator != null && _animator.IsInTransition(layerIndex);
    }

    /// <summary>
    /// <para>現在のステートが指定したハッシュと一致するかどうかを取得します。</para>
    /// </summary>
    /// <param name="stateHash">比較するステート名のハッシュ。</param>
    /// <returns>一致する場合は true。Animator未設定の場合は false です。</returns>
    public bool CompareState(int stateHash)
    {
        return _animator != null && GetAnimatorStateInfo().shortNameHash == stateHash;
    }

    /// <summary>
    /// <para>レイヤー0の現在のステート情報を取得します。</para>
    /// </summary>
    /// <returns>現在のステート情報。Animator未設定の場合は既定値です。</returns>
    public AnimatorStateInfo GetAnimatorStateInfo()
    {
        return _animator != null ? _animator.GetCurrentAnimatorStateInfo(0) : default;
    }

    /// <summary>
    /// <para>指定したレイヤーの遷移先ステート情報を取得します。</para>
    /// <para>Animatorが未設定、または遷移中でない場合は既定値を返します。</para>
    /// </summary>
    /// <param name="layerIndex">確認するレイヤーの番号。</param>
    /// <returns>遷移先のステート情報。取得できない場合は既定値です。</returns>
    public AnimatorStateInfo GetNextAnimatorStateInfo(int layerIndex = 0)
    {
        return _animator != null && _animator.IsInTransition(layerIndex)
            ? _animator.GetNextAnimatorStateInfo(layerIndex)
            : default;
    }
}
