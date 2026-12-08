using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// <para>メインシーンで使用する依存関係を登録します。</para>
/// </summary>
public sealed class MainSceneLifeTimeScope : LifetimeScope
{
    #region Fields

    [SerializeField] private PlayerInputReader _inputReader = default;

    #endregion

    #region Protected Methods

    /// <summary>
    /// <para>プレイヤー入力の読み取りを <see cref="IPlayerMoveInput"/> として登録します。</para>
    /// </summary>
    /// <param name="builder">依存関係を登録するビルダー。</param>
    protected override void Configure(IContainerBuilder builder)
    {
        if (_inputReader == null)
        {
            Debug.LogError("PlayerInputReaderが設定されていないため、IPlayerMoveInputを登録できませんでした。", this);
            return;
        }

        builder.RegisterInstance<IPlayerMoveInput>(_inputReader);
    }

    #endregion
}
