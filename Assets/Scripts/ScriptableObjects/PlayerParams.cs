using UnityEngine;

[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public class PlayerParams : ScriptableObject {
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float _rotateDamp = 0.0f;


    public float MoveSpeed => _moveSpeed;
    public float RotateDamp => _rotateDamp;
}