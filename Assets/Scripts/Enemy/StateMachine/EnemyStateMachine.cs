using UnityEngine;

public class EnemyStateMachine {
    private BaseEnemyState _currentState = default;

    public EnemyStateMachine(BaseEnemyState initialState) {
        _currentState = initialState;
        initialState.OnEnter();
    }

    public void OnUpdate(float deltaTime) {
        BaseEnemyState nextState = _currentState.OnUpdate(deltaTime);
        Debug.Log("EnemyCurrentState" + nextState);

        if(nextState != _currentState) {
            _currentState.OnExit();
            nextState.OnEnter();
            _currentState = nextState;
        }
    }
}