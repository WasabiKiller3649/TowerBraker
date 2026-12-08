using UnityEngine;

public class PlayerController : MonoBehaviour {
    [Header("Reference")]
    [SerializeField] private Transform _cameraTransform = default;

    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;

    private MoveContext _moveContext = default;
    private PlayerMovemet _movement = default;
    private IMoveApply _moveApply = default;

    public PlayerController Initialize(MoveContext moveContext, PlayerMovemet movemet,
        IMoveApply moveApply) {
        _moveApply = moveApply;
        _movement = movemet;
        _moveContext = moveContext;

        return this;
    }

    private void Update() {
        float deltaTime = Time.deltaTime;
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);
    }
}