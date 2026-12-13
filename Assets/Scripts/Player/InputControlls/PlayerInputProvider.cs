using UnityEngine;

public class PlayerInputProvider {
    private readonly InputBuffer _inputBuffer = default;
    private readonly MainSceneInputReceiver _inputReceiver = default;

    private Vector2 _moveInput = default;

    public PlayerInputProvider(InputBuffer inputBuffer, MainSceneInputReceiver inputReceiver) {
        _inputBuffer = inputBuffer;
        _inputReceiver = inputReceiver;
    }

    /// <summary>
    /// 毎フレーム呼び出し、入力を読み取る
    /// </summary>
    public void UpdateInput() {
        if (_inputReceiver.WasPressedAttack) {
            _inputBuffer.AddInput(PlayerInput.Attack);
        }

        Vector2 moveInput = _inputReceiver.MoveInput;
        if (moveInput != Vector2.zero) {
            _moveInput = moveInput;
            _inputBuffer.AddInput(PlayerInput.Move);
        }

        if(_inputReceiver.WasPressedDodge) {
            _inputBuffer.AddInput(PlayerInput.Dodge);
        }
    }

    /// <summary>
    /// 攻撃の入力がある
    /// </summary>
    /// <returns></returns>
    public bool ExitsAttackInput() {
        return _inputBuffer.CanUseInput(PlayerInput.Attack);
    }

    /// <summary>
    /// 移動の入力がある
    /// </summary>
    /// <param name="moveInput"></param>
    /// <returns></returns>
    public bool ExitsMoveInput(out Vector2 moveInput) {
        moveInput = default;

        if(_inputBuffer.CanUseInput(PlayerInput.Move)) {
            moveInput = _moveInput;
            return true;
        }
        return false;
    } 

    public bool ExitsDodgeInput() {
        return _inputBuffer.CanUseInput(PlayerInput.Dodge);
    }

    public bool TryGetDodgeDirection(out Vector3 direction) {
        Vector2 input = _inputReceiver.MoveInput;
        direction = new Vector3(input.x, 0.0f, input.y);

        return direction.sqrMagnitude > PlayerConstants.MOVE_INPUT_THRESHOLD;
    }
}