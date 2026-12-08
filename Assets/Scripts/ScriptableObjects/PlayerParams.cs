using UnityEngine;

[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public class PlayerParams : ScriptableObject {
    [SerializeField] private float _moveSpeed = 0.0f;

    public float MoveSpeed => _moveSpeed;
}