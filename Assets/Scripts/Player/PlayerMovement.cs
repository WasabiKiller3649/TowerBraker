using System;
using UnityEngine;

/// <summary>
/// <para>入力とカメラの向きからプレイヤーの移動量と回転を算出します。</para>
/// </summary>
public sealed class PlayerMovement
{
    private readonly MainSceneInputReceiver _inputReceiver;
    private readonly CameraReleationalDirection _cameraDirection;
    private readonly PlayerParams _playerParams;

    /// <summary>
    /// <para>入力、カメラ基準の方向変換、パラメーターを指定して初期化します。</para>
    /// </summary>
    /// <param name="inputReceiver">移動入力の読み取り。</param>
    /// <param name="cameraReleational">カメラ基準の方向変換。</param>
    /// <param name="playerParams">プレイヤーのパラメーター。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerMovement(MainSceneInputReceiver inputReceiver,
        CameraReleationalDirection cameraReleational,
        PlayerParams playerParams)
    {
        if (inputReceiver == null)
        {
            throw new ArgumentNullException(nameof(inputReceiver));
        }

        if (cameraReleational == null)
        {
            throw new ArgumentNullException(nameof(cameraReleational));
        }

        if (playerParams == null)
        {
            throw new ArgumentNullException(nameof(playerParams));
        }

        _inputReceiver = inputReceiver;
        _cameraDirection = cameraReleational;
        _playerParams = playerParams;
    }

    /// <summary>
    /// <para>フレームごとの移動量を取得します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    /// <returns>カメラ基準へ変換し、移動速度と経過時間を掛けた移動量。</returns>
    /// <exception cref="ArgumentException"><paramref name="deltaTime"/> が負の値、NaN、または無限大の場合。</exception>
    public Vector3 GetMoveValue(float deltaTime)
    {
        EnsureValidDeltaTime(deltaTime);

        Vector2 moveInput = _inputReceiver.MoveInput;
        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        return moveDirection * (_playerParams.MoveSpeed * deltaTime);
    }

    /// <summary>
    /// <para>入力方向へ向く回転を取得します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    /// <param name="currentRotate">現在の回転。</param>
    /// <returns>入力がない場合は無回転、それ以外は現在の回転から入力方向へ補間した回転。</returns>
    /// <exception cref="ArgumentException"><paramref name="deltaTime"/> が負の値、NaN、または無限大の場合。</exception>
    public Quaternion GetRotation(float deltaTime, Quaternion currentRotate)
    {
        EnsureValidDeltaTime(deltaTime);

        Vector2 moveInput = _inputReceiver.MoveInput;

        if (moveInput == Vector2.zero)
        {
            return Quaternion.identity;
        }

        Vector3 moveDirection = _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));

        Quaternion rotation = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
        rotation = Quaternion.Slerp(currentRotate, rotation, _playerParams.RotateDamp);

        return rotation;
    }

    /// <summary>
    /// <para>移動速度に対する現在の速度の割合を、プレイヤー基準で取得します。</para>
    /// </summary>
    /// <param name="velocity">現在の速度。</param>
    /// <param name="transform">プレイヤーのTransform。</param>
    /// <returns>左右と前後の速度割合。移動速度が0の場合はゼロです。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    public Vector2 GetVelocityRatio(Vector3 velocity, in Transform transform)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        if (_playerParams.MoveSpeed <= 0.0f)
        {
            return Vector2.zero;
        }

        Vector3 local = transform.InverseTransformDirection(velocity / _playerParams.MoveSpeed);
        Vector2 ratio = new Vector2(local.x, local.z);

        return ratio;
    }

    private static void EnsureValidDeltaTime(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            throw new ArgumentException("経過時間には0以上の有限値を指定してください。", nameof(deltaTime));
        }
    }
}
