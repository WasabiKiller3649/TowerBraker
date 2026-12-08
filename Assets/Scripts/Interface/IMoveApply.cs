using UnityEngine;

/// <summary>
/// <para>移動量の適用先を表します。</para>
/// </summary>
public interface IMoveApply
{
    /// <summary>
    /// <para>移動量を適用します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。</param>
    void Move(Vector3 moveValue);
}
