using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>CharacterControllerコンポーネントによる移動を行います。</para>
/// </summary>
public sealed class CharacterControllerMover : IMoveApply, IVelocityProvider
{
    private readonly CharacterController _characterController;

    /// <summary>
    /// <para>移動に使うCharacterControllerを指定して初期化します。</para>
    /// </summary>
    /// <param name="characterController">移動に使うCharacterController。</param>
    /// <exception cref="ArgumentNullException"><paramref name="characterController"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    public CharacterControllerMover(CharacterController characterController)
    {
        if (characterController == null)
        {
            throw new ArgumentNullException(nameof(characterController));
        }

        _characterController = characterController;
    }

    /// <summary>
    /// <para>現在の速度を取得します。</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">CharacterControllerが破棄されている場合。</exception>
    public Vector3 Velocity
    {
        get
        {
            if (_characterController == null)
            {
                throw new InvalidOperationException("CharacterControllerが破棄されています。");
            }

            return _characterController.velocity;
        }
    }

    /// <summary>
    /// <para>移動量を適用します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">CharacterControllerが破棄されている場合。</exception>
    public void Move(Vector3 moveValue)
    {
        if (!IsFinite(moveValue.x) || !IsFinite(moveValue.y) || !IsFinite(moveValue.z))
        {
            throw new ArgumentException("移動量には有限値を指定してください。", nameof(moveValue));
        }

        if (_characterController == null)
        {
            throw new InvalidOperationException("CharacterControllerが破棄されています。");
        }

        _characterController.Move(moveValue);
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
