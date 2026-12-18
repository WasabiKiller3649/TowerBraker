using UnityEngine;

public class EnemyAnimator : MonoBehaviour {
    [SerializeField] private EnemyAnimatorParams _animatorParams;
    [SerializeField]  private Animator _animator = default;

    private float _horizontalSpeed = 0.0f;
    private EnemyAttackType _currentAttack = default;

    /// <summary>
    /// <para>Animatorパラメーターの有無を初期化時に確認します。</para>
    /// </summary>
    private void Awake() {
        if (_animator == null || _animatorParams == null) {
            Debug.LogError("AnimatorまたはAnimatorParamsが設定されていません。", this);
            return;
        }
    }

    /// <summary>
    /// <para>速度割合と攻撃種別をAnimatorへ反映します。</para>
    /// </summary>
    private void LateUpdate() {
        UpdateAnimator(Time.deltaTime);
    }

    /// <summary>
    /// <para>攻撃アニメーションの種別を設定し、攻撃トリガーを発火します。</para>
    /// </summary>
    /// <param name="attackData">発生した攻撃のコンボ段階。</param>
    public void SetAttackType(EnemyAttackData attackData) {

        // 攻撃イベントの購読側で例外を出すと攻撃処理自体が中断するため、未設定の場合は何もしない。
        if (_animator == null || _animatorParams == null) {
            return;
        }

        // トリガーが消費される前に攻撃種別が反映されるよう、種別とトリガーを同時に設定する。
        _currentAttack = attackData.AttackType;
    }

    /// <summary>
    /// <para>レイヤー0の現在のステート情報を取得します。</para>
    /// </summary>
    /// <returns>現在のステート情報。Animator未設定の場合は既定値です。</returns>
    public AnimatorStateInfo GetAnimatorStateInfo() {
        return _animator != null ? _animator.GetCurrentAnimatorStateInfo(0) : default;
    }

    /// <summary>
    /// <para>指定したレイヤーがアニメーション遷移中かどうかを取得します。</para>
    /// </summary>
    /// <param name="layerIndex">確認するレイヤーの番号。</param>
    /// <returns>遷移中の場合は true。Animator未設定の場合は false です。</returns>
    public bool IsInTransition(int layerIndex = 0) {
        return _animator != null && _animator.IsInTransition(layerIndex);
    }

    /// <summary>
    /// <para>速度割合と攻撃種別をAnimatorへ反映します。Animator自体は進めません。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public void UpdateAnimator(float deltaTime) {
        if (_animator == null || _animatorParams == null
            || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f) {
            return;
        }

        float damping = _animatorParams.Damping;

        _animator.SetFloat(_animatorParams.SpeedHash, _horizontalSpeed, damping, deltaTime);

        _animator.SetInteger(_animatorParams.AttackTypeHash, (int)_currentAttack);
        _animator.SetTrigger(_animatorParams.AttackTriggerHash);
    }

    /// <summary>
    /// <para>水平方向の速度割合を設定します。</para>
    /// </summary>
    /// <param name="speed">水平方向の速度割合。</param>
    public void SetHorizontalSpeed(float speed) {
        _horizontalSpeed = speed;
    }

    /// <summary>
    /// <para>指定したレイヤーの遷移先ステート情報を取得します。</para>
    /// <para>Animatorが未設定、または遷移中でない場合は既定値を返します。</para>
    /// </summary>
    /// <param name="layerIndex">確認するレイヤーの番号。</param>
    /// <returns>遷移先のステート情報。取得できない場合は既定値です。</returns>
    public AnimatorStateInfo GetNextAnimatorStateInfo(int layerIndex = 0) {
        return _animator != null && _animator.IsInTransition(layerIndex)
            ? _animator.GetNextAnimatorStateInfo(layerIndex)
            : default;
    }
}