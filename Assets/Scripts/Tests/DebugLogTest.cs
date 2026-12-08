using UnityEngine;

/// <summary>
/// <para>テスト実行をログへ出力します。</para>
/// </summary>
public sealed class DebugLogTest : ITestExcute
{
    /// <summary>
    /// <para>テスト実行のログを出力します。</para>
    /// </summary>
    public void ExcuteTest()
    {
        Debug.Log("Test実行");
    }
}
