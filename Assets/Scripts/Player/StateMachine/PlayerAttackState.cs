using UnityEngine;

public class PlayerAttackState : BasePlayerState {
    /// <summary>
    /// Stateが始まった時間
    /// この時間を基準に時間を測る
    /// </summary>
    private float _stateStartTime = 0.0f;

    /// <summary>
    /// 現在のAttackDataを格納する
    /// ダメージ、
    /// 硬直時間、攻撃入力受付時間、移動受付時間、State終了時間
    /// などを参照する
    /// </summary>
    private PlayerAttackData _attackData = default;

    private readonly PlayerAttackDataFactory _attackDataFactory = default;
    private readonly InputBuffer _inputBuffer = default;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;

    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAttackDataFactory attackDataFactory, InputBuffer inputBuffer)
        : base(context, stateFactory) {
        _attackDataFactory = attackDataFactory;
        _inputBuffer = inputBuffer;
    }

    /// <summary>
    /// ここで_combat.Attack(_context.CurrentAttack)を実行
    /// 攻撃後、CurrentAttackを次のコンボにセットしする
    /// </summary>
    public override void OnEnter() {
        _context.Attack();

        _attackData = _attackDataFactory.GetAttackData(_context.CurrentAttack);
        Debug.Log("CurrentConbo" + _context.CurrentAttack);

        _inputBuffer.ClearBuffer(PlayerInput.Attack);

        _stateStartTime = Time.time;
    }

    /// <summary>
    /// 攻撃後の時間を測り、硬直時間を経過しきったらIdleへ戻る
    /// 硬直時間内に攻撃入力があったら新しくAttackStateへEntryする
    /// イメージ
    /// ---完全硬直時間--->---攻撃入力受付時間--->移動受付時間--->---State終了(Exit)
    /// </summary>
    /// <returns></returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        float elapsedTime = Time.time - _stateStartTime;

        switch(_attackPhase) {
            case PlayerAttackPhase.Recovery:
                if(_attackData.StiffeningTime < elapsedTime) {
                    _attackPhase = PlayerAttackPhase.AttackInputReception;
                }
                break;
            case PlayerAttackPhase.AttackInputReception:
                if(_context.ShouldAttack) {
                    _context.SetNextAttack();
                    return _stateFactory.GetPlaeyrState(PlayerState.Attack);
                }

                if(_attackData.AttackInputReceptionTime < elapsedTime) {
                    _attackPhase = PlayerAttackPhase.MoveInputReception;
                }
                break;
            case PlayerAttackPhase.MoveInputReception:
                if (_context.ShouldAttack) {
                    _context.SetNextAttack();
                    return _stateFactory.GetPlaeyrState(PlayerState.Attack);
                }

                if(_context.ShouldMove) {
                    return _stateFactory.GetPlaeyrState(PlayerState.Move);
                }

                if(_attackData.MoveInputReceptionTime < elapsedTime) {
                    _attackPhase = PlayerAttackPhase.StateEnd;
                }
                break;
            case PlayerAttackPhase.StateEnd:
                return _stateFactory.GetPlaeyrState(PlayerState.Idle);
        }

        return this;
    }

    public override void OnExit() {

    }
}