/// <summary>
/// 攻撃時の欠課を返す
/// </summary>
public enum AttackHitResult {
    /// <summary>
    /// 当たらなかった
    /// </summary>
    None,

    /// <summary>
    /// 当たった
    /// </summary>
    Hit,

    /// <summary>
    /// ガードされた
    /// </summary>
    Guarded,

    /// <summary>
    /// 殺した
    /// </summary>
    Killed,
}