using VContainer;
using UnityEngine;

/// <summary>
/// Player内で共通して扱うデータや状態を保持する
/// </summary>
public class PlayerContext {
    private readonly PlayerInputProvider _inputProvider = default;
    private readonly Transform _transform = default;
    private readonly PlayerCombat _combat = default;

    public PlayerContext(PlayerInputProvider inputProvider, [Key(PlayerKey.PlayerTransform)] Transform transform) {
        _inputProvider = inputProvider;
        _transform = transform; 
    }

    public bool ShouldAttack => _inputProvider.ExitsAttackInput();
    public Vector2 MoveInput => _inputProvider.ExitsMoveInput(out Vector2 moveInput) ? moveInput : Vector2.zero;
    public Quaternion Rotation => _transform.rotation;
    public bool IsAttacked => _combat.IsAttacked;

    public void Attack() {
        _combat.Attack(_transform.position, _transform.forward);
    }

    public void UpdateAttackCool(float deltaTime) {
        _combat.UpdateElapsedTime(deltaTime);
    }
}