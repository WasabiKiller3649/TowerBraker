using System;
using UnityEngine;

/// <summary>
/// <para>移動量を累積し、任意のタイミングで適用先へ渡します。</para>
/// <para>適用先の具体的な移動方法には依存せず、<see cref="IMoveTarget"/> のみに依存します。</para>
/// <para>Unityのメインスレッドから使用することを前提とし、スレッドセーフではありません。</para>
/// </summary>
public sealed class MoveValueAccumulator
{
    #region Fields

    private readonly IMoveTarget _moveTarget;
    private Vector3 _accumulatedMoveValue = Vector3.zero;

    #endregion

    #region Properties

    /// <summary>
    /// <para>現在累積されている、まだ適用されていない移動量を取得します。</para>
    /// </summary>
    public Vector3 AccumulatedMoveValue => _accumulatedMoveValue;

    #endregion

    #region Constructor

    /// <summary>
    /// <para>移動量の適用先を指定して初期化します。</para>
    /// </summary>
    /// <param name="moveTarget">移動量の適用先。</param>
    /// <exception cref="ArgumentNullException"><paramref name="moveTarget"/> が null または破棄済みオブジェクトの場合。</exception>
    public MoveValueAccumulator(IMoveTarget moveTarget)
    {
        if (moveTarget == null
            || (moveTarget is UnityEngine.Object moveTargetObject && moveTargetObject == null))
        {
            throw new ArgumentNullException(nameof(moveTarget));
        }

        _moveTarget = moveTarget;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>移動量を累積します。</para>
    /// </summary>
    /// <param name="moveValue">累積する移動量。有限値である必要があります。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    public void AddMoveValue(Vector3 moveValue)
    {
        MoveValueValidator.EnsureFinite(moveValue, nameof(moveValue));

        Vector3 accumulatedMoveValue = _accumulatedMoveValue + moveValue;
        MoveValueValidator.EnsureFinite(accumulatedMoveValue, nameof(moveValue));
        _accumulatedMoveValue = accumulatedMoveValue;
    }

    /// <summary>
    /// <para>累積された移動量を適用先へ渡し、累積値をゼロに戻します。</para>
    /// <para>累積値がゼロの場合は、適用先を呼び出しません。</para>
    /// <para>適用先の処理中に新たに追加された移動量は、次回の適用まで保持されます。</para>
    /// </summary>
    public void ApplyMoveValue()
    {
        if (IsZero(_accumulatedMoveValue))
        {
            return;
        }

        Vector3 moveValue = _accumulatedMoveValue;
        _accumulatedMoveValue = Vector3.zero;
        _moveTarget.Move(moveValue);
    }

    /// <summary>
    /// <para>累積された移動量を適用せずに破棄します。</para>
    /// </summary>
    public void ClearMoveValue()
    {
        _accumulatedMoveValue = Vector3.zero;
    }

    #endregion

    #region Private Methods

    private static bool IsZero(Vector3 value)
    {
        return value.x == 0f && value.y == 0f && value.z == 0f;
    }

    #endregion
}
