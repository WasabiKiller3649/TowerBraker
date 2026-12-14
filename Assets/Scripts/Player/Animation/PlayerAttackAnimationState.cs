using R3;
using UnityEngine;
using VContainer;

/// <summary>
/// 攻撃判定を出すタイミング、
/// 硬直時間
/// 移動受付時間
/// 次攻撃受付時間
/// などのタイミングを通知するクラス
/// </summary>
public class PlayerAttackAnimationState : StateMachineBehaviour, IAttackPhaseNotifier {
    public Observable<Unit> OnAttackCast => _onAttackCast;

    public Observable<Unit> OnReceptionMove => _onReceptionMove;

    public Observable<Unit> OnReceptionAttack => _onReceptionAttack;

    public Observable<Unit> OnStateEnd => _onStateEnd;
    public PlayerAttack AttackType => _attackType;

    [SerializeField] private PlayerAttack _attackType = default;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("攻撃判定を出すタイミング")] private float _attackCastTime = 0.0f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("硬直が解けるタイミング")] private float _recoveryTime = 0.0f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("攻撃入力を受け付けるタイミング")] private float _attackReceptionTime = 0.0f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("移動入力を受け付けるタイミング")] private float _moveReceptionTime = 0.0f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("Stateが終わるタイミング")] private float _stateEndTime = 0.0f;

    private Subject<Unit> _onAttackCast = default;
    private Subject<Unit> _onReceptionMove = default;
    private Subject<Unit> _onReceptionAttack = default;
    private Subject<Unit> _onStateEnd = default;

    private CompositeDisposable _disposables = default;
    private PlayerAttackPhase _attackPhase = PlayerAttackPhase.Recovery;

    public void Initialize() {
        _disposables = new CompositeDisposable();

        _onAttackCast = new Subject<Unit>().AddTo(_disposables);
        _onReceptionMove = new Subject<Unit>().AddTo(_disposables);
        _onReceptionAttack = new Subject<Unit>().AddTo(_disposables);
        _onStateEnd = new Subject<Unit>().AddTo(_disposables);
        _attackPhase = PlayerAttackPhase.Recovery;
    }

    public void Dispose() {
        _disposables.Dispose();
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex) {
        if(!stateInfo.IsTag("Attacks")) {
            return;
        }

        float normalizedTime = stateInfo.normalizedTime;

        switch(_attackPhase) {
            case PlayerAttackPhase.Recovery:
                if(normalizedTime >= _recoveryTime) {
                    _onReceptionAttack.OnNext(default);
                    _attackPhase = PlayerAttackPhase.AttackInputReception;
                }
                break;
            case PlayerAttackPhase.AttackInputReception:
                if (normalizedTime >= _attackReceptionTime) {
                    _onReceptionMove.OnNext(default);
                    _attackPhase = PlayerAttackPhase.MoveInputReception;
                }
                break;
            case PlayerAttackPhase.MoveInputReception:
                if (normalizedTime >= _moveReceptionTime) {
                    _onStateEnd.OnNext(default);
                    _attackPhase = PlayerAttackPhase.StateEnd;
                }
                break;
            case PlayerAttackPhase.StateEnd:
                _onStateEnd.OnNext(default);
                break;
        }

        if(normalizedTime >= _attackCastTime) {
            _onAttackCast.OnNext(default);
        }
    }
}