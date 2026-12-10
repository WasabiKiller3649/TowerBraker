using System;

/// <summary>
/// <para>プレイヤーの状態を表すクラスの基底クラスです。</para>
/// </summary>
public abstract class BasePlayerState
{
    protected readonly PlayerContext _context;
    protected readonly PlayerStateFactory _stateFactory;
    protected readonly PlayerAnimator _animator;

    /// <summary>
    /// <para>状態が参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="context">プレイヤー共通のデータと操作。</param>
    /// <param name="stateFactory">遷移先の状態の生成。</param>
    /// <param name="playerAnimator">アニメーションの制御。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    protected BasePlayerState(PlayerContext context, PlayerStateFactory stateFactory,
        PlayerAnimator playerAnimator)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _stateFactory = stateFactory ?? throw new ArgumentNullException(nameof(stateFactory));
        _animator = playerAnimator ?? throw new ArgumentNullException(nameof(playerAnimator));
    }

    /// <summary>
    /// <para>この状態に入ったときに呼ばれます。</para>
    /// </summary>
    public virtual void OnEnter()
    {
    }

    /// <summary>
    /// <para>この状態の更新を行います。</para>
    /// <para>Animatorを進める処理は二重更新を防ぐためここでは行わず、
    /// PlayerControllerのLateUpdateだけが担います。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    public virtual BasePlayerState OnUpdate(float deltaTime)
    {
        return OnStateUpdate(deltaTime);
    }

    /// <summary>
    /// <para>この状態固有の更新を行います。</para>
    /// </summary>
    /// <param name="deltaTime">前回の更新からの経過時間（秒）。</param>
    /// <returns>次に遷移する状態。遷移しない場合はこの状態自身を返します。</returns>
    protected virtual BasePlayerState OnStateUpdate(float deltaTime)
    {
        return this;
    }

    /// <summary>
    /// <para>この状態から出るときに呼ばれます。</para>
    /// </summary>
    public virtual void OnExit()
    {
    }
}
