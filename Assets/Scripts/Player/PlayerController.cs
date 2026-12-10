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
        PlayerCombat combat, PlayerParams param,
        PlayerMovemet movemet, BaseAnimatorController animatorController,
        IMoveApply moveApply, IVelocityProvider velocityProvider, 
        IRotateApply rotateApply) {
        _rotateContext = rotateContext;
        _moveApply = moveApply;
        _movement = movemet;
        _combat = combat;
        _playerParams = param;
        _moveContext = moveContext;
        _animatorController = animatorController;
        _velocityProvider = velocityProvider;
        _rotateApply = rotateApply;

        return this;
    }
    

    private void Update() {
        float deltaTime = Time.deltaTime;
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, transform.rotation));

        Vector2 ratio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animatorController.SetHorizontalSpeed(ratio.sqrMagnitude);

        //攻撃入力があった時、攻撃する
        if(_combat.IsAttacked) {
            _combat.UpdateElapsedTime(deltaTime);
        }
        else if (_inputReceiver.WasPressedAttack) {
            _combat.Attack(transform.position, transform.forward);
        }

        //攻撃のCoolTimeが終わっていたら移動可能
        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        if(!_combat.IsAttacked) {
            _rotateApply.ApplyRotation(rotation);
            _moveApply.Move(moveValue);
        }
    }

    private void LateUpdate() {

        _animatorController.PlayAnimation(Time.deltaTime);
    }
}