using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>入力方向をカメラの向きに合わせた方向へ変換します。</para>
/// </summary>
public sealed class CameraReleationalDirection
{
    private readonly Transform _cameraTransform;

    /// <summary>
    /// <para>基準にするカメラのTransformを指定して初期化します。</para>
    /// </summary>
    /// <param name="cameraTransform">基準にするカメラのTransform。</param>
    /// <exception cref="ArgumentNullException"><paramref name="cameraTransform"/> が null の場合、または破棄済みオブジェクトの場合。</exception>
    [Inject]
    public CameraReleationalDirection(Transform cameraTransform)
    {
        if (cameraTransform == null)
        {
            throw new ArgumentNullException(nameof(cameraTransform));
        }

        _cameraTransform = cameraTransform;
    }

    /// <summary>
    /// <para>入力方向を、カメラの水平方向の向きに合わせた単位ベクトルへ変換します。</para>
    /// </summary>
    /// <param name="direction">変換する入力方向。xが右方向、zが前方向、yが高さ方向です。</param>
    /// <returns>カメラ基準へ変換した単位ベクトル。入力がゼロベクトルの場合はゼロベクトルです。</returns>
    /// <exception cref="ArgumentException"><paramref name="direction"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">カメラのTransformが破棄されている場合。</exception>
    public Vector3 GetCameraReleationalDirection(Vector3 direction)
    {
        if (!IsFinite(direction.x) || !IsFinite(direction.y) || !IsFinite(direction.z))
        {
            throw new ArgumentException("方向には有限値を指定してください。", nameof(direction));
        }

        if (_cameraTransform == null)
        {
            throw new InvalidOperationException("カメラのTransformが破棄されています。");
        }

        Vector3 right = _cameraTransform.right;
        Vector3 forward = _cameraTransform.forward;

        right.y = 0.0f;
        forward.y = 0.0f;

        Vector3 cameraDirection = direction.x * right.normalized + direction.z * forward.normalized;
        cameraDirection.y = direction.y;

        return cameraDirection.normalized;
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
