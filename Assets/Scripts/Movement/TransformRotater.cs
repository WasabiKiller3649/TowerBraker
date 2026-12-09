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
    /// <exception cref="ArgumentException"><paramref name="rotate"/> に NaN または無限大が含まれる場合、または大きさが0の場合。</exception>
    /// <exception cref="InvalidOperationException">適用先のTransformが破棄されている場合。</exception>
    public void ApplyRotation(Quaternion rotate)
    {
        if (!IsFinite(rotate.x) || !IsFinite(rotate.y) || !IsFinite(rotate.z) || !IsFinite(rotate.w)
            || rotate.x * rotate.x + rotate.y * rotate.y + rotate.z * rotate.z + rotate.w * rotate.w <= 0.0f)
        {
            throw new ArgumentException("回転には有限値で大きさが0でない値を指定してください。", nameof(rotate));
        }

        if (rotate == Quaternion.identity)
        {
            return;
        }

        if (_transform == null)
        {
            throw new InvalidOperationException("適用先のTransformが破棄されています。");
        }

        _transform.rotation = rotate.normalized;
    }

    /// <summary>
    /// <para>値が有限値かどうかを取得します。</para>
    /// </summary>
    /// <param name="value">判定する値。</param>
    /// <returns>有限値の場合は true。</returns>
    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
