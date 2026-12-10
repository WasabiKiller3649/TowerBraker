using System;

/// <summary>
/// <para>プレイヤーの現在の状態を保持し、遷移を管理します。</para>
/// </summary>
public sealed class PlayerStateMachine
{
    private BasePlayerState _currentState;

    /// <summary>
    /// <para>初期状態を指定して初期化します。</para>
    /// </summary>
    /// <param name="initialState">初期状態。</param>
    /// <exception cref="ArgumentNullException"><paramref name="initialState"/> が null の場合。</exception>
    public PlayerStateMachine(BasePlayerState initialState)
    {
        _currentState = initialState ?? throw new ArgumentNullException(nameof(initialState));
    }

    /// <summary>
    /// <para>現在の状態を更新し、必要に応じて遷移します。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    public void OnUpdate(float deltaTime)
    {
        BasePlayerState nextState = _currentState.OnUpdate(deltaTime);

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
