using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤー内で共通して扱う入力、Transform、攻撃を保持します。</para>
/// </summary>
public sealed class PlayerContext
{
    private readonly PlayerInputProvider _inputProvider;
    private readonly Transform _transform;
    private readonly PlayerCombat _combat;

    /// <summary>
    /// <para>入力、対象Transform、攻撃処理を指定して初期化します。</para>
    /// </summary>
    /// <param name="inputProvider">バッファ済み入力の取得。</param>
    /// <param name="transform">プレイヤーのTransform。</param>
    /// <param name="combat">攻撃処理。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerContext(PlayerInputProvider inputProvider, Transform transform, PlayerCombat combat)
    {
        _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));

        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
    }

    /// <summary>
    /// <para>バッファ内に攻撃入力があるかどうかを取得します。</para>
    /// </summary>
    public bool ShouldAttack => _inputProvider.ExistsAttackInput();

    /// <summary>
    /// <para>バッファ内の移動入力を取得します。無い場合は零ベクトルです。</para>
    /// </summary>
    public Vector2 MoveInput => _inputProvider.ExistsMoveInput(out Vector2 moveInput)
        ? moveInput
        : Vector2.zero;

    /// <summary>
    /// <para>プレイヤーの現在の回転を取得します。</para>
    /// </summary>
    public Quaternion Rotation => _transform.rotation;

    /// <summary>
    /// <para>攻撃クールタイム中かどうかを取得します。</para>
    /// </summary>
    public bool IsAttacked => _combat.IsAttacked;

    /// <summary>
    /// <para>プレイヤーの位置と前方へ攻撃します。</para>
    /// </summary>
    public void Attack()
    {
        // 同じ攻撃入力がバッファ内に残って再攻撃しないよう、先に消費する。
        _inputProvider.ConsumeAttackInput();
        _combat.Attack(_transform.position, _transform.forward);
    }

    /// <summary>
    /// <para>攻撃クールタイムの経過時間を進めます。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public void UpdateAttackCool(float deltaTime)
    {
        _combat.UpdateElapsedTime(deltaTime);
    }
}
