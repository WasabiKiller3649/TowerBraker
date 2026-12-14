using VContainer;
using UnityEngine;

/// <summary>
/// Player内で共通して扱うデータや状態を保持する
/// </summary>
public class PlayerContext {
    private readonly PlayerInputProvider _inputProvider = default;
    private readonly Transform _transform = default;
    private readonly PlayerCombat _combat = default;
    private readonly MoveContext _moveContext = default;
    private readonly RotateContext _rotateContext = default;
    private readonly IMoveApply _moveApply = default;
    private readonly IRotateApply _rotateApply = default;
    private PlayerAttack _currentAttackCombo = PlayerAttack.Attack1;

    public PlayerContext(PlayerInputProvider inputProvider, 
        [Key(PlayerKey.PlayerTransform)] Transform transform,
        PlayerCombat combat, RotateContext rotateContext,
        MoveContext moveContext, 
        IMoveApply moveApply, IRotateApply rotateApply) {
        _inputProvider = inputProvider;
        _transform = transform;
        _combat = combat;
        _moveApply = moveApply;
        _rotateApply = rotateApply;
        _moveContext = moveContext;
        _rotateContext = rotateContext;
    }

    public bool ShouldAttack => _inputProvider.ExitsAttackInput();
    public Vector2 MoveInput => _inputProvider.ExitsMoveInput(out Vector2 moveInput) ? moveInput : Vector2.zero;
    public bool ShouldMove => MoveInput.sqrMagnitude > PlayerConstants.MOVE_INPUT_THRESHOLD;
    public Quaternion Rotation => _transform.rotation;
    public PlayerAttack CurrentAttack => _currentAttackCombo;
    public bool ShouldDodge => _inputProvider.ExitsDodgeInput();
    public Vector3 Forward => _transform.forward;

    public void Attack() {
        _combat.Attack(_currentAttackCombo);
    }

    /// <summary>
    /// 攻撃コンボを次の段階に進める
    /// </summary>
    public void SetNextAttack() {
        _currentAttackCombo = _combat.GetNextAttack(_currentAttackCombo);
    }

    /// <summary>
    /// AttackTypeをAttack1に戻す
    /// </summary>
    public void ResetAttackType() {
        _currentAttackCombo = PlayerAttack.Attack1;
    }

    /// <summary>
    /// コントローラーの入力を読み取る
    /// </summary>
    public void ReadInput() {
        _inputProvider.UpdateInput();
    }

    /// <summary>
    /// 蓄積された、Rotation,Movementなどを
    /// 消費し、適用する
    /// </summary>
    public void ApplyMovement() {
        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();

        _rotateApply.ApplyRotation(rotation);
        _moveApply.Move(moveValue);
    }

    public Vector3 GetDodgeDirection() {
        if(!_inputProvider.TryGetDodgeDirection(out Vector3 dodgeDirection)) {
            dodgeDirection = _transform.forward;
        }

        return dodgeDirection;
    }
}