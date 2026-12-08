using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動入力を表します。</para>
/// <para>入力の取得方法に依存せず、現在の値と変化の通知を参照できます。</para>
/// </summary>
public interface IPlayerMoveInput
{
    #region Events

    /// <summary>
    /// <para>移動入力が変化したときに通知します。引数は変化後の移動入力です。</para>
    /// </summary>
    event Action<Vector2> MoveInputChanged;

    #endregion

    #region Properties

    /// <summary>
    /// <para>現在の移動入力を取得します。Xが左右、Yが前後に対応します。</para>
    /// </summary>
    Vector2 MoveInput { get; }

    #endregion
}
