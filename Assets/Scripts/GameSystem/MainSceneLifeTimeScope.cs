using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// <para>メインシーンで使用する依存関係を登録します。</para>
/// </summary>
public sealed class MainSceneLifeTimeScope : LifetimeScope
{
    [Header("Player")]
    [SerializeField] private PlayerInputReader _inputReader = default;
    [SerializeField] private Transform _playerTransform = default;
    [SerializeField] private Transform _cameraTransform = default;

    /// <summary>
    /// <para>プレイヤー入力とカメラ基準の方向変換を登録します。</para>
    /// </summary>
    /// <param name="builder">依存関係を登録するビルダー。</param>
    protected override void Configure(IContainerBuilder builder)
    {
        if (_inputReader == null)
        {
            Debug.LogError("PlayerInputReaderが設定されていないため、IPlayerMoveInputを登録できませんでした。", this);
        }
        else
        {
            builder.RegisterInstance<IPlayerMoveInput>(_inputReader);
        }

        if (_cameraTransform == null)
        {
            Debug.LogError("カメラのTransformが設定されていないため、CameraReleationalDirectionを登録できませんでした。", this);
            return;
        }

        CameraReleationalDirection cameraReleational = new CameraReleationalDirection(_cameraTransform);
        builder.RegisterInstance(cameraReleational);
    }
}
