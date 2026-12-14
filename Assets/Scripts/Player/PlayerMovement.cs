using System;
using LitMotion;
using UnityEngine;

/// <summary>
/// <para>入力とカメラの向きからプレイヤーの移動量と回転を算出します。</para>
/// </summary>
public sealed class PlayerMovement
{
    // RotateDampはこのフレームレートで1フレームに進む補間割合として扱い、
    // 実際の経過時間に換算することでフレームレートに依存しない回転にする。
    private const float ROTATE_DAMP_REFERENCE_FRAME_RATE = 60.0f;

    private readonly MainSceneInputReceiver _inputReceiver;
    private readonly CameraReleationalDirection _cameraDirection;
    private readonly PlayerParams _playerParams;

    /// <summary>
    /// <para>入力、カメラ基準の方向変換、パラメーターを指定して初期化します。</para>
    /// </summary>
    /// <param name="inputReceiver">移動入力の読み取り。</param>
    /// <param name="cameraDirection">カメラ基準の方向変換。</param>
    /// <param name="playerParams">プレイヤーのパラメーター。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerMovement(MainSceneInputReceiver inputReceiver,
        CameraReleationalDirection cameraDirection,
        PlayerParams playerParams)
    {
        if (inputReceiver == null)
        {
            throw new ArgumentNullException(nameof(inputReceiver));
        }

        if (cameraDirection == null)
        {
            throw new ArgumentNullException(nameof(cameraDirection));
        }

        if (playerParams == null)
        {
            throw new ArgumentNullException(nameof(playerParams));
        }

        _inputReceiver = inputReceiver;
        _cameraDirection = cameraDirection;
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

        return GetMoveDirection() * (_playerParams.MoveSpeed * deltaTime);
    }

    /// <summary>
    /// <para>現在の移動入力をカメラ基準へ変換した方向を取得します。</para>
    /// </summary>
    /// <returns>カメラ基準の移動方向。入力が無い場合は零ベクトルです。</returns>
    public Vector3 GetMoveDirection()
    {
        Vector2 moveInput = _inputReceiver.MoveInput;

        return _cameraDirection.GetCameraReleationalDirection(
            new Vector3(moveInput.x, 0.0f, moveInput.y));
    }

    /// <summary>
    /// <para>回避の移動量を取得します。</para>
    /// </summary>
    /// <param name="elapsedTime">回避開始からの経過時間（秒）。</param>
    /// <param name="direction">回避方向。</param>
    /// <param name="isDodgeEnd">回避時間が終了した場合は true。</param>
    /// <returns>このフレームの回避移動量。終了時や設定が不正な場合は零ベクトルです。</returns>
    public Vector3 GetDodgeMoveValue(float elapsedTime, Vector3 direction, out bool isDodgeEnd)
    {
        isDodgeEnd = false;

        if (float.IsNaN(elapsedTime) || float.IsInfinity(elapsedTime) || elapsedTime < 0.0f
            || _playerParams.DodgeTime <= 0.0f)
        {
            isDodgeEnd = true;
            return Vector3.zero;
        }

        float normalizedElapsedTime = elapsedTime / _playerParams.DodgeTime;

        if (normalizedElapsedTime > 1.0f)
        {
            isDodgeEnd = true;
            return Vector3.zero;
        }

        float easedTime = EaseUtility.Evaluate(normalizedElapsedTime, _playerParams.DodgeEase);

        return direction * easedTime * Time.deltaTime * _playerParams.DodgeMoveDistance;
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

        if (moveDirection.sqrMagnitude <= float.Epsilon)
        {
            return Quaternion.identity;
        }

        Quaternion rotation = Quaternion.LookRotation(moveDirection.normalized, Vector3.up);
        float interpolationRate = 1.0f - Mathf.Pow(1.0f - _playerParams.RotateDamp,
            deltaTime * ROTATE_DAMP_REFERENCE_FRAME_RATE);
        rotation = Quaternion.Slerp(currentRotate, rotation, interpolationRate);

        return rotation;
    }

    /// <summary>
    /// <para>移動速度に対する現在の速度の割合を、プレイヤー基準で取得します。</para>
    /// </summary>
    /// <param name="velocity">現在の速度。</param>
    /// <param name="transform">プレイヤーのTransform。</param>
    /// <returns>左右と前後の速度割合。移動速度が0の場合はゼロです。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="transform"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    /// <exception cref="ArgumentException"><paramref name="velocity"/> に NaN または無限大が含まれる場合。</exception>
    public Vector2 GetVelocityRatio(Vector3 velocity, Transform transform)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        if (float.IsNaN(velocity.x) || float.IsInfinity(velocity.x)
            || float.IsNaN(velocity.y) || float.IsInfinity(velocity.y)
            || float.IsNaN(velocity.z) || float.IsInfinity(velocity.z))
        {
            throw new ArgumentException("速度には有限値を指定してください。", nameof(velocity));
        }

        if (_playerParams.MoveSpeed <= 0.0f)
        {
            return Vector2.zero;
        }

        // InverseTransformDirectionはスケールの影響を受けるため、回転のみで変換する。
        Vector3 local = Quaternion.Inverse(transform.rotation) * (velocity / _playerParams.MoveSpeed);
        Vector2 ratio = new Vector2(local.x, local.z);

        return ratio;
    }

    /// <summary>
    /// <para>経過時間が有効な値であることを検証します。</para>
    /// </summary>
    /// <param name="deltaTime">検証する経過時間（秒）。</param>
    /// <exception cref="ArgumentException"><paramref name="deltaTime"/> が負の値、NaN、または無限大の場合。</exception>
    private static void EnsureValidDeltaTime(float deltaTime)
    {
        if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            throw new ArgumentException("経過時間には0以上の有限値を指定してください。", nameof(deltaTime));
        }
    }
}
