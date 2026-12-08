using UnityEngine;

public class PlayerController : MonoBehaviour {
    [SerializeField] private PlayerParams _params = default;
    [SerializeField] private PlayerInputReader _inputReader = default;
    
    private MoveValueAccumulator _moveValueAccumulator = default;

    public PlayerController Initialize() {
        return this;
    }
}