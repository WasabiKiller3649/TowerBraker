using UnityEngine;
using VContainer;

public class PlayerController : MonoBehaviour {
    private PlayerStateMachine _stateMachine = default;

    /// <summary>
    /// VContainer用の初期化メソッド
    /// </summary>
    /// <returns></returns>
    [Inject]
    public PlayerController Construct(PlayerStateMachine stateMachine) {
        _stateMachine = stateMachine;
        Debug.Log("Inject");

        return this;
    }
    

    private void Update() {
        if(_stateMachine == null) {
            Debug.LogError("StateMachine None");
            return;
        }

        float deltaTime = Time.deltaTime;

        _stateMachine.OnUpdate(deltaTime);
    }
}