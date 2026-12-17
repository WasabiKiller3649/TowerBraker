using SimpleMan.VisualRaycast;
using UnityEngine;
using VContainer;

public class EnemyAttackCaster : MonoBehaviour {
    private LayerMask _targetLayer = default;

    [Inject]
    public void Construct(LayerMasksSettings layerMasksSettings) {
        _targetLayer = layerMasksSettings.PlayerAttackTargetLayer;
    }

    /// <summary>
    /// AttackTypeに応じた形で判定をCastし取得結果を返す
    /// </summary>
    /// <param name="attackType"></param>
    /// <returns></returns>
    public CastResult GetCastResult(EnemyAttackData attackData, out Vector3 castOrigin) {
        AttackCastShape shape = GetShape(attackData);
        castOrigin = transform.position;

        CastResult result = this.SphereCast(true, transform.position, transform.forward, shape.Radius, shape.Range, _targetLayer);

        return result;
    }

    private AttackCastShape GetShape(EnemyAttackData attackData) {
        return new AttackCastShape() {
            Radius = attackData.AttackCastRadius,
            Range = attackData.AttackCastDistance,
        };
    }
}