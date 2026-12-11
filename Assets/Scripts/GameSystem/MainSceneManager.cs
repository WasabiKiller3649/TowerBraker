using UnityEngine;
using R3;

public class MainGameSceneManager : MonoBehaviour {
    [SerializeField] private PlayerController _playerController = default;
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private CharacterController _playerCharacterController = default;
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private PlayerParams _playerParams = default;
    [SerializeField] private Animator _playerAnimator = default;
    [SerializeField] private AnimatorParams _playerAnimatorParams = default;
    [SerializeField] private PlayerAttackData[] _playerAttackDatas = default;


    private void Awake() {
        CameraReleationalDirection camera = new CameraReleationalDirection(_cameraTransform);

        MoveContext moveContext = new MoveContext();
        RotateContext rotateContext = new RotateContext();
        PlayerMovement playerMovemet = new PlayerMovement(_inputReceiver, camera, _playerParams);
        CharacterControllerMover characterController = new CharacterControllerMover(_playerCharacterController);
        //PlayerAnimator playerAnimator = new PlayerAnimator(_playerAnimator, _playerAnimatorParams);
        TransformRotater transformRotater = new TransformRotater(_playerTransform);
        PlayerAttackDataFactory playerAttackDataFactory = new PlayerAttackDataFactory(_playerAttackDatas);
        PlayerCombat playerCombat = new PlayerCombat(_playerTransform, playerAttackDataFactory);

        //playerCombat.OnAttacked.Subscribe(value => playerAnimator.SetPlayerAttack(value))
        //    .AddTo(this);


        //_playerController = _playerController.Construct(moveContext, rotateContext, playerCombat, _playerParams,
        //    playerMovemet, playerAnimator,
        //    characterController, characterController, transformRotater);
    }
}