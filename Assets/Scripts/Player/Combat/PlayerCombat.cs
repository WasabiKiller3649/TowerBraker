using UnityEngine;
using SimpleMan.VisualRaycast;
using System.Collections.Generic;

public class PlayerCombat
{
    private readonly Component _user = default;

    // 攻撃データ
    private IAttackDamageProvider _attackDamageProvider = default;

    public PlayerCombat(Component user, IAttackDamageProvider attackDamageProvider) {
        _user = user;
        _attackDamageProvider = attackDamageProvider;
    }

    public AttackHitResult Attack(Vector3 castOrigin, Vector3 castDirection, float castRadius, float castDistance)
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

        CastResult castResult = _user.SphereCast(true, castOrigin, castDirection, castRadius, castDistance);
        foreach (RaycastHit raycastHit in castResult.Hits)
        {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable))
            {
                // 取得したDamageableをターゲットにする
                targets.Add(damageable);
            }
        }

        foreach (IDamageable target in targets)
        {
            target.TakeDamage(_attackDamageProvider.AttackDamage, castOrigin);
        }

        return AttackHitResult.None;
    }
}