using UnityEngine;

/// <summary>
/// <para>累積された移動量の適用先を表します。</para>
/// <para>移動量はワールド空間における変位として扱います。</para>
/// </summary>
public interface IMoveTarget
{
    /// <summary>
    /// <para>指定された移動量を適用します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。有限値である必要があります。</param>
    void Move(Vector3 moveValue);
}
