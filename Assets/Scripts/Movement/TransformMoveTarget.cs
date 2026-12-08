using System;
using UnityEngine;

/// <summary>
/// <para><see cref="Transform"/> のワールド座標へ移動量を適用します。</para>
/// </summary>
public sealed class TransformMoveTarget : IMoveTarget
{
    #region Fields

    private readonly Transform _transform;

    #endregion

    #region Constructor

    /// <summary>
    /// <para>移動対象の <see cref="Transform"/> を指定して初期化します。</para>
    /// </summary>
    /// <param name="transform">移動対象の Transform。</param>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合。</exception>
    public TransformMoveTarget(Transform transform)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>移動量を Transform のワールド座標へ加算します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。有限値である必要があります。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">Transform が破棄されている場合。</exception>
    public void Move(Vector3 moveValue)
    {
        MoveValueValidator.EnsureFinite(moveValue, nameof(moveValue));

        if (_transform == null)
        {
            throw new InvalidOperationException("移動対象の Transform が破棄されています。");
        }

        _transform.position += moveValue;
    }

    #endregion
}
