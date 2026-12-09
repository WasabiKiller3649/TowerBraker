using System;
using UnityEngine;

/// <summary>
/// <para>回転を累積し、消費時に取り出せるようにします。</para>
/// </summary>
public sealed class RotateContext
{
    private Quaternion _rotation = Quaternion.identity;

    /// <summary>
    /// <para>回転を累積します。</para>
    /// </summary>
    /// <param name="rotate">合成する回転。</param>
    /// <exception cref="ArgumentException"><paramref name="rotate"/> に NaN または無限大が含まれる場合、または大きさが0の場合。</exception>
    public void AddRotation(Quaternion rotate)
    {
        if (!IsFinite(rotate.x) || !IsFinite(rotate.y) || !IsFinite(rotate.z) || !IsFinite(rotate.w)
            || rotate.x * rotate.x + rotate.y * rotate.y + rotate.z * rotate.z + rotate.w * rotate.w <= 0.0f)
        {
            throw new ArgumentException("回転には有限値で大きさが0でない値を指定してください。", nameof(rotate));
        }

        _rotation = (_rotation * rotate).normalized;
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

    /// <summary>
    /// <para>累積した回転を取り出し、累積を無回転に戻します。</para>
    /// </summary>
    /// <returns>累積していた回転。</returns>
    public Quaternion ConsumeRotation()
    {
        Quaternion rotation = _rotation;
        _rotation = Quaternion.identity;

        return rotation;
    }
}
