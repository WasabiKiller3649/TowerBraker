using UnityEngine;

public class MainGameSceneManager : MonoBehaviour {
    [SerializeField] private PlayerController _playerController = default;
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private PlayerParams _playerParams = default;

    private void Awake() {
        CameraReleationalDirection camera = new CameraReleationalDirection(_cameraTransform);

        MoveContext moveContext = new MoveContext();
        PlayerMovemet playerMovemet = new PlayerMovemet(_inputReceiver, camera, _playerParams);
        TransformMover transformMover = new TransformMover(_playerTransform);
        _playerController = _playerController.Initialize(moveContext, playerMovemet, transformMover);
    }
}