using UnityEngine;
using VContainer;
using VContainer.Unity;

/// <summary>
/// <para>テストシーンで使用する依存関係を登録します。</para>
/// </summary>
public sealed class TestLifeTimeScope : LifetimeScope
{
    [SerializeField] private Tester tester = default;
    [SerializeField] private PlayerInputReader inputReader = default;

    /// <summary>
    /// <para>テスト処理とプレイヤー入力を登録します。</para>
    /// </summary>
    /// <param name="builder">依存関係を登録するビルダー。</param>
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterInstance<ITestExcute>(new DebugLogTest());

        if (inputReader == null)
        {
            Debug.LogError("PlayerInputReaderが設定されていないため、登録できませんでした。", this);
            return;
        }

        builder.RegisterInstance(inputReader);
    }

    /// <summary>
    /// <para>コンテナを構築し、テスト対象へ依存関係を注入します。</para>
    /// </summary>
    protected override void Awake()
    {
        base.Awake();

        if (tester == null)
        {
            Debug.LogError("Testerが設定されていないため、依存関係を注入できませんでした。", this);
            return;
        }

        Container.InjectGameObject(tester.gameObject);
    }
}
