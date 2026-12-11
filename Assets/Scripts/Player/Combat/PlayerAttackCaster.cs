using SimpleMan.VisualRaycast;
using UnityEngine;

/// <summary>
/// 攻撃判定をCastするクラス
/// </summary>
public class PlayerAttackCaster : MonoBehaviour {
    private readonly LayerMask _targetLayer = default;

    /// <summary>
    /// AttackTypeに応じた形で判定をCastし取得結果を返す
    /// </summary>
    /// <param name="attackType"></param>
    /// <returns></returns>
    public CastResult GetCastResult(PlayerAttack attackType, out Vector3 castOrigin) {
        PlayerAttackCastShape shape = GetShape(attackType);
        castOrigin = transform.position;

        CastResult result = this.SphereCast(transform.position, transform.forward, shape.Radius, shape.Range, _targetLayer);

        return result;
    }

    private PlayerAttackCastShape GetShape(PlayerAttack attackType) {
        switch(attackType) {
            default:
                return default;
        }
    }
}