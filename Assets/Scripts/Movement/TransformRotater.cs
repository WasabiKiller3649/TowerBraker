using System;
using UnityEngine;

/// <summary>
/// <para>回転をTransformへ適用します。</para>
/// </summary>
public sealed class TransformRotater : IRotateApply
{
    private readonly Transform _transform;

    /// <summary>
    /// <para>適用先のTransformを指定して初期化します。</para>
    /// </summary>
    /// <param name="transform">適用先のTransform。</param>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    public TransformRotater(Transform transform)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
    }

    /// <summary>
    /// <para>回転をTransformへ適用します。無回転の場合は何もしません。</para>
    /// </summary>
    /// <param name="rotate">適用する回転。</param>
    public void ApplyRotation(Quaternion rotate)
    {
        if (rotate == Quaternion.identity)
        {
            return;
        }

        _transform.rotation = rotate;
    }
}
