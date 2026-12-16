using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/AttackStepData")]
public class AttackStepData : ScriptableObject {
    [Header("Animation")]
    [SerializeField, Tooltip("Animator上のステート名")] private string _stateName;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("判定発生")] 
    private float _activeStart = 0.25f;   
    [SerializeField, Range(0.0f, 1.0f), Tooltip("判定終了")] 
    private float _activeEnd = 0.45f;   
    [SerializeField, Range(0.0f, 1.0f), Tooltip("次の攻撃の入力受付開始")] 
    private float _comboStart = 0.50f;   
    [SerializeField, Range(0.0f, 1.0f), Tooltip("入力受付終了")] 
    private float _comboEnd = 0.85f;   
    [SerializeField, Range(0.0f, 1.0f), Tooltip("回避などでキャンセル可能")]
    private float _cancelStart = 0.70f;
    [SerializeField, Range(0.0f, 1.0f), Tooltip("次のコンボに遷移する時間")]
    private float _comboTransitionTime = 0.0f;

    /// <summary>
    /// この値をAnimation終了時間と見なすため、入力受付判定などの時間を
    /// 外部公開する際に、この値を掛けて渡す
    /// </summary>
    [SerializeField, Range(0.0f, 1.0f), Tooltip("AttackState終了の時間")] 
    private float _stateEndTime = 0.0f;

    [Header("AttackData")]
    [SerializeField] private PlayerAttack _attackType = PlayerAttack.Attack1;

    [Header("Shape")]
    [SerializeField] private float _attackCastRadius = 0.0f;
    [SerializeField] private float _attackCastDistance = 0.0f;
    [Header("Damage")]
    [SerializeField] private float _attackDamage = 0.0f;


    [SerializeField, Tooltip("コンボの次段(なければnull)")] private AttackStepData _next;        

    private int _stateHash;
    private void OnValidate() => _stateHash = Animator.StringToHash(_stateName);

    public bool ShouldNext(out AttackStepData nextAttack) {
        if(_next != null) {
            nextAttack = _next;
            return true;
        }

        nextAttack = null;
        return false;
    }

    public string StateName => _stateName;
    public float ActiveStart => _activeStart * StateEndTime;
    public float ActiveEnd => _activeEnd * StateEndTime;
    public float CombStart => _comboStart * StateEndTime;
    public float CombEnd => _comboEnd * StateEndTime;
    public float CancelStart => _cancelStart * StateEndTime;
    public int StateHash => _stateHash;
    public PlayerAttack AttackType => _attackType;
    public float AttackDamage => _attackDamage;
    public float AttackCastRadius => _attackCastRadius;
    public float AttackCastDistance => _attackCastDistance;
    public float StateEndTime => _stateEndTime;
    public float ComboTransitionTime => _comboTransitionTime * StateEndTime;
}