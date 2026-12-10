using System;
using UnityEngine;

/// <summary>
/// <para>毎フレームの入力を読み取り、入力バッファへ記録します。</para>
/// </summary>
public sealed class PlayerInputProvider
{
    private readonly InputBuffer _inputBuffer;
    private readonly MainSceneInputReceiver _inputReceiver;

    private Vector2 _moveInput;

    /// <summary>
    /// <para>入力バッファと入力の読み取り元を指定して初期化します。</para>
    /// </summary>
    /// <param name="inputBuffer">入力の記録先。</param>
    /// <param name="inputReceiver">入力の読み取り元。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerInputProvider(InputBuffer inputBuffer, MainSceneInputReceiver inputReceiver)
    {
        _inputBuffer = inputBuffer ?? throw new ArgumentNullException(nameof(inputBuffer));

        if (inputReceiver == null)
        {
            throw new ArgumentNullException(nameof(inputReceiver));
        }

        _inputReceiver = inputReceiver;
    }

    /// <summary>
    /// <para>現在の入力を読み取り、バッファへ記録します。毎フレーム呼ぶ必要があります。</para>
    /// </summary>
    public void UpdateInput()
    {
        if (_inputReceiver.WasPressedAttack)
        {
            _inputBuffer.AddInput(PlayerInput.Attack);
        }

        Vector2 moveInput = _inputReceiver.MoveInput;

        if (moveInput != Vector2.zero)
        {
            _moveInput = moveInput;
            _inputBuffer.AddInput(PlayerInput.Move);
        }
    }

    /// <summary>
    /// <para>バッファ内に攻撃入力があるかどうかを取得します。</para>
    /// </summary>
    /// <returns>攻撃入力が有効な場合は true。</returns>
    public bool ExistsAttackInput()
    {
        return _inputBuffer.CanUseInput(PlayerInput.Attack);
    }

    /// <summary>
    /// <para>バッファ内の攻撃入力を消費し、同じ入力で再び攻撃しないようにします。</para>
    /// </summary>
    public void ConsumeAttackInput()
    {
        _inputBuffer.ClearInput(PlayerInput.Attack);
    }

    /// <summary>
    /// <para>バッファ内の移動入力を取得します。</para>
    /// </summary>
    /// <param name="moveInput">有効な移動入力。無い場合は零ベクトル。</param>
    /// <returns>移動入力が有効な場合は true。</returns>
    public bool ExistsMoveInput(out Vector2 moveInput)
    {
        if (_inputBuffer.CanUseInput(PlayerInput.Move))
        {
            moveInput = _moveInput;
            return true;
        }

        moveInput = Vector2.zero;
        return false;
    }
}
