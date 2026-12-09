using UnityEngine;

[CreateAssetMenu(fileName = "AnimatorParams", menuName = "Game/AnimatorParams")]
public class AnimatorParams : ScriptableObject {
    [SerializeField] private string _horizontalSpeedName = default;
    [SerializeField] private string _horizontalSpeedZName = default;
    [SerializeField, Range(0.0f, 1.0f)] private float _damping = 0.0f;

    public string HorizontalXName => _horizontalSpeedName;
    public string HorizontalZName => _horizontalSpeedZName;
    public float Damping => _damping;
}