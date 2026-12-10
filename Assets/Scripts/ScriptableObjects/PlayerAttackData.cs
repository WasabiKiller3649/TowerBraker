using UnityEngine;

[CreateAssetMenu(fileName = "PlayerAttackData", menuName = "ScriptableObjects/PlayerAttackData", order = 1)]
public class PlayerAttackData : ScriptableObject {
    [SerializeField] private PlayerAttack _attackType = PlayerAttack.Attack1;

    [SerializeField] private float _attackDamage = 0.0f;
    [SerializeField] private float _attackCastRadius = 0.0f;
    [SerializeField] private float _attackCastDistance = 0.0f;
    [SerializeField] private float _attackCoolTime = 0.0f;

    public PlayerAttack AttackType => _attackType;
    public float AttackDamage => _attackDamage;
    public float AttackCastRadius => _attackCastRadius;
    public float AttackCastDistance => _attackCastDistance;
    public float AttackCoolTime => _attackCoolTime;
}