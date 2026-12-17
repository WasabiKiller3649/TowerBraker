using UnityEngine;
using SimpleMan.VisualRaycast;
using System.Collections.Generic;
using R3;

/// <summary>
/// プレイヤーの攻撃処理、を担当する
/// コンボなどの状態は持たない
/// </summary>
public class PlayerCombat
{
    public Observable<PlayerAttack> OnAttacked => _onAttacked;
    private readonly PlayerAttackCaster _caster = default;
    private readonly PlayerAttackDataFactory _attackDataFactory = default;
    private readonly CompositeDisposable _disposables = default;
    private readonly Subject<PlayerAttack> _onAttacked = default;
    private readonly HashSet<IDamageable> _overHitGuards = default; 

    public PlayerCombat(PlayerAttackCaster caster, PlayerAttackDataFactory attackDataFactory) {
        _caster = caster;
        _attackDataFactory = attackDataFactory;

        _overHitGuards = new HashSet<IDamageable>();

        _disposables = new CompositeDisposable();

        _onAttacked = new Subject<PlayerAttack>().AddTo(_disposables);
    }

    /// <summary>
    /// AttackTypeに応じた攻撃処理を実行し、
    /// 当たったか、からぶったか、ガードされたかなどを返す
    /// </summary>
    /// <returns>The result of the attack hit check.</returns>
    public AttackHitResult Attack(PlayerAttack attackType)
    {
        //攻撃種（コンボ）によって変わる当たり判定をCastする
        //Cast時に、IDamageableを配列で取得する

        // Note : 必要な情報
        /*/
         * 攻撃する方向
         * 攻撃するサイズ（BoxCastならVector3、Sphereなら半径Float）
         * CastするLayer
         */
        List<IDamageable> targets = new List<IDamageable>();
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(attackType);

        // 攻撃判定をCastしターゲットを取得する
        CastResult castResult = _caster.GetCastResult(attackType, out Vector3 castOrigin);
        foreach (RaycastHit raycastHit in castResult.Hits)
        {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable))
            {
                // 取得したDamageableをターゲットにする
                targets.Add(damageable);
            }
        }

        foreach (IDamageable target in targets) {
            AttackHitResult hitResult = default;
            // 一度あてた相手には二度あてない
            if (!_overHitGuards.Contains(target)) {
                hitResult = target.TakeDamage(attackData.AttackDamage, castOrigin);
                _overHitGuards.Add(target);
            }
        }

        _onAttacked.OnNext(attackType);

        return AttackHitResult.None;
    }

    /// <summary>
    /// 重複ヒット防止を解除
    /// </summary>
    public void ClearOverHitGuard() {
        _overHitGuards.Clear();
    }

    /// <summary>
    /// currentAttackの次のコンボを返す
    /// </summary>
    /// <param name="currentAttack"></param>
    /// <returns></returns>
    public PlayerAttack GetNextAttack(PlayerAttack currentAttack) {
        switch (currentAttack) {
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