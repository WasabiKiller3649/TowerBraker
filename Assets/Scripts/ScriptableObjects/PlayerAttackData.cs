using UnityEngine;

[CreateAssetMenu(fileName = "PlayerAttackData", menuName = "ScriptableObjects/PlayerAttackData", order = 1)]
public class PlayerAttackData : ScriptableObject {
    [SerializeField] private PlayerAttack _attackType = PlayerAttack.Attack1;

    [Header("Shape")]
    [SerializeField] private float _attackCastRadius = 0.0f;
    [SerializeField] private float _attackCastDistance = 0.0f;
    [SerializeField] private float _attackCoolTime = 0.0f;
    [Header("Damage")]
    [SerializeField] private float _attackDamage = 0.0f;

    [Header("Times")]
    [SerializeField, Tooltip("攻撃後の硬直時間の最低限の値。")] private float _stiffeningTime = 0.0f;
    [SerializeField, Tooltip("硬直後、再び攻撃が可能になる時間")] private float _attackInputReceptionTime = 0.0f;
    [SerializeField, Tooltip("硬直後、移動が可能になる時間")] private float _moveInputReceptionTime = 0.0f;
    [SerializeField, Tooltip("AttackStateが終わる時間")] private float _stateEndTime = 0.0f;

    public PlayerAttack AttackType => _attackType;
    public float AttackDamage => _attackDamage;
    public float AttackCastRadius => _attackCastRadius;
    public float AttackCastDistance => _attackCastDistance;
    public float AttackCoolTime => _attackCoolTime;
    public float StiffeningTime => _stiffeningTime;
    public float AttackInputReceptionTime => _attackInputReceptionTime + StiffeningTime;
    public float MoveInputReceptionTime => _moveInputReceptionTime + StiffeningTime;
    public float StateEndTime => _stateEndTime;
}