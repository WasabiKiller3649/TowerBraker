using System;
using System.Collections.Generic;
using R3;
using SimpleMan.VisualRaycast;
using UnityEngine;

/// <summary>
/// <para>プレイヤーのコンボ攻撃判定を発生させ、当たった対象へダメージを与えます。</para>
/// </summary>
public sealed class PlayerCombat
{
    private readonly Component _user;
    private readonly PlayerAttackDataFactory _attackDataFactory;
    private readonly Subject<PlayerAttack> _onAttacked = new Subject<PlayerAttack>();
    private readonly HashSet<IDamageable> _targets = new HashSet<IDamageable>();

    private PlayerAttack _currentAttackCombo;
    private bool _isAttacked;
    private float _elapsedTime;
    private float _activeAttackCoolTime;

    /// <summary>
    /// <para>攻撃の使用者と攻撃データの取得元を指定して初期化します。</para>
    /// </summary>
    /// <param name="user">攻撃の使用者。自身への判定を除外するために使います。</param>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerCombat(Component user, PlayerAttackDataFactory attackDataFactory)
    {
        if (user == null)
        {
            throw new ArgumentNullException(nameof(user));
        }

        if (attackDataFactory == null)
        {
            throw new ArgumentNullException(nameof(attackDataFactory));
        }

        _user = user;
        _attackDataFactory = attackDataFactory;
    }

    /// <summary>
    /// <para>攻撃が発生したときに、発生したコンボ段階を通知します。</para>
    /// </summary>
    public Observable<PlayerAttack> OnAttacked => _onAttacked;

    /// <summary>
    /// <para>攻撃後のクールタイム中かどうかを取得します。</para>
    /// </summary>
    public bool IsAttacked => _isAttacked;

    /// <summary>
    /// <para>現在のコンボ段階の球状攻撃判定を発生させ、当たった対象へダメージを与えて次の段階へ進めます。</para>
    /// </summary>
    /// <param name="castOrigin">判定の開始位置。</param>
    /// <param name="castDirection">判定の方向。</param>
    /// <returns>1体以上に当たった場合はHit、当たらなかった場合はNone。攻撃データが無い場合もNone。</returns>
    public AttackHitResult Attack(Vector3 castOrigin, Vector3 castDirection)
    {
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(_currentAttackCombo);

        if (attackData == null)
        {
            // 有効な攻撃データが無い場合はコンボを進めず、最初の段階へ戻す。
            _currentAttackCombo = PlayerAttack.Attack1;
            return AttackHitResult.None;
        }

        PlayerAttack attackedCombo = _currentAttackCombo;
        _currentAttackCombo = GetNextAttack(_currentAttackCombo);

        CastResult castResult = _user.SphereCast(true, castOrigin, castDirection,
            attackData.AttackCastRadius, attackData.AttackCastDistance);

        // 同じ対象に複数のColliderがあっても、1回の攻撃で複数回ダメージを与えない。
        _targets.Clear();
        foreach (RaycastHit raycastHit in castResult.Hits)
        {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable))
            {
                _targets.Add(damageable);
            }
        }

        foreach (IDamageable target in _targets)
        {
            target.TakeDamage(attackData.AttackDamage, castOrigin);
        }

        // 購読側の処理で例外が出てもクールタイム状態が壊れないよう、通知より先に状態を確定する。
        // クールタイムが0の場合は移動・次の攻撃を止めない。
        _activeAttackCoolTime = attackData.AttackCoolTime;
        _elapsedTime = 0.0f;
        _isAttacked = _activeAttackCoolTime > 0.0f;
        _onAttacked.OnNext(attackedCombo);

        return _targets.Count > 0 ? AttackHitResult.Hit : AttackHitResult.None;
    }

    /// <summary>
    /// <para>攻撃後のクールタイムの経過時間を進め、終了したら攻撃可能に戻します。</para>
    /// </summary>
    /// <param name="deltaTime">前フレームからの経過時間（秒）。</param>
    public void UpdateElapsedTime(float deltaTime)
    {
        if (!_isAttacked || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0.0f)
        {
            return;
        }

        _elapsedTime += deltaTime;

        if (_elapsedTime >= _activeAttackCoolTime)
        {
            _isAttacked = false;
            _elapsedTime = 0.0f;
        }
    }

    /// <summary>
    /// <para>次のコンボ段階を取得します。</para>
    /// </summary>
    /// <param name="currentAttack">現在のコンボ段階。</param>
    /// <returns>次のコンボ段階。</returns>
    private static PlayerAttack GetNextAttack(PlayerAttack currentAttack)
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
