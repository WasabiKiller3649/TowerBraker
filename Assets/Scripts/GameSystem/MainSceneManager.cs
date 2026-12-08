using UnityEngine;

/// <summary>
/// <para>メインシーンの依存関係を組み立て、プレイヤーを初期化します。</para>
/// </summary>
public sealed class MainGameSceneManager : MonoBehaviour
{
    [SerializeField] private PlayerController _playerController = default;
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private PlayerParams _playerParams = default;

    private void Awake()
    {
        if (_playerController == null || _inputReceiver == null || _playerTransform == null
            || _cameraTransform == null || _playerParams == null)
        {
            Debug.LogError("必要な参照が設定されていないため、プレイヤーを初期化できませんでした。", this);
            return;
        }

        CameraReleationalDirection cameraDirection = new CameraReleationalDirection(_cameraTransform);
        MoveContext moveContext = new MoveContext();
        PlayerMovement playerMovement = new PlayerMovement(_inputReceiver, cameraDirection, _playerParams);
        TransformMover transformMover = new TransformMover(_playerTransform);
        _playerController.Initialize(moveContext, playerMovement, transformMover);
    }
}
