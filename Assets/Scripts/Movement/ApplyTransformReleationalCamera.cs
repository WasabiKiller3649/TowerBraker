using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>移動量をカメラ基準の方向へ変換してTransformへ適用します。</para>
/// </summary>
public sealed class ApplyTransformReleationalCamera : IMoveTarget
{
    private readonly Transform _applyTarget;
    private readonly CameraReleationalDirection _cameraReleationalDirection;

    /// <summary>
    /// <para>適用先とカメラ基準の方向変換を指定して初期化します。</para>
    /// </summary>
    /// <param name="applyTarget">移動量を適用するTransform。</param>
    /// <param name="cameraReleational">カメラ基準の方向変換。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または <paramref name="applyTarget"/> が破棄済みオブジェクトの場合。</exception>
    [Inject]
    public ApplyTransformReleationalCamera(Transform applyTarget, CameraReleationalDirection cameraReleational)
    {
        if (applyTarget == null)
        {
            throw new ArgumentNullException(nameof(applyTarget));
        }

        _applyTarget = applyTarget;
        _cameraReleationalDirection = cameraReleational ?? throw new ArgumentNullException(nameof(cameraReleational));
    }

    /// <summary>
    /// <para>移動量の大きさを保ったままカメラ基準の方向へ変換し、Transformへ加算します。</para>
    /// </summary>
    /// <param name="moveValue">適用する移動量。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">適用先のTransformが破棄されている場合。</exception>
    public void Move(Vector3 moveValue)
    {
        MoveValueValidator.EnsureFinite(moveValue, nameof(moveValue));

        if (_applyTarget == null)
        {
            throw new InvalidOperationException("適用先のTransformが破棄されています。");
        }

        Vector3 cameraDirection = _cameraReleationalDirection.GetCameraReleationalDirection(moveValue);
        _applyTarget.position += cameraDirection * moveValue.magnitude;
    }
}
