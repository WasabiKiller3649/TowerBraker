using System;

/// <summary>
/// <para>プレイヤーの現在の状態を保持し、遷移を管理します。</para>
/// </summary>
public sealed class PlayerStateMachine
{
    private BasePlayerState _currentState;

    /// <summary>
    /// <para>状態の生成元を指定して初期化し、待機状態から開始します。</para>
    /// </summary>
    /// <param name="factory">状態の生成元。</param>
    /// <exception cref="ArgumentNullException"><paramref name="factory"/> が null の場合。</exception>
    /// <exception cref="InvalidOperationException">初期状態を生成できない場合。</exception>
    public PlayerStateMachine(PlayerStateFactory factory)
    {
        if (factory == null)
        {
            throw new ArgumentNullException(nameof(factory));
        }

        _currentState = factory.GetPlayerState(PlayerState.Idle)
            ?? throw new InvalidOperationException("初期状態を生成できませんでした。");
    }

    /// <summary>
    /// <para>現在の状態を更新し、必要に応じて遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    public void OnUpdate(float deltaTime)
    {
        BasePlayerState nextState = _currentState.OnUpdate(deltaTime);
        Debugger.Log("Current" + _currentState, e_debuggerTag.tag_1);

        // 未実装の状態など遷移先が無い場合は、現在の状態を維持する。
        if (nextState == null || nextState == _currentState)
        {
            return;
        }

        _currentState.OnExit();
        nextState.OnEnter();
        _currentState = nextState;
    }
}
