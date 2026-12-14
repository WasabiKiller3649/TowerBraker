using System;
using R3;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>プレイヤーの状態更新と、アニメーションへの速度反映を統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    private PlayerStateMachine _stateMachine;
    private PlayerAnimator _animator;
    private IVelocityProvider _velocityProvider;
    private PlayerMovement _movement;

    /// <summary>
    /// <para>VContainer用の初期化メソッドです。</para>
    /// </summary>
    /// <param name="stateMachine">プレイヤーの状態遷移。</param>
    /// <param name="combat">攻撃処理。攻撃発生をアニメーションへ通知するために使います。</param>
    /// <param name="animator">アニメーションの制御。</param>
    /// <param name="movement">移動量と回転の算出。</param>
    /// <param name="velocityProvider">現在の速度の取得。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    [Inject]
    public PlayerController Construct(PlayerStateMachine stateMachine, PlayerCombat combat,
        PlayerAnimator animator, PlayerMovement movement,
        IVelocityProvider velocityProvider)
    {
        _stateMachine = stateMachine ?? throw new ArgumentNullException(nameof(stateMachine));

        if (combat == null)
        {
            throw new ArgumentNullException(nameof(combat));
        }

        if (animator == null)
        {
            throw new ArgumentNullException(nameof(animator));
        }

        _animator = animator;
        _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        _velocityProvider = velocityProvider
            ?? throw new ArgumentNullException(nameof(velocityProvider));

        // 攻撃アニメーションは攻撃発生イベントで切り替える。購読はこのオブジェクトの破棄時に解除される。
        combat.OnAttacked.Subscribe(value => animator.SetPlayerAttack(value))
            .AddTo(this);

        return this;
    }

    /// <summary>
    /// <para>現在の状態を更新し、速度割合をアニメーションへ反映します。</para>
    /// </summary>
    private void Update()
    {
        if (_stateMachine == null)
        {
            return;
        }

        _stateMachine.OnUpdate(Time.deltaTime);

        Vector2 velocityRatio = _movement.GetVelocityRatio(_velocityProvider.Velocity, transform);
        _animator.SetHorizontalSpeed(velocityRatio.sqrMagnitude);
    }
}
