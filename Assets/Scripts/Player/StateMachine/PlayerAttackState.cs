using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃状態です。</para>
/// <para>攻撃アニメーションの再生位置に合わせて、攻撃判定、コンボ入力受付、次段への遷移を行います。</para>
/// </summary>
public sealed class PlayerAttackState : BasePlayerState
{
    private readonly InputBuffer _inputBuffer;
    private readonly PlayerAnimator _animator;
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly AttackStepData _firstAttack;

    private PlayerAttack _currentAttack;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;
    private AttackStepData _stepData;
    private bool _shouldNextCombo;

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

        // 遷移中や別のアニメーションステートでは判定しない。
        if (_animator.IsInTransition() || stateInfo.shortNameHash != _stepData.StateHash)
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
    /// </summary>
    /// <param name="attackStepData">開始する攻撃ステップ。nullの場合は何もしません。</param>
    private void StartAttack(AttackStepData attackStepData)
    {
        if (attackStepData == null)
        {
            _stepData = null;
            return;
        }

        _stepData = attackStepData;
        _currentAttack = attackStepData.AttackType;
        _animator.SetPlayerAttack(_currentAttack);
        _inputBuffer.ClearBuffer(PlayerInput.Attack);
        _shouldNextCombo = false;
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
