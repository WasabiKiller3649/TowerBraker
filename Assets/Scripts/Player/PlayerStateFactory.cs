using UnityEngine;
using VContainer;

public class PlayerStateFactory {
    private IObjectResolver _objectResolver = default;

    public PlayerStateFactory(IObjectResolver objectResolver) {
        _objectResolver = objectResolver;
    }

    public BasePlayerState GetPlayerState(PlayerState state) {
        switch(state) {
            case PlayerState.Idle:
                return _objectResolver.Resolve<PlayerIdleState>();
            case PlayerState.Attack:
                return _objectResolver.Resolve<PlayerAttackState>();
            case PlayerState.Move:
                return _objectResolver.Resolve<PlayerMoveState>();
            case PlayerState.Dodge:
                return _objectResolver.Resolve<PlayerDodgeState>();
            default:
                Debug.Log("存在しないStateを参照しました");
                return null;
        }
    }
}