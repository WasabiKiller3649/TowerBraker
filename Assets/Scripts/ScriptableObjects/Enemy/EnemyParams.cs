using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/EnemyParams")]
public class EnemyParams : ScriptableObject {
    [Header("Move")]
    [SerializeField] private float _moveSpeed = 0.0f;

    [Header("Nockback")]
    [SerializeField] private float _nockBackDistance = 0.0f;

    public float MoveSpeed => _moveSpeed;
    public float NockBackDistance => _nockBackDistance;
}