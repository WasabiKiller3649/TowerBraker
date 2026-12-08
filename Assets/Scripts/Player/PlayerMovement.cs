using System;
using UnityEngine;

/// <summary>
/// <para>入力とカメラの向きからプレイヤーの移動量を算出します。</para>
/// </summary>
public sealed class PlayerMovement
{
    private readonly MainSceneInputReceiver _inputReceiver;
    private readonly CameraReleationalDirection _cameraDirection;
    private readonly PlayerParams _params;

    /// <summary>
    /// <para>入力、カメラ基準の方向変換、パラメーターを指定して初期化します。</para>
    /// </summary>
    /// <param name="inputReceiver">移動入力の読み取り。</param>
    /// <param name="cameraReleational">カメラ基準の方向変換。</param>
    /// <param name="playerParams">プレイヤーのパラメーター。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerMovement(MainSceneInputReceiver inputReceiver,
        CameraReleationalDirection cameraReleational,
        PlayerParams playerParams)
    {
        _inputReceiver = inputReceiver ?? throw new ArgumentNullException(nameof(inputReceiver));
        _cameraDirection = cameraReleational ?? throw new ArgumentNullException(nameof(cameraReleational));
        _params = playerParams ?? throw new ArgumentNullException(nameof(playerParams));
    }

    /// <summary>
    /// <para>フレームごとの移動量を取得します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    /// <returns>カメラ基準へ変換し、移動速度と経過時間を掛けた移動量。</returns>
    /// <exception cref="ArgumentException"><paramref name="deltaTime"/> が負の値、NaN、または無限大の場合。</exception>
    public Vector3 GetMoveValue(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            throw new ArgumentException("経過時間には0以上の有限値を指定してください。", nameof(deltaTime));
        }

        Vector2 moveInput = _inputReceiver.MoveInput;
        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        return moveDirection * (_params.MoveSpeed * deltaTime);
    }
}
