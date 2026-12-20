using UnityEngine;

public class EnemyAttackState : BaseEnemyState {
    // Animatorが攻撃ステートへ入るまでの待機上限（秒）。超えたらIdleへフォールバックする。
    private const float ATTACK_STATE_ENTRY_TIMEOUT = 2.0f;
    private const string ATTACK_STATE_TAG = "Attacks";
    private AttackStepData _stepData = default;
    private readonly EnemyAnimator _animator = default;

    // 現在の攻撃ステップに対応するAnimatorステートへの入場状況。
    private bool _hasEnteredAttackState = false;

    // 攻撃ステートへの入場を待機している時間。
    private float _attackStateEntryWaitTime;


    public EnemyAttackState(EnemyContext context, EnemyStateFactory stateFactory) 
        : base(context, stateFactory) {
    }

    public override void OnEnter() {
        
    }

    protected override BaseEnemyState OnStateUpdate(float deltaTime) {
        if (_stepData == null) {
            return _stateFactory.GetState(EnemyState.Idle);
        }

        ////AnimatorStateInfo stateInfo = _animator.GetAnimatorStateInfo();
        //bool isCurrentStepState = stateInfo.shortNameHash == _stepData.StateHash;
        //bool isInTransition = _animator.IsInTransition();

        // 遷移先が攻撃ステートかどうかを確認する。
        //AnimatorStateInfo nextStateInfo = isInTransition
        //    ? _animator.GetNextAnimatorStateInfo()
        //    : default;

        //bool isNextAttackState = isInTransition
        //    && nextStateInfo.IsTag(ATTACK_STATE_TAG);

        //// 現在の攻撃ステップにまだ入っていない場合は、Animatorの遷移を待つ。
        //// スクリプト側のコンボ遷移がAnimator側より早いため、次段開始後しばらくは
        //// Animatorが前段のままという期間が正常に存在する。
        //if (!_hasEnteredAttackState) {
        //    if (isCurrentStepState) {
        //        _hasEnteredAttackState = true;
        //    }
        //    else {
        //        // Animatorが攻撃ステートへ入らない場合の脱出条件。
        //        if (!float.IsNaN(deltaTime) && !float.IsInfinity(deltaTime)
        //            && deltaTime > 0.0f) {
        //            _attackStateEntryWaitTime += deltaTime;
        //        }

        //        if (_attackStateEntryWaitTime >= ATTACK_STATE_ENTRY_TIMEOUT) {
        //            return _stateFactory.GetState(EnemyState.Idle);
        //        }

        //        return this;
        //    }
        //}

        //// 攻撃ステートからLocomotionなどへ遷移する場合は、遷移中でも脱出する。
        //// ここで待つと、遷移完了後に終了判定へ到達できずAttackStateに残留する。
        //if (isInTransition && !isNextAttackState) {
        //    return _stateFactory.GetState(EnemyState.Idle);
        //}

        //// コンボ段階の切り替え中は、次の攻撃ステートへの遷移を待つ。
        //if (!isCurrentStepState) {
        //    if (!isNextAttackState) {
        //        return _stateFactory.GetState(EnemyState.Idle);
        //    }

        //    return this;
        //}

        //// 攻撃ステート間の遷移中は、既存の攻撃処理を行わない。
        //if (isInTransition) {
        //    return this;
        //}

        //float normalizedTime = stateInfo.normalizedTime;

        //if (_stepData.ActiveEnd >= normalizedTime && normalizedTime >= _stepData.ActiveStart) {
        //    //_context.Attack(_currentAttack);
        //}

        //// 再生終了時処理。
        //if (normalizedTime >= _stepData.StateEndTime) {
        //    return _stateFactory.GetState(EnemyState.Idle);
        //}

        return this;
    }
}