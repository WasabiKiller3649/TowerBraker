using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "AnimatorParams", menuName = "Game/AnimatorParams")]
public class AnimatorParams : ScriptableObject {
    [SerializeField] private string _horizontalSpeedName = default;
    [SerializeField] private string _horizontalSpeedZName = default;
    [SerializeField, Range(0.0f, 1.0f)] private float _damping = 0.0f;

    [Header("Attack")]
    [SerializeField] private string _attackTriggerName = default;
    [SerializeField] private string _aniamtorAttackTypeName = default;
    [SerializeField] private AttackTypePare[] _attackTypeParams = default;

    [System.Serializable]
    public struct AttackTypePare {
        public PlayerAttack AttackType;
        public int ParameterNum;
    }

    public string HorizontalXName => _horizontalSpeedName;
    public string HorizontalZName => _horizontalSpeedZName;
    public float Damping => _damping;
    public string AttackTriggerName => _attackTriggerName;
    public string AnimatorAttackTypeName => _aniamtorAttackTypeName;

    public int AnimatorAttackType(PlayerAttack attackType) {
        foreach(AttackTypePare typePare in _attackTypeParams) {
            if(typePare.AttackType == attackType) {
                return typePare.ParameterNum;
            }
        }

        throw new System.ArgumentException("Invalid attack type");
    }
}