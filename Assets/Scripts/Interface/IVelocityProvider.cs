using UnityEngine;

/// <summary>
/// <para>現在の速度を取得できることを表します。</para>
/// </summary>
public interface IVelocityProvider
{
    /// <summary>
    /// <para>現在の速度を取得します。</para>
    /// </summary>
    Vector3 Velocity { get; }
}
