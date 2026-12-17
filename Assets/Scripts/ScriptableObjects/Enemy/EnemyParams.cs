using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/EnemyParams")]
public class EnemyParams : ScriptableObject, IMoveApplySetting {
    [Header("FindTarget")]
    [SerializeField] private float _targetFindRange = 0.0f;
    [Header("Move")]
    [SerializeField] private float _moveSpeed = 0.0f;
    [SerializeField] private float _moveApplyPolate = 0.0f;

    [Header("Nockback")]
    [SerializeField] private float _nockBackDistance = 0.0f;

    public float MoveSpeed => _moveSpeed;
    public float NockBackDistance => _nockBackDistance;

    public float MovePolate => _moveApplyPolate;
    public float TargetFindRange => _targetFindRange;
}