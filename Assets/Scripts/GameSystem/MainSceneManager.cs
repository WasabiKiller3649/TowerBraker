using R3;
using UnityEngine;

/// <summary>
/// <para>メインシーンの依存関係を組み立て、プレイヤーを初期化します。</para>
/// </summary>
public sealed class MainGameSceneManager : MonoBehaviour
{
    [SerializeField] private PlayerController _playerController;
    [SerializeField] private MainSceneInputReceiver _inputReceiver;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private CharacterController _playerCharacterController;
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private PlayerParams _playerParams;
    [SerializeField] private Animator _playerAnimator;
    [SerializeField] private AnimatorParams _playerAnimatorParams;
    [SerializeField] private PlayerAttackData[] _playerAttackDatas;

    /// <summary>
    /// <para>依存関係を組み立て、プレイヤーを初期化します。</para>
    /// </summary>
    private void Awake()
    {
        if (_playerController == null || _inputReceiver == null || _playerTransform == null
            || _playerCharacterController == null || _cameraTransform == null || _playerParams == null
            || _playerAnimator == null || _playerAnimatorParams == null)
        {
            Debug.LogError("必要な参照が設定されていないため、プレイヤーを初期化できませんでした。", this);
            return;
        }

        if (_playerAttackDatas == null || _playerAttackDatas.Length == 0)
        {
            Debug.LogError("攻撃データが設定されていないため、攻撃は無効になります。", this);
        }

        CameraReleationalDirection cameraDirection = new CameraReleationalDirection(_cameraTransform);
        MoveContext moveContext = new MoveContext();
        RotateContext rotateContext = new RotateContext();
        PlayerMovement playerMovement = new PlayerMovement(_inputReceiver, cameraDirection, _playerParams);
        CharacterControllerMover characterControllerMover = new CharacterControllerMover(_playerCharacterController);
        PlayerAnimator playerAnimator = new PlayerAnimator(_playerAnimator, _playerAnimatorParams);
        TransformRotater transformRotater = new TransformRotater(_playerTransform);
        PlayerAttackDataFactory playerAttackDataFactory = new PlayerAttackDataFactory(_playerAttackDatas);
        PlayerCombat playerCombat = new PlayerCombat(_playerTransform, playerAttackDataFactory);

        // 攻撃アニメーションは攻撃発生イベントで切り替える。購読はこのオブジェクトの破棄時に解除される。
        playerCombat.OnAttacked.Subscribe(playerAnimator.SetPlayerAttack)
            .AddTo(this);

        _playerController.Initialize(_inputReceiver, moveContext, rotateContext, playerMovement, playerCombat,
            playerAnimator, characterControllerMover, characterControllerMover, transformRotater, _playerTransform);
    }
}
