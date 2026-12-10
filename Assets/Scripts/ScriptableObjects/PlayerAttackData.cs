using UnityEngine;

public class PlayerAttackData : ScriptableObject {
    [SerializeField] private PlayerAttack _attackType = PlayerAttack.Attack1;

    [SerializeField] private float _attackDamage = 0.0f;
    [SerializeField] private float _attackCastRadius = 0.0f;
    [SerializeField] private float _attackCastDistance = 0.0f;

    public PlayerAttack AttackType => _attackType;
    public float AttackDamage => _attackDamage;
    public float AttackCastRadius => _attackCastRadius;
    public float AttackCastDistance => _attackCastDistance;
}