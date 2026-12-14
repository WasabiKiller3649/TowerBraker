using UnityEngine;
using R3;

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
    //private PlayerAttackData _attackData = default;

    /// <summary>
    /// 攻撃判定を出すタイミングや、攻撃入力受付のタイミングなどを通知する
    /// </summary>
    private IAttackPhaseNotifier _attackPhaseNotifier = default;

    private readonly PlayerAttackDataFactory _attackDataFactory = default;
    private readonly InputBuffer _inputBuffer = default;
    private readonly PlayerAnimator _animator = default;
    private readonly CompositeDisposable _disposables = default;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;

    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAttackDataFactory attackDataFactory, InputBuffer inputBuffer,
        PlayerAnimator animator)
        : base(context, stateFactory) {
        _disposables = new CompositeDisposable();

        _attackDataFactory = attackDataFactory;
        _inputBuffer = inputBuffer;
        _animator = animator;
        Debug.Log("AttackStateCreate");
    }

    /// <summary>
    /// ここで_combat.Attack(_context.CurrentAttack)を実行
    /// 攻撃後、CurrentAttackを次のコンボにセットしする
    /// </summary>
    public override void OnEnter() {
        PlayerAttack attackType = _context.CurrentAttack;
        _attackPhaseNotifier = _animator.GetAttackAnimationState(attackType);
        _animator.SetPlayerAttack(attackType);
        Debug.Log("CurrentConbo" + _context.CurrentAttack);

        _inputBuffer.ClearBuffer(PlayerInput.Attack);

        SubscribeNotifier();

        _stateStartTime = Time.time;
    }

    /// <summary>
    /// AttackPhaseが変わるタイミングを取得し購読
    /// </summary>
    private void SubscribeNotifier() {
        _attackPhaseNotifier.OnAttackCast
            .Take(1)
            .Subscribe(value => {
                _context.Attack();
            }).AddTo(_disposables);

        _attackPhaseNotifier.OnReceptionAttack
            .Take(1)
            .Subscribe(value => {
                _attackPhase = PlayerAttackPhase.AttackInputReception;
            }).AddTo(_disposables);

        _attackPhaseNotifier.OnReceptionMove
            .Take(1)
            .Subscribe(value => {
                _attackPhase = PlayerAttackPhase.MoveInputReception;
            }).AddTo(_disposables);

        _attackPhaseNotifier.OnStateEnd
            .Take(1)
            .Subscribe(value => {
                Debug.Log("End");
                _attackPhase = PlayerAttackPhase.StateEnd;
            }).AddTo(_disposables);
    }

    /// <summary>
    /// 攻撃後の時間を測り、硬直時間を経過しきったらIdleへ戻る
    /// 硬直時間内に攻撃入力があったら新しくAttackStateへEntryする
    /// イメージ
    /// ---完全硬直時間--->---攻撃入力受付時間--->移動受付時間--->---State終了(Exit)
    /// </summary>
    /// <returns></returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        switch(_attackPhase) {
            case PlayerAttackPhase.Recovery:
                break;
            case PlayerAttackPhase.AttackInputReception:
                if(_context.ShouldAttack) {
                    return _stateFactory.GetPlaeyrState(PlayerState.Attack);
                }
                break;
            case PlayerAttackPhase.MoveInputReception:
                if (_context.ShouldAttack) {
                    return _stateFactory.GetPlaeyrState(PlayerState.Attack);
                }

                if(_context.ShouldMove) {
                    return _stateFactory.GetPlaeyrState(PlayerState.Move);
                }
                break;
            case PlayerAttackPhase.StateEnd:
                return _stateFactory.GetPlaeyrState(PlayerState.Idle);
        }
        Debug.Log(_attackPhase);

        return this;
    }

    public override void OnExit() {
        _disposables.Dispose();
        _context.SetNextAttack();
        _attackPhaseNotifier.Dispose();
    }
}