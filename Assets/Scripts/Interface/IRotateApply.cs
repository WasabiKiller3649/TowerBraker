using UnityEngine;

/// <summary>
/// <para>回転の適用先を表します。</para>
/// </summary>
public interface IRotateApply
{
    /// <summary>
    /// <para>回転を適用します。</para>
    /// </summary>
    /// <param name="rotate">適用する回転。</param>
    void ApplyRotation(Quaternion rotate);
}
