using System;
using R3;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃状態です。</para>
/// <para>攻撃アニメーション側の通知で、攻撃判定、攻撃入力受付、移動入力受付、状態終了の順にフェーズを進めます。</para>
/// </summary>
public sealed class PlayerAttackState : BasePlayerState
{
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly InputBuffer _inputBuffer;
    private readonly PlayerAnimator _animator;
    private readonly CompositeDisposable _disposables;

    private IAttackPhaseNotifier _attackPhaseNotifier;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;
    private float _stateStartTime;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <param name="inputBuffer">入力バッファ。</param>
    /// <param name="animator">攻撃アニメーションとフェーズ通知の取得元。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAttackDataFactory attackDataFactory, InputBuffer inputBuffer,
        PlayerAnimator animator)
        : base(context, stateFactory)
    {
        _attackDataFactory = attackDataFactory
            ?? throw new ArgumentNullException(nameof(attackDataFactory));
        _inputBuffer = inputBuffer ?? throw new ArgumentNullException(nameof(inputBuffer));
        _animator = animator ?? throw new ArgumentNullException(nameof(animator));
        _disposables = new CompositeDisposable();
    }

    /// <summary>
    /// <para>現在のコンボ段階の攻撃アニメーションを開始し、フェーズ通知を購読します。</para>
    /// </summary>
    public override void OnEnter()
    {
        // コンボで再入した場合も硬直から始まるよう、フェーズを戻す。
        _attackPhase = PlayerAttackPhase.Recovery;

        PlayerAttack attackType = _context.CurrentAttack;
        _attackPhaseNotifier = _animator.GetAttackAnimationState(attackType);
        _animator.SetPlayerAttack(attackType);

        _inputBuffer.ClearBuffer(PlayerInput.Attack);

        if (_attackPhaseNotifier == null)
        {
            // 通知元が無いとフェーズが進まず固まるため、次回更新で待機へ戻す。
            _attackPhase = PlayerAttackPhase.StateEnd;
        }
        else
        {
            SubscribeNotifier();
        }

        _stateStartTime = Time.time;
    }

    /// <summary>
    /// <para>攻撃フェーズの通知を購読します。</para>
    /// </summary>
    private void SubscribeNotifier()
    {
        _attackPhaseNotifier.OnAttackCast
            .Subscribe(_ => _context.Attack())
            .AddTo(_disposables);

        _attackPhaseNotifier.OnReceptionAttack
            .Subscribe(_ => _attackPhase = PlayerAttackPhase.AttackInputReception)
            .AddTo(_disposables);

        _attackPhaseNotifier.OnReceptionMove
            .Subscribe(_ => _attackPhase = PlayerAttackPhase.MoveInputReception)
            .AddTo(_disposables);

        _attackPhaseNotifier.OnStateEnd
            .Subscribe(_ => _attackPhase = PlayerAttackPhase.StateEnd)
            .AddTo(_disposables);
    }

    /// <summary>
    /// <para>フェーズに応じて次の攻撃、移動、待機へ遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        switch (_attackPhase)
        {
            case PlayerAttackPhase.Recovery:
                break;

            case PlayerAttackPhase.AttackInputReception:
                if (_context.ShouldAttack)
                {
                    return _stateFactory.GetPlayerState(PlayerState.Attack);
                }

                break;

            case PlayerAttackPhase.MoveInputReception:
                if (_context.ShouldAttack)
                {
                    return _stateFactory.GetPlayerState(PlayerState.Attack);
                }

                if (_context.ShouldMove)
                {
                    return _stateFactory.GetPlayerState(PlayerState.Move);
                }

                break;

            case PlayerAttackPhase.StateEnd:
                return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        return this;
    }

    /// <summary>
    /// <para>フェーズ通知の購読を解除し、コンボ段階を次へ進めます。</para>
    /// </summary>
    public override void OnExit()
    {
        _disposables.Dispose();
        _context.SetNextAttack();
        _attackPhaseNotifier?.Dispose();
        _attackPhaseNotifier = null;
    }
}
