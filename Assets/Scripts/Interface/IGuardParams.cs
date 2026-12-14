/// <summary>
/// ガード時の、設定を実装する
/// </summary>
public interface IGuardParams {
    /// <summary>
    /// ガード可能な角度をDotで判定
    /// </summary>
    public float GuardDot { get; }
    /// <summary>
    /// ガード始めからジャストガード可能な時間
    /// </summary>
    public float JustGuardTime { get; }
}