using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動、回転、アニメーションを統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    private MoveContext _moveContext;
    private RotateContext _rotateContext;
    private PlayerMovement _movement;
    private BaseAnimatorController _animatorController;
    private IMoveApply _moveApply;
    private IVelocityProvider _velocityProvider;
    private IRotateApply _rotateApply;

    /// <summary>
    /// <para>移動、回転、アニメーションに必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="animatorController">アニメーションの制御。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="velocityProvider">現在の速度の取得。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerController Initialize(MoveContext moveContext, RotateContext rotateContext,
        PlayerMovement movement,
        BaseAnimatorController animatorController,
        IMoveApply moveApply, IVelocityProvider velocityProvider,
        IRotateApply rotateApply)
    {
        if (moveContext == null)
        {
            throw new ArgumentNullException(nameof(moveContext));
        }

        if (rotateContext == null)
        {
            throw new ArgumentNullException(nameof(rotateContext));
        }

        if (movement == null)
        {
            throw new ArgumentNullException(nameof(movement));
        }

        if (animatorController == null)
        {
            throw new ArgumentNullException(nameof(animatorController));
        }

        if (moveApply == null)
        {
            throw new ArgumentNullException(nameof(moveApply));
        }

        if (velocityProvider == null)
        {
            throw new ArgumentNullException(nameof(velocityProvider));
        }

        if (rotateApply == null)
        {
            throw new ArgumentNullException(nameof(rotateApply));
        }

        _moveContext = moveContext;
        _rotateContext = rotateContext;
        _movement = movement;
        _animatorController = animatorController;
        _moveApply = moveApply;
        _velocityProvider = velocityProvider;
        _rotateApply = rotateApply;

        return this;
    }

    /// <summary>
    /// <para>移動と回転を算出して適用し、アニメーションへ速度を反映します。</para>
    /// </summary>
    private void Update()
    {
        if (_moveContext == null || _rotateContext == null || _movement == null
            || _animatorController == null || _moveApply == null
            || _velocityProvider == null || _rotateApply == null)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);

        Vector2 ratio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animatorController.SetHorizontalSpeed(ratio);

        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, transform.rotation));
        _rotateApply.ApplyRotation(_rotateContext.ConsumeRotation());
    }

    /// <summary>
    /// <para>アニメーションを再生します。</para>
    /// </summary>
    private void LateUpdate()
    {
        if (_animatorController == null)
        {
            return;
        }

        _animatorController.PlayAnimation(Time.deltaTime);
    }
}
