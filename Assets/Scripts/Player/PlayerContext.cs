using VContainer;
using UnityEngine;

/// <summary>
/// Player内で共通して扱うデータや状態を保持する
/// </summary>
public class PlayerContext {
    private readonly PlayerInputProvider _inputProvider = default;
    private readonly Transform _transform = default;
    private readonly PlayerCombat _combat = default;
    private PlayerAttack _currentAttackCombo = PlayerAttack.Attack1;

    public PlayerContext(PlayerInputProvider inputProvider, [Key(PlayerKey.PlayerTransform)] Transform transform,
        PlayerCombat combat) {
        _inputProvider = inputProvider;
        _transform = transform;
        _combat = combat;
    }

    public bool ShouldAttack => _inputProvider.ExitsAttackInput();
    public Vector2 MoveInput => _inputProvider.ExitsMoveInput(out Vector2 moveInput) ? moveInput : Vector2.zero;
    public Quaternion Rotation => _transform.rotation;
    public bool IsAttacked => _combat.IsAttacked;

    public void Attack() {
        _combat.Attack(_transform.position, _transform.forward, _currentAttackCombo);
    }

    public void UpdateAttackCool(float deltaTime) {
        _combat.UpdateElapsedTime(deltaTime);
    }

    public void SetNextAttack() {
        _currentAttackCombo = _combat.GetNextAttack(_currentAttackCombo);
    }

    /// <summary>
    /// コントローラーの入力を読み取る
    /// </summary>
    public void ReadInput() {
        _inputProvider.UpdateInput();
    }
}