using UnityEngine;

[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public class PlayerParams : ScriptableObject, IAttackDamageProvider {
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float _rotateDamp = 0.0f;

    [Header("Combat")]
    [SerializeField] private float _attackDamage = 0.0f;
    [SerializeField] private float _attackRange = 0.0f;
    [SerializeField] private float _attackCastRadius = 0.0f;


    public float MoveSpeed => _moveSpeed;
    public float RotateDamp => _rotateDamp;
    public float AttackDamage => _attackDamage;
    public float AttackRange => _attackRange;
    public float AttackCastRadius => _attackCastRadius;
}