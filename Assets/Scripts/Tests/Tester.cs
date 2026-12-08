using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>入力がある間、テスト処理を実行します。</para>
/// </summary>
public sealed class Tester : MonoBehaviour
{
    private ITestExcute _testExcute = default;
    private PlayerInputReader _inputReader = default;

    /// <summary>
    /// <para>テスト処理とプレイヤー入力を注入します。</para>
    /// </summary>
    /// <param name="testExcute">実行するテスト処理。</param>
    /// <param name="inputReader">プレイヤー入力の読み取り。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    [Inject]
    public void Construct(ITestExcute testExcute, PlayerInputReader inputReader)
    {
        _testExcute = testExcute ?? throw new ArgumentNullException(nameof(testExcute));
        _inputReader = inputReader ?? throw new ArgumentNullException(nameof(inputReader));
    }

    private void Update()
    {
        if (_inputReader == null || _testExcute == null)
        {
            return;
        }

        if (_inputReader.MoveInput != Vector2.zero)
        {
            _testExcute.ExcuteTest();
        }
    }

    /// <summary>
    /// <para>注入済みのテスト処理を実行します。</para>
    /// </summary>
    public void Test()
    {
        if (_testExcute == null)
        {
            Debug.LogError("テスト処理が注入されていないため、実行できませんでした。", this);
            return;
        }

        _testExcute.ExcuteTest();
    }
}
