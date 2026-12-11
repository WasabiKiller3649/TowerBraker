using UnityEngine;

[CreateAssetMenu(fileName = "LayerMasksSettings", menuName = "ScriptableObjects/LayerMasksSettings", order = 1)]
public class LayerMasksSettings : ScriptableObject {
    [SerializeField] private LayerMask _playerAttackTargetLayer = default;

    public LayerMask PlayerAttackTargetLayer => _playerAttackTargetLayer;
}