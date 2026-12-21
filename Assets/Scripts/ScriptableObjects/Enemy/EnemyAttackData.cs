using UnityEngine;

[CreateAssetMenu(fileName = "EnemyAttackData", menuName = "ScriptableObjects/EnemyAttackData", order = 1)]
public class EnemyAttackData : ScriptableObject {
    [Header("Shape")]
    [SerializeField] private float _attackCastRadius = 0.0f;
    [SerializeField] private float _attackCastDistance = 0.0f;
    [Header("Damage")]
    [SerializeField] private float _attackDamage = 0.0f;

    [Header("Settings")]
    [SerializeField] private float _weight = 0.0f;
    [SerializeField] private float _maxDistance = 0.0f;

    [Header("Type")]
    [SerializeField] private EnemyAttackType _attackType = default;

    /// <summary>
    /// 攻撃可能距離内にいるか
    /// </summary>
    /// <param name="distance"></param>
    /// <returns></returns>
    public bool IsInRange(float distance) {
        return distance <= MaxDistance;
    }

    public float AttackDamage => _attackDamage;
    public float AttackCastRadius => _attackCastRadius;
    public float AttackCastDistance => _attackCastDistance;
    public float Weight => _weight;
    public float MaxDistance => _maxDistance;
    public EnemyAttackType AttackType => _attackType;
}