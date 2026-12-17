using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃状態です。</para>
/// <para>攻撃アニメーションの再生位置に合わせて、攻撃判定、コンボ入力受付、次段への遷移を行います。</para>
/// </summary>
public sealed class PlayerAttackState : BasePlayerState
{
    // Animatorが攻撃ステートへ入るまでの待機上限（秒）。超えたらIdleへフォールバックする。
    private const float ATTACK_STATE_ENTRY_TIMEOUT = 2.0f;
    private const string ATTACK_STATE_TAG = "Attacks";

    private readonly InputBuffer _inputBuffer;
    private readonly PlayerAnimator _animator;
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly AttackStepData _firstAttack;

    private PlayerAttack _currentAttack;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;
    private AttackStepData _stepData;
    private bool _shouldNextCombo;

    // 現在の攻撃ステップに対応するAnimatorステートへの入場状況。
    private bool _hasEnteredAttackState;

    // 攻撃ステートへの入場を待機している時間。
    private float _attackStateEntryWaitTime;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <param name="animator">攻撃アニメーションの制御と再生位置の取得。</param>
    /// <param name="inputBuffer">入力バッファ。</param>
    /// <param name="firstAttack">コンボの最初の攻撃ステップ。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAttackDataFactory attackDataFactory, PlayerAnimator animator,
        InputBuffer inputBuffer, AttackStepData firstAttack)
        : base(context, stateFactory)
    {
        _attackDataFactory = attackDataFactory
            ?? throw new ArgumentNullException(nameof(attackDataFactory));

        if (animator == null)
        {
            throw new ArgumentNullException(nameof(animator));
        }

        _animator = animator;
        _inputBuffer = inputBuffer ?? throw new ArgumentNullException(nameof(inputBuffer));
        _firstAttack = firstAttack;
    }

    /// <summary>
    /// <para>コンボの最初の攻撃を開始します。</para>
    /// </summary>
    public override void OnEnter()
    {
        StartAttack(_firstAttack);
    }

    /// <summary>
    /// <para>攻撃アニメーションの再生位置に応じて、判定、コンボ受付、遷移を行います。</para>
    /// <para>Animatorとの同期が失われた場合は、Idleへフォールバックします。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        if (_stepData == null)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        AnimatorStateInfo stateInfo = _animator.GetAnimatorStateInfo();
        bool isCurrentStepState = stateInfo.shortNameHash == _stepData.StateHash;
        bool isInTransition = _animator.IsInTransition();

        // 遷移先が攻撃ステートかどうかを確認する。
        AnimatorStateInfo nextStateInfo = isInTransition
            ? _animator.GetNextAnimatorStateInfo()
            : default;

        bool isNextAttackState = isInTransition
            && nextStateInfo.IsTag(ATTACK_STATE_TAG);

        // 現在の攻撃ステップにまだ入っていない場合は、Animatorの遷移を待つ。
        // スクリプト側のコンボ遷移がAnimator側より早いため、次段開始後しばらくは
        // Animatorが前段のままという期間が正常に存在する。
        if (!_hasEnteredAttackState)
        {
            if (isCurrentStepState)
            {
                _hasEnteredAttackState = true;
            }
            else
            {
                // Animatorが攻撃ステートへ入らない場合の脱出条件。
                if (!float.IsNaN(deltaTime) && !float.IsInfinity(deltaTime)
                    && deltaTime > 0.0f)
                {
                    _attackStateEntryWaitTime += deltaTime;
                }

                if (_attackStateEntryWaitTime >= ATTACK_STATE_ENTRY_TIMEOUT)
                {
                    return _stateFactory.GetPlayerState(PlayerState.Idle);
                }

                return this;
            }
        }

        // 攻撃ステートからLocomotionなどへ遷移する場合は、遷移中でも脱出する。
        // ここで待つと、遷移完了後に終了判定へ到達できずAttackStateに残留する。
        if (isInTransition && !isNextAttackState)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        // コンボ段階の切り替え中は、次の攻撃ステートへの遷移を待つ。
        if (!isCurrentStepState)
        {
            if (!isNextAttackState)
            {
                return _stateFactory.GetPlayerState(PlayerState.Idle);
            }

            return this;
        }

        // 攻撃ステート間の遷移中は、既存の攻撃処理を行わない。
        if (isInTransition)
        {
            return this;
        }

        float normalizedTime = stateInfo.normalizedTime;

        // コンボ入力の受付。
        if (_stepData.CombEnd >= normalizedTime && normalizedTime >= _stepData.CombStart
            && _context.ShouldAttack)
        {
            _shouldNextCombo = true;
        }

        UpdateAttackPhase(normalizedTime);

        if (_stepData.ActiveEnd >= normalizedTime && normalizedTime >= _stepData.ActiveStart)
        {
            _context.Attack(_currentAttack);
        }

        // 回避キャンセルの確認。
        if (normalizedTime >= _stepData.CancelStart && _context.ShouldDodge)
        {
            return _stateFactory.GetPlayerState(PlayerState.Dodge);
        }

        if (normalizedTime >= _stepData.ComboTransitionTime
            && _shouldNextCombo && _stepData.ShouldNext(out AttackStepData nextStepData))
        {
            StartAttack(nextStepData);
            return this;
        }

        // 再生終了時処理。
        if (normalizedTime >= _stepData.StateEndTime)
        {
            if (_shouldNextCombo && _stepData.ShouldNext(out nextStepData))
            {
                StartAttack(nextStepData);
            }
            else
            {
                return _stateFactory.GetPlayerState(PlayerState.Idle);
            }
        }

        return this;
    }

    /// <summary>
    /// <para>攻撃状態から出るときに呼ばれます。</para>
    /// </summary>
    public override void OnExit()
    {
        _context.SetNextAttack();
    }

    /// <summary>
    /// <para>指定した攻撃ステップのアニメーションを再生し、攻撃データを差し替えます。</para>
    /// <para>新しいステップへのAnimatorの入場確認も最初から行います。</para>
    /// </summary>
    /// <param name="attackStepData">開始する攻撃ステップ。nullの場合は何もしません。</param>
    private void StartAttack(AttackStepData attackStepData)
    {
        if (attackStepData == null)
        {
            _stepData = null;
            return;
        }
        _context.ClearOverHitGuard();
        _stepData = attackStepData;
        _currentAttack = attackStepData.AttackType;
        _animator.SetPlayerAttack(_currentAttack);
        _inputBuffer.ClearBuffer(PlayerInput.Attack);
        _shouldNextCombo = false;
        _hasEnteredAttackState = false;
        _attackStateEntryWaitTime = 0.0f;
    }

    /// <summary>
    /// <para>再生位置に応じて攻撃フェーズを更新します。</para>
    /// </summary>
    /// <param name="normalizedTime">攻撃アニメーションの再生位置（0から1）。</param>
    private void UpdateAttackPhase(float normalizedTime)
    {
        PlayerAttackPhase nextPhase = normalizedTime < _stepData.CancelStart
            ? PlayerAttackPhase.MoveInputReception
            : _attackPhase;

        if (nextPhase == _attackPhase)
        {
            return;
        }

        _attackPhase = nextPhase;
    }
}
