/// <summary>
/// <para>敵の現在の行動状態を表します。</para>
/// </summary>
public enum EnemyState
{
    /// <summary>
    /// <para>初期化が完了していない状態です。</para>
    /// </summary>
    Uninitialized,

    /// <summary>
    /// <para>プレイヤーを発見していない状態です。</para>
    /// </summary>
    Idle,

    /// <summary>
    /// <para>プレイヤーを追跡している状態です。</para>
    /// </summary>
    Chase,

    /// <summary>
    /// <para>プレイヤーを攻撃できる距離にいる状態です。</para>
    /// </summary>
    Attack,

    /// <summary>
    /// <para>死亡している状態です。</para>
    /// </summary>
    Dead,
}
