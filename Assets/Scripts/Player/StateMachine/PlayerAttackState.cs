using UnityEngine;
using R3;

public class PlayerAttackState : BasePlayerState {
    private readonly InputBuffer _inputBuffer = default;

    // New
    private PlayerAttack _currentAttack = default;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;
    private AttackStepData _firstAttack = default;
    private AttackStepData _stepData = default;
    private readonly PlayerAnimator _animator = default;
    private readonly PlayerAttackDataFactory _attackDataFactory = default;
    private bool _shouldNextCombo = false;

    //public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory,
    //    PlayerAttackDataFactory attackDataFactory, InputBuffer inputBuffer,
    //    PlayerAnimator animator)
    //    : base(context, stateFactory) {
    //    _disposables = new CompositeDisposable();

    //    _attackDataFactory = attackDataFactory;
    //    _inputBuffer = inputBuffer;
    //    _animator = animator;
    //    Debug.Log("AttackStateCreate");
    //}

    public PlayerAttackState(PlayerContext context, PlayerStateFactory stateFactory, 
        PlayerAttackDataFactory attackDataFactory, PlayerAnimator animator, 
        InputBuffer inputBuffer, AttackStepData firstAttack)
        : base(context, stateFactory) {
        _attackDataFactory = attackDataFactory;
        _animator = animator;
        _inputBuffer = inputBuffer;
        _firstAttack = firstAttack;
    }

    /// <summary>
    /// ここで_combat.Attack(_context.CurrentAttack)を実行
    /// 攻撃後、CurrentAttackを次のコンボにセットしする
    /// </summary>
    public override void OnEnter() {
        //_inputBuffer.ClearBuffer(PlayerInput.Attack);

        // New
        StartAttack(_firstAttack);
    }

    /// <summary>
    /// 攻撃後の時間を測り、硬直時間を経過しきったらIdleへ戻る
    /// 硬直時間内に攻撃入力があったら新しくAttackStateへEntryする
    /// イメージ
    /// ---完全硬直時間--->---攻撃入力受付時間--->移動受付時間--->---State終了(Exit)
    /// </summary>
    /// <returns></returns>
    protected override BasePlayerState OnStateUpdate(float deltaTime) {
        // New 

        AnimatorStateInfo stateInfo = _animator.GetAnimatorStateInfo();

        // Transition中、別AnimationStateは判定しない
        if (_animator.IsInTransition() || (stateInfo.shortNameHash != _stepData.StateHash)) {
            return this;
        }

        float normalizedTime = stateInfo.normalizedTime;
        // コンボ入力の受付
        if(_stepData.CombEnd >= normalizedTime && normalizedTime >= _stepData.CombStart &&
            _context.ShouldAttack) {
            _shouldNextCombo = true;
        }

        // AttackPhaseの更新
        UpdateAttackPhase(normalizedTime);

        if(_stepData.ActiveEnd >= normalizedTime && normalizedTime >= _stepData.ActiveStart ) {
            _context.Attack(_currentAttack);
        }

        // 回避キャンセルの確認
        if(normalizedTime >= _stepData.CancelStart && _context.ShouldDodge) {
            return _stateFactory.GetPlaeyrState(PlayerState.Dodge);
        } 

        if(normalizedTime >= _stepData.ComboTransitionTime && 
            _shouldNextCombo && _stepData.ShouldNext(out AttackStepData stepData)) {
            StartAttack(stepData);
            return this;
        } 

        // 再生終了時処理
        if(normalizedTime >= _stepData.StateEndTime ) {
            // 次のコンボへ
            if(_shouldNextCombo && _stepData.ShouldNext(out stepData)) {
                StartAttack(stepData);
            }
            else { // AttackState終了
                return _stateFactory.GetPlaeyrState(PlayerState.Idle);
            }
        }
        Debug.Log("Phase" + _attackPhase);
        return this;
    }

    public override void OnExit() {
        _context.SetNextAttack();
    }

    /// <summary>
    /// Animationの再生、攻撃データの差し替え
    /// </summary>
    private void StartAttack(AttackStepData attackStepData) {
        _stepData = attackStepData;
        _currentAttack = attackStepData.AttackType;
        _animator.SetPlayerAttack(_currentAttack);
        _inputBuffer.ClearBuffer(PlayerInput.Attack);
        _shouldNextCombo = false;
    }

    private void UpdateAttackPhase(float normalizedTime) {
        PlayerAttackPhase nextPhase =
            normalizedTime < _stepData.CancelStart ? PlayerAttackPhase.MoveInputReception : _attackPhase;

        if(nextPhase == _attackPhase) {
            return;
        }

        _attackPhase = nextPhase;
    }
}