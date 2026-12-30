using UnityEngine;

public class PlayerStateMachine {
    private BasePlayerState _currentState = default;

    public PlayerStateMachine(PlayerStateFactory factory) {
        _currentState = factory.GetPlayerState(PlayerState.Idle);
    }

    public void OnUpdate(float deltaTime) {
        BasePlayerState nextState = _currentState.OnUpdate(deltaTime);
        Debugger.Log("Current" + _currentState, e_debuggerTag.tag_1);

        if (nextState != _currentState) {
            _currentState.OnExit();
            nextState.OnEnter();
            _currentState = nextState;
        }
    }
}