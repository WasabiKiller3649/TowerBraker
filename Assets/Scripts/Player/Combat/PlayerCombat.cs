using System;
using System.Collections.Generic;
using R3;
using SimpleMan.VisualRaycast;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの攻撃処理を担当します。コンボなどの状態は持ちません。</para>
/// </summary>
public sealed class PlayerCombat
{
    private readonly PlayerAttackCaster _caster;
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly Subject<PlayerAttack> _onAttacked = new Subject<PlayerAttack>();
    private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();

    // 重複ヒット防止の対象。ClearOverHitGuard() で解除します。
    private readonly HashSet<IDamageable> _overHitGuards = new HashSet<IDamageable>();

    /// <summary>
    /// <para>攻撃判定のCastと、攻撃データの取得元を指定して初期化します。</para>
    /// </summary>
    /// <param name="caster">攻撃判定のCast。</param>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerCombat(PlayerAttackCaster caster, PlayerAttackDataFactory attackDataFactory)
    {
        if (caster == null)
        {
            throw new ArgumentNullException(nameof(caster));
        }

        _caster = caster;
        _attackDataFactory = attackDataFactory
            ?? throw new ArgumentNullException(nameof(attackDataFactory));
    }

    /// <summary>
    /// <para>攻撃が発生したときに、発生したコンボ段階を通知します。</para>
    /// </summary>
    public Observable<PlayerAttack> OnAttacked => _onAttacked;

    /// <summary>
    /// <para>指定したコンボ段階の攻撃処理を実行し、当たった対象へダメージを与えます。</para>
    /// </summary>
    /// <param name="attackType">コンボ段階。</param>
    /// <returns>1体以上に当たった場合はHit、当たらなかった場合はNone。攻撃データが無い場合もNoneです。</returns>
    public AttackHitResult Attack(PlayerAttack attackType)
    {
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(attackType);

        if (attackData == null)
        {
            return AttackHitResult.None;
        }

        // 攻撃判定をCastしターゲットを取得する。
        CastResult castResult = _caster.GetCastResult(attackType, out Vector3 castOrigin);

        // 同じ対象に複数のColliderがあっても、1回の攻撃で複数回ダメージを与えない。
        _targets.Clear();

        if (castResult.Hits != null)
        {
            foreach (RaycastHit raycastHit in castResult.Hits)
            {
                if (raycastHit.collider != null
                    && raycastHit.collider.TryGetComponent(out IDamageable damageable))
                {
                    _targets.Add(damageable);
                }
            }
        }

        foreach (IDamageable target in _targets)
        {
            // 一度当てた相手には二度当てない。
            if (!_overHitGuards.Contains(target))
            {
                target.TakeDamage(attackData.AttackDamage, castOrigin);
                _overHitGuards.Add(target);
            }
        }

        _onAttacked.OnNext(attackType);

        return _targets.Count > 0 ? AttackHitResult.Hit : AttackHitResult.None;
    }

    /// <summary>
    /// <para>重複ヒット防止を解除します。</para>
    /// </summary>
    public void ClearOverHitGuard()
    {
        _overHitGuards.Clear();
    }

    /// <summary>
    /// <para>次のコンボ段階を取得します。</para>
    /// </summary>
    /// <param name="currentAttack">現在のコンボ段階。</param>
    /// <returns>次のコンボ段階。</returns>
    public PlayerAttack GetNextAttack(PlayerAttack currentAttack)
    {
        switch (currentAttack)
        {
            case PlayerAttack.Attack1:
                return PlayerAttack.Attack2;
            case PlayerAttack.Attack2:
                return PlayerAttack.Attack3;
            case PlayerAttack.Attack3:
                return PlayerAttack.Attack1;
            default:
                return PlayerAttack.Attack1;
        }
    }
}
