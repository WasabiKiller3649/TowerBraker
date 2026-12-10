using UnityEngine;
using SimpleMan.VisualRaycast;
using System.Collections.Generic;

public class PlayerCombat
{
    private readonly Component _user = default;
    private PlayerAttack _currentAttackCombo = PlayerAttack.Attack1;
    private readonly PlayerAttackDataFactory _attackDataFactory = default;

    public PlayerCombat(Component user, PlayerAttackDataFactory attackDataFactory) {
        _user = user;
        _attackDataFactory = attackDataFactory;
    }

    public AttackHitResult Attack(Vector3 castOrigin, Vector3 castDirection)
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
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(_currentAttackCombo);

        CastResult castResult = _user.SphereCast(true, castOrigin, castDirection, 
            attackData.AttackCastRadius, attackData.AttackCastDistance);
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
            target.TakeDamage(attackData.AttackDamage, castOrigin);
        }

        _currentAttackCombo = GetNextAttack(_currentAttackCombo);

        return AttackHitResult.None;
    }

    private PlayerAttack GetNextAttack(PlayerAttack currentAttack) {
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