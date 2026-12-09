using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動を統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    private MoveContext _moveContext;
    private PlayerMovement _movement;
    private IMoveApply _moveApply;

    /// <summary>
    /// <para>移動に必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="movement">移動量の算出。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerController Initialize(MoveContext moveContext, PlayerMovement movement, IMoveApply moveApply)
    {
        if (moveContext == null)
        {
            throw new ArgumentNullException(nameof(moveContext));
        }

        if (movement == null)
        {
            throw new ArgumentNullException(nameof(movement));
        }

        if (moveApply == null)
        {
            throw new ArgumentNullException(nameof(moveApply));
        }

        _moveContext = moveContext;
        _movement = movement;
        _moveApply = moveApply;

        return this;
    }

    /// <summary>
    /// <para>移動量を算出して適用します。</para>
    /// </summary>
    private void Update()
    {
        if (_moveContext == null || _movement == null || _moveApply == null)
        {
            return;
        }

        _moveContext.AddMoveValue(_movement.GetMoveValue(Time.deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);
    }
}
