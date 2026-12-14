using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃状態です。</para>
/// <para>硬直時間、攻撃入力受付時間、移動入力受付時間の順にフェーズを進めます。</para>
/// </summary>
public sealed class PlayerAttackState : BasePlayerState
{
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly InputBuffer _inputBuffer;

    private float _stateStartTime;
    private PlayerAttackData _attackData;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <param name="inputBuffer">入力バッファ。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAttackDataFactory attackDataFactory, InputBuffer inputBuffer)
        : base(context, stateFactory)
    {
        _attackDataFactory = attackDataFactory
            ?? throw new ArgumentNullException(nameof(attackDataFactory));
        _inputBuffer = inputBuffer ?? throw new ArgumentNullException(nameof(inputBuffer));
    }

    /// <summary>
    /// <para>現在のコンボ段階で攻撃し、硬直フェーズから時間計測を開始します。</para>
    /// </summary>
    public override void OnEnter()
    {
        // コンボで再入した場合も硬直から始まるよう、フェーズを戻す。
        _attackPhase = PlayerAttackPhase.Recovery;

        _context.Attack();

        _attackData = _attackDataFactory.GetAttackData(_context.CurrentAttack);

        _inputBuffer.ClearBuffer(PlayerInput.Attack);

        _stateStartTime = Time.time;
    }

    /// <summary>
    /// <para>攻撃後の時間を測り、フェーズに応じて次の攻撃、移動、待機へ遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime)
    {
        if (_attackData == null)
        {
            return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        float elapsedTime = Time.time - _stateStartTime;

        switch (_attackPhase)
        {
            case PlayerAttackPhase.Recovery:
                if (_attackData.StiffeningTime < elapsedTime)
                {
                    _attackPhase = PlayerAttackPhase.AttackInputReception;
                }

                break;

            case PlayerAttackPhase.AttackInputReception:
                if (_context.ShouldAttack)
                {
                    _context.SetNextAttack();
                    return _stateFactory.GetPlayerState(PlayerState.Attack);
                }

                if (_attackData.AttackInputReceptionTime < elapsedTime)
                {
                    _attackPhase = PlayerAttackPhase.MoveInputReception;
                }

                break;

            case PlayerAttackPhase.MoveInputReception:
                if (_context.ShouldAttack)
                {
                    _context.SetNextAttack();
                    return _stateFactory.GetPlayerState(PlayerState.Attack);
                }

                if (_context.ShouldMove)
                {
                    return _stateFactory.GetPlayerState(PlayerState.Move);
                }

                if (_attackData.MoveInputReceptionTime < elapsedTime)
                {
                    _attackPhase = PlayerAttackPhase.StateEnd;
                }

                break;

            case PlayerAttackPhase.StateEnd:
                return _stateFactory.GetPlayerState(PlayerState.Idle);
        }

        return this;
    }
}
