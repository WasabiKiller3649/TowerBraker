using UnityEngine;

[CreateAssetMenu(fileName = "EnemyAnimatorParams", menuName = "ScriptableObjects/EnemyAnimatorParams", order = 1)]
public class EnemyAnimatorParams : ScriptableObject {
    [Header("Damping")]
    [Range(0.0f, 1.0f)]
    [SerializeField] private float _damping = 0.0f;

    [Header("ParameterName")]
    [SerializeField] private string _speed = default;
    [SerializeField] private string _attackTriggerName = default;
    [SerializeField] private string _attackTypeName = default;

    private void OnValidate() {
        ConverParams();
    }

    private void Awake() {
        ConverParams();
    }

    /// <summary>
    /// パラメーターを文字からハッシュに変換
    /// </summary>
    private void ConverParams() {
        SpeedHash = Animator.StringToHash(_speed);
        AttackTriggerHash = Animator.StringToHash(_attackTriggerName);
        AttackTypeHash = Animator.StringToHash(_attackTriggerName);
    }

    public int SpeedHash { get; private set; }
    public int AttackTriggerHash { get; private set; }
    public int AttackTypeHash { get; private set; }
    public float Damping => _damping;
}