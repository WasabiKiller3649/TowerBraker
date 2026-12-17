using UnityEngine;
using VContainer;

/// <summary>
/// 敵一体をコントロールするクラス
/// </summary>
public class EnemyController : MonoBehaviour {
    private EnemyStateMachine _stateMachine = default;

    [Inject]
    public void Construct(EnemyStateMachine stateMachine) {
        _stateMachine = stateMachine;
    }

    private void Update() {
        if(_stateMachine == null) {
            Debug.LogError("EnemySM None");
            return;
        }

        float deltaTime = Time.deltaTime;

        _stateMachine.OnUpdate(deltaTime);

    }
}