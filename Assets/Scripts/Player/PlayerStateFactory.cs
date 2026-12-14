using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>プレイヤーの状態を生成します。生成はVContainerに委ねます。</para>
/// </summary>
public sealed class PlayerStateFactory
{
    private readonly IObjectResolver _objectResolver;

    /// <summary>
    /// <para>状態の生成に使うオブジェクトリゾルバーを指定して初期化します。</para>
    /// </summary>
    /// <param name="objectResolver">状態の生成元。</param>
    /// <exception cref="ArgumentNullException"><paramref name="objectResolver"/> が null の場合。</exception>
    public PlayerStateFactory(IObjectResolver objectResolver)
    {
        _objectResolver = objectResolver ?? throw new ArgumentNullException(nameof(objectResolver));
    }

    /// <summary>
    /// <para>指定した種類の状態を生成します。</para>
    /// </summary>
    /// <param name="state">生成する状態の種類。</param>
    /// <returns>状態。未実装の種類の場合は null。</returns>
    public BasePlayerState GetPlayerState(PlayerState state)
    {
        switch (state)
        {
            case PlayerState.Idle:
                return _objectResolver.Resolve<PlayerIdleState>();
            case PlayerState.Attack:
                return _objectResolver.Resolve<PlayerAttackState>();
            case PlayerState.Move:
                return _objectResolver.Resolve<PlayerMoveState>();
            case PlayerState.Dodge:
                return _objectResolver.Resolve<PlayerDodgeState>();
            default:
                // DamagedとDeadは未実装のため、遷移が握りつぶされたことに気付けるよう警告する。
                Debug.LogWarning($"未実装のプレイヤー状態 {state} への遷移は行われませんでした。");
                return null;
        }
    }

    /// <summary>
    /// <para>指定した種類の状態を生成します。<see cref="GetPlayerState"/> と同じです。</para>
    /// </summary>
    /// <param name="state">生成する状態の種類。</param>
    /// <returns>状態。未実装の種類の場合は null。</returns>
    public BasePlayerState GetPlaeyrState(PlayerState state)
    {
        return GetPlayerState(state);
    }
}
