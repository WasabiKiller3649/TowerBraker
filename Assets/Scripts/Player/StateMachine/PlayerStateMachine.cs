public class PlayerStateMachine {
    private BasePlayerState _currentState = default;

    public PlayerStateMachine(BasePlayerState initialState) {
        _currentState = initialState;
    }

    public void OnUpdate(float deltaTime) {
        BasePlayerState nextState = _currentState.OnUpdate(deltaTime);

        if(nextState != _currentState) {
            _currentState.OnExit();
            nextState.OnEnter();
            _currentState = nextState;
        }
    }
}