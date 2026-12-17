using SimpleMan.VisualRaycast;
using UnityEngine;
using VContainer;

/// <summary>
/// 攻撃判定をCastするクラス
/// </summary>
public class PlayerAttackCaster : MonoBehaviour {
    private PlayerAttackDataFactory _attackDataFactory = default;
    private LayerMask _targetLayer = default;

    [Inject]
    public void Construct(PlayerAttackDataFactory attackDataFactory, LayerMasksSettings layerMasksSettings) {
        _attackDataFactory = attackDataFactory;
        _targetLayer = layerMasksSettings.PlayerAttackTargetLayer;
    }

    /// <summary>
    /// AttackTypeに応じた形で判定をCastし取得結果を返す
    /// </summary>
    /// <param name="attackType"></param>
    /// <returns></returns>
    public CastResult GetCastResult(PlayerAttack attackType, out Vector3 castOrigin) {
        PlayerAttackCastShape shape = GetShape(attackType);
        castOrigin = transform.position;

        CastResult result = this.SphereCast(true, transform.position, transform.forward, shape.Radius, shape.Range, _targetLayer);

        return result;
    }

    private PlayerAttackCastShape GetShape(PlayerAttack attackType) {
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(attackType);

        return new PlayerAttackCastShape() {
            Radius = attackData.AttackCastRadius,
            Range = attackData.AttackCastDistance,
        };
    }
}