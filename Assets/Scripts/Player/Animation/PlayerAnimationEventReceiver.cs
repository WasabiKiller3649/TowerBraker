using R3;
using UnityEngine;
using VContainer;

public class PlayerAnimationEventReceiver : MonoBehaviour {
    public Observable<PlayerAttack> OnAttackCast => _onAttackCast;

    private Subject<PlayerAttack> _onAttackCast = default;

    [Inject]
    public void Construct() {
        _onAttackCast = new Subject<PlayerAttack>().AddTo(this);
    }

    public void PublishAttackCastEvent(PlayerAttack attackType) => _onAttackCast.OnNext(attackType);
}