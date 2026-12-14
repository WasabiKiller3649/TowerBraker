/// <summary>
/// <para>プレイヤーの状態を表します。</para>
/// </summary>
public enum PlayerState
{
    /// <summary>
    /// <para>待機。</para>
    /// </summary>
    Idle,

    /// <summary>
    /// <para>移動。</para>
    /// </summary>
    Move,

    /// <summary>
    /// <para>攻撃。</para>
    /// </summary>
    Attack,

    /// <summary>
    /// <para>被弾。</para>
    /// </summary>
    Damaged,

    /// <summary>
    /// <para>回避。</para>
    /// </summary>
    Dodge,

    /// <summary>
    /// <para>死亡。</para>
    /// </summary>
    Dead,
}
