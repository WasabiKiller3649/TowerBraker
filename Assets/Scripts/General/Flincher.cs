using System;
using UnityEngine;

/// <summary>
/// <para>攻撃の発生位置から被弾方向を判定し、のけぞりアニメーションを再生します。</para>
/// </summary>
public class Flincher
{
    // 内積がこの値以上（前方から60度以内）の攻撃を正面からの被弾として扱います。
    private const float FRONT_DOT_THRESHOLD = 0.5f;

    private readonly IFlinchAnimation _flinchAnimation;
    private readonly Transform _user;

    /// <summary>
    /// <para>アニメーションの再生先と、被弾する対象を指定して初期化します。</para>
    /// </summary>
    /// <param name="flinchAnimation">のけぞりアニメーションの再生先。</param>
    /// <param name="user">被弾する対象のTransform。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public Flincher(IFlinchAnimation flinchAnimation, Transform user)
    {
        if (flinchAnimation == null)
        {
            throw new ArgumentNullException(nameof(flinchAnimation));
        }

        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        _flinchAnimation = flinchAnimation;
        _user = user;
    }

    /// <summary>
    /// <para>攻撃の発生位置から方向を判定し、のけぞりアニメーションを再生します。</para>
    /// <para>正面からの被弾ではBack、背面からの被弾ではForward、右側からの被弾ではRight、左側からの被弾ではLeftを再生します。</para>
    /// </summary>
    /// <param name="hitPosition">攻撃の発生位置（ワールド座標）。</param>
    public void Flinch(Vector3 hitPosition)
    {
        Vector3 directionToHit = hitPosition - _user.position;
        HitDirection directionType = GetHitDirection(directionToHit);
        _flinchAnimation.PlayFlinchAnimation(directionType);
    }

    /// <summary>
    /// <para>対象から攻撃の発生位置へ向かうベクトルから、被弾方向を判定します。</para>
    /// <para>高低差の影響を避けるため水平成分のみで判定し、距離に左右されないよう正規化します。</para>
    /// </summary>
    /// <param name="directionToHit">対象から攻撃の発生位置へ向かうベクトル。</param>
    /// <returns>被弾方向。水平成分が無い場合はForward。</returns>
    private HitDirection GetHitDirection(Vector3 directionToHit)
    {
        Vector3 flatDirection = directionToHit;
        flatDirection.y = 0.0f;

        if (flatDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return HitDirection.Forward;
        }

        flatDirection.Normalize();

        Vector3 flatForward = _user.forward;
        flatForward.y = 0.0f;
        flatForward.Normalize();

        Vector3 flatRight = _user.right;
        flatRight.y = 0.0f;
        flatRight.Normalize();

        float forwardDot = Vector3.Dot(flatDirection, flatForward);

        if (forwardDot >= FRONT_DOT_THRESHOLD)
        {
            return HitDirection.Back;
        }

        if (forwardDot <= -FRONT_DOT_THRESHOLD)
        {
            return HitDirection.Forward;
        }

        float rightDot = Vector3.Dot(flatDirection, flatRight);
        return rightDot >= 0.0f ? HitDirection.Right : HitDirection.Left;
    }
}
