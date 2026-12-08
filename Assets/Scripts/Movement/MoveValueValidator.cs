using System;
using UnityEngine;

/// <summary>
/// <para>移動量として使用できる値かどうかを検証します。</para>
/// </summary>
internal static class MoveValueValidator
{
    #region Public Methods

    /// <summary>
    /// <para>移動量の各成分が有限値であることを確認します。</para>
    /// </summary>
    /// <param name="moveValue">検証する移動量。</param>
    /// <param name="parameterName">例外に含めるパラメーター名。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    public static void EnsureFinite(Vector3 moveValue, string parameterName)
    {
        if (!IsFinite(moveValue.x) || !IsFinite(moveValue.y) || !IsFinite(moveValue.z))
        {
            throw new ArgumentException("移動量には有限値を指定してください。", parameterName);
        }
    }

    #endregion

    #region Private Methods

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    #endregion
}
