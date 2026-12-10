using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動、回転、アニメーション、攻撃を統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    private MainSceneInputReceiver _inputReceiver;
    private MoveContext _moveContext;
    private RotateContext _rotateContext;
    private PlayerMovement _movement;
    private PlayerCombat _combat;
    private BaseAnimatorController _animatorController;
    private IMoveApply _moveApply;
    private IVelocityProvider _velocityProvider;
    private IRotateApply _rotateApply;
    private Transform _playerTransform;
    private bool _isInitialized;

    /// <summary>
    /// <para>移動、回転、アニメーション、攻撃に必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="inputReceiver">攻撃入力の読み取り。</param>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="combat">攻撃判定の発生。</param>
    /// <param name="animatorController">アニメーションの制御。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="velocityProvider">現在の速度の取得。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <param name="playerTransform">操作対象のTransform。移動・回転の適用先と同一のものを指定します。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerController Initialize(MainSceneInputReceiver inputReceiver,
        MoveContext moveContext, RotateContext rotateContext,
        PlayerMovement movement, PlayerCombat combat,
        BaseAnimatorController animatorController,
        IMoveApply moveApply, IVelocityProvider velocityProvider,
        IRotateApply rotateApply, Transform playerTransform)
    {
        if (inputReceiver == null)
        {
            throw new ArgumentNullException(nameof(inputReceiver));
        }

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

        if (combat == null)
        {
            throw new ArgumentNullException(nameof(combat));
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

        if (playerTransform == null)
        {
            throw new ArgumentNullException(nameof(playerTransform));
        }

        _inputReceiver = inputReceiver;
        _moveContext = moveContext;
        _rotateContext = rotateContext;
        _movement = movement;
        _combat = combat;
        _animatorController = animatorController;
        _moveApply = moveApply;
        _velocityProvider = velocityProvider;
        _rotateApply = rotateApply;
        _playerTransform = playerTransform;
        _isInitialized = true;

        return this;
    }

    /// <summary>
    /// <para>移動と回転を算出し、アニメーションへ速度を反映して、攻撃入力で攻撃します。攻撃クールタイム中は移動と回転を適用しません。</para>
    /// </summary>
    private void Update()
    {
        if (!_isInitialized)
        {
            return;
        }

        float deltaTime = Time.deltaTime;

        // StateMachineはまだ配線されていないため、移動量と回転の算出はここで行う。
        // 配線時はPlayerMoveState側と二重に累積しないよう、こちらを削除すること。
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _playerTransform.rotation));

        UpdateAnimatorSpeed();
        HandleAttack(deltaTime);
        ApplyMovementUnlessAttacked();
    }

    /// <summary>
    /// <para>アニメーションを再生します。</para>
    /// </summary>
    private void LateUpdate()
    {
        if (!_isInitialized)
        {
            return;
        }

        _animatorController.UpdateAnimator(Time.deltaTime);
    }

    /// <summary>
    /// <para>現在の速度割合をアニメーションへ反映します。</para>
    /// </summary>
    private void UpdateAnimatorSpeed()
    {
        Vector2 ratio = _movement.GetVelocityRatio(_velocityProvider.Velocity, _playerTransform);
        _animatorController.SetHorizontalSpeed(ratio.sqrMagnitude);
    }

    /// <summary>
    /// <para>攻撃クールタイムを進め、攻撃可能であれば攻撃入力を受け付けます。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    private void HandleAttack(float deltaTime)
    {
        // クールタイムが明けるフレームの攻撃入力も受け付けるため、先に経過時間を進める。
        _combat.UpdateElapsedTime(deltaTime);

        if (!_combat.IsAttacked && _inputReceiver.WasPressedAttack)
        {
            _combat.Attack(_playerTransform.position, _playerTransform.forward);
        }
    }

    /// <summary>
    /// <para>攻撃クールタイム中でなければ、累積した移動量と回転を適用します。</para>
    /// </summary>
    private void ApplyMovementUnlessAttacked()
    {
        // 攻撃クールタイム中は、そのフレームの移動量と回転を破棄して移動できないようにする。
        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();

        if (!_combat.IsAttacked)
        {
            _rotateApply.ApplyRotation(rotation);
            _moveApply.Move(moveValue);
        }
    }
}
