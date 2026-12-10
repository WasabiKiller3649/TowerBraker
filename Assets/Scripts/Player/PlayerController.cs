using UnityEngine;

public class PlayerController : MonoBehaviour {
    [Header("Reference")]
    [SerializeField] private Transform _cameraTransform = default;

    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;

    private MoveContext _moveContext = default;
    private RotateContext _rotateContext = default;
    private PlayerMovemet _movement = default;
    private BaseAnimatorController _animatorController = default;
    private PlayerCombat _combat = default;
    private PlayerParams _playerParams = default;
    private IMoveApply _moveApply = default;
    private IVelocityProvider _velocityProvider = default;
    private IRotateApply _rotateApply = default;

    public PlayerController Initialize(MoveContext moveContext, RotateContext rotateContext, 
        PlayerCombat combat,
        PlayerMovemet movemet, BaseAnimatorController animatorController,
        IMoveApply moveApply, IVelocityProvider velocityProvider, 
        IRotateApply rotateApply) {
        _rotateContext = rotateContext;
        _moveApply = moveApply;
        _movement = movemet;
        _combat = combat;
        _moveContext = moveContext;
        _animatorController = animatorController;
        _velocityProvider = velocityProvider;
        _rotateApply = rotateApply;

        return this;
    }
    

    private void Update() {
        float deltaTime = Time.deltaTime;
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);

        Vector2 ratio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animatorController.SetHorizontalSpeed(ratio.sqrMagnitude);

        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, transform.rotation));
        _rotateApply.ApplyRotation(_rotateContext.ConsumeRotation());

        if(_inputReceiver.WasPressedAttack) {
            _combat.Attack(transform.position, transform.forward, _playerParams.AttackCastRadius, _playerParams.AttackRange);
        }
    }

    private void LateUpdate() {

        _animatorController.PlayAnimation(Time.deltaTime);
    }
}