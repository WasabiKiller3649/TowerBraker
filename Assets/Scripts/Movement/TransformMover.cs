using System;
using UnityEngine;

/// <summary>
/// <para>移動量をTransformの座標へ加算します。</para>
/// </summary>
public sealed class TransformMover : IMoveApply
{
    private readonly Transform _transform;

    /// <summary>
    /// <para>適用先のTransformを指定して初期化します。</para>
    /// </summary>
    /// <param name="transform">適用先のTransform。</param>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    public TransformMover(Transform transform)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
    }

    /// <summary>
    /// <para>移動量をTransformの座標へ加算します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">適用先のTransformが破棄されている場合。</exception>
    public void Move(Vector3 moveValue)
    {
        if (!IsFinite(moveValue.x) || !IsFinite(moveValue.y) || !IsFinite(moveValue.z))
        {
            throw new ArgumentException("移動量には有限値を指定してください。", nameof(moveValue));
        }

        if (_transform == null)
        {
            throw new InvalidOperationException("適用先のTransformが破棄されています。");
        }

        _transform.position += moveValue;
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
