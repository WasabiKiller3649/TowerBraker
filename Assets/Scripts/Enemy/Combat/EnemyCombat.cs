using System.Collections.Generic;
using UnityEngine;
using SimpleMan.VisualRaycast;

public class EnemyCombat {
    private readonly EnemyAttackCaster _attackCaster = default;
    private readonly List<IDamageable> _overHitGuards = default;

    public EnemyCombat(EnemyAttackCaster attackCaster) {
        _attackCaster = attackCaster;
    }

    public AttackHitResult Attack(EnemyAttackData attackData) {
        //攻撃種（コンボ）によって変わる当たり判定をCastする
        //Cast時に、IDamageableを配列で取得する

        List<IDamageable> targets = new List<IDamageable>();

        // 攻撃判定をCastしターゲットを取得する
        CastResult castResult = _attackCaster.GetCastResult(attackData, out Vector3 castOrigin);
        foreach (RaycastHit raycastHit in castResult.Hits) {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable)) {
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

        return AttackHitResult.None;
    }

    /// <summary>
    /// 重複ヒット防止を解除
    /// </summary>
    public void ClearOverHitGuard() {
        _overHitGuards.Clear();
    }
}