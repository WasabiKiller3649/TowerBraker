using System;
using UnityEngine;

/// <summary>
/// <para>移動量を累積し、消費時に取り出せるようにします。</para>
/// </summary>
public sealed class MoveContext
{
    private Vector3 _moveValue;

    /// <summary>
    /// <para>移動量を累積します。</para>
    /// </summary>
    /// <param name="value">加算する移動量。</param>
    /// <exception cref="ArgumentException"><paramref name="value"/> に NaN または無限大が含まれる場合、または累積結果が有限値でなくなる場合。</exception>
    public void AddMoveValue(Vector3 value)
    {
        Vector3 accumulatedValue = _moveValue + value;

        if (!IsFinite(accumulatedValue.x) || !IsFinite(accumulatedValue.y) || !IsFinite(accumulatedValue.z))
        {
            throw new ArgumentException("移動量には有限値を指定してください。", nameof(value));
        }

        _moveValue = accumulatedValue;
    }

    /// <summary>
    /// <para>累積した移動量を取り出し、累積をゼロに戻します。</para>
    /// </summary>
    /// <returns>累積していた移動量。</returns>
    public Vector3 ConsumeMoveValue()
    {
        Vector3 moveValue = _moveValue;
        _moveValue = default;

        return moveValue;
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
