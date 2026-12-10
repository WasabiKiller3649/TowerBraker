using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動、回転、アニメーション、攻撃を統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private MainSceneInputReceiver _inputReceiver;

    private MoveContext _moveContext;
    private RotateContext _rotateContext;
    private PlayerMovement _movement;
    private PlayerCombat _combat;
    private PlayerParams _playerParams;
    private BaseAnimatorController _animatorController;
    private IMoveApply _moveApply;
    private IVelocityProvider _velocityProvider;
    private IRotateApply _rotateApply;
    private Transform _playerTransform;

    /// <summary>
    /// <para>攻撃入力の参照設定を確認します。</para>
    /// </summary>
    private void Awake()
    {
        if (_inputReceiver == null)
        {
            Debug.LogError("攻撃入力の参照が設定されていません。", this);
        }
    }

    /// <summary>
    /// <para>移動、回転、アニメーション、攻撃に必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="combat">攻撃判定の発生。</param>
    /// <param name="playerParams">攻撃判定の半径と距離。</param>
    /// <param name="animatorController">アニメーションの制御。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="velocityProvider">現在の速度の取得。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <param name="playerTransform">操作対象のTransform。移動・回転の適用先と同一のものを指定します。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerController Initialize(MoveContext moveContext, RotateContext rotateContext,
        PlayerMovement movement, PlayerCombat combat, PlayerParams playerParams,
        BaseAnimatorController animatorController,
        IMoveApply moveApply, IVelocityProvider velocityProvider,
        IRotateApply rotateApply, Transform playerTransform)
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

        if (combat == null)
        {
            throw new ArgumentNullException(nameof(combat));
        }

        if (playerParams == null)
        {
            throw new ArgumentNullException(nameof(playerParams));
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

        _moveContext = moveContext;
        _rotateContext = rotateContext;
        _movement = movement;
        _combat = combat;
        _playerParams = playerParams;
        _animatorController = animatorController;
        _moveApply = moveApply;
        _velocityProvider = velocityProvider;
        _rotateApply = rotateApply;
        _playerTransform = playerTransform;

        return this;
    }

    /// <summary>
    /// <para>移動と回転を算出して適用し、アニメーションへ速度を反映して、攻撃入力で攻撃します。</para>
    /// </summary>
    private void Update()
    {
        if (_moveContext == null || _rotateContext == null || _movement == null
            || _combat == null || _playerParams == null
            || _animatorController == null || _moveApply == null
            || _velocityProvider == null || _rotateApply == null || _playerTransform == null)
        {
            return;
        }

        float deltaTime = Time.deltaTime;
        _moveContext.AddMoveValue(_movement.GetMoveValue(deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);

        // 速度割合を今フレームの向きで求めるため、回転を先に適用する。
        _rotateContext.AddRotation(_movement.GetRotation(deltaTime, _playerTransform.rotation));
        _rotateApply.ApplyRotation(_rotateContext.ConsumeRotation());

        Vector2 ratio = _movement.GetVelocityRatio(_velocityProvider.Velocity, _playerTransform);
        _animatorController.SetHorizontalSpeed(ratio.sqrMagnitude);

        if (_inputReceiver != null && _inputReceiver.WasPressedAttack)
        {
            _combat.Attack(_playerTransform.position, _playerTransform.forward,
                _playerParams.AttackCastRadius, _playerParams.AttackRange);
        }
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
