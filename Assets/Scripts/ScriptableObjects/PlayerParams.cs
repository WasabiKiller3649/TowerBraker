using LitMotion;
using UnityEngine;

[CreateAssetMenu(fileName = "PlayerParams", menuName = "Game/PlayerParams")]
public class PlayerParams : ScriptableObject, IMoveApplySetting {
    [Header("Movement")]
    [SerializeField] private float _moveSpeed = 0.0f;
    [SerializeField, Range(0.0f, 1.0f)] private float _rotateDamp = 0.0f;
    [Range(0.0f, 1.0f)]
    [SerializeField] private float _movePolate = 0.0f;

    [Header("Dodge")]
    [SerializeField] private float _dodgeTime = 0.0f;
    [SerializeField] private Ease _dodgeEase = default;
    [SerializeField] private float _dodgeMoveDistance = 0.0f;

    [Header("Health")]
    [SerializeField] private float _initialHealth = 0.0f;


    public float MoveSpeed => _moveSpeed;
    public float RotateDamp => _rotateDamp;
    public float DodgeTime => _dodgeTime;
    public float DodgeMoveDistance => _dodgeMoveDistance;
    public float InitialHealth => _initialHealth;
    public Ease DodgeEase => _dodgeEase;

    public float MovePolate => _movePolate;
}