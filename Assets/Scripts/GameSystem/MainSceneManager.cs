using UnityEngine;

public class MainGameSceneManager : MonoBehaviour {
    [SerializeField] private PlayerController _playerController = default;
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private CharacterController _playerCharacterController = default;
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private PlayerParams _playerParams = default;
    [SerializeField] private Animator _playerAnimator = default;
    [SerializeField] private AnimatorParams _playerAnimatorParams = default;

    private void Awake() {
        CameraReleationalDirection camera = new CameraReleationalDirection(_cameraTransform);

        MoveContext moveContext = new MoveContext();
        RotateContext rotateContext = new RotateContext();
        PlayerMovemet playerMovemet = new PlayerMovemet(_inputReceiver, camera, _playerParams);
        CharacterControllerMover characterController = new CharacterControllerMover(_playerCharacterController);
        PlayerAnimator playerAnimator = new PlayerAnimator(_playerAnimator, _playerAnimatorParams);
        TransformRotater transformRotater = new TransformRotater(_playerTransform);
        PlayerCombat playerCombat = new PlayerCombat(_playerTransform, _playerParams);

        _playerController = _playerController.Initialize(moveContext, rotateContext, playerCombat,
            playerMovemet, playerAnimator,
            characterController, characterController, transformRotater);
    }
}