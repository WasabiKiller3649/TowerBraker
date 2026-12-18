using UnityEngine;

[CreateAssetMenu(fileName = "AnimatorParams", menuName = "Game/AnimatorParams")]
public class PlayerAnimatorParams : ScriptableObject {
    [SerializeField] private string _forwardSpeedName = default;
    [SerializeField] private string _horizontalSpeedZName = default;
    [SerializeField, Range(0.0f, 1.0f)] private float _damping = 0.0f;

    [Header("Attack")]
    [SerializeField] private string _attackTriggerName = default;
    [SerializeField] private string _aniamtorAttackTypeName = default;
    [SerializeField] private AttackTypePare[] _attackTypeParams = default;

    [System.Serializable]
    private struct AttackTypePare {
        public PlayerAttack AttackType;
        public int ParameterNum;
    }

    public string HorizontalXName => _forwardSpeedName;
    public string HorizontalZName => _horizontalSpeedZName;
    public float Damping => _damping;
    public string AttackTriggerName => _attackTriggerName;
    public string AnimatorAttackTypeName => _aniamtorAttackTypeName;

    /// <summary>
    /// <para>コンボ段階に対応するAnimatorの攻撃種別パラメーター値を探します。</para>
    /// </summary>
    /// <param name="attackType">コンボ段階。</param>
    /// <param name="parameterNum">対応するパラメーター値。見つからない場合は0。</param>
    /// <returns>見つかった場合は true。</returns>
    public bool TryGetAnimatorAttackType(PlayerAttack attackType, out int parameterNum) {
        if (_attackTypeParams != null) {
            foreach (AttackTypePare attackTypePair in _attackTypeParams) {
                if (attackTypePair.AttackType == attackType) {
                    parameterNum = attackTypePair.ParameterNum;
                    return true;
                }
            }
        }

        parameterNum = 0;
        return false;
    }
}