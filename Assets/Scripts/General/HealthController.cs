using UnityEngine;
using R3;

public class HealthController : MonoBehaviour
{
    public Observable<Unit> OnDead => _healtContainer.OnDead;
    public ReadOnlyReactiveProperty<float> Health => _healtContainer.Health;

    [SerializeField] private float _maxHealth = 0.0f;

    private HealthContainer _healtContainer = default;

    public HealthController Initialize()
    {
        _healtContainer = new HealthContainer(_maxHealth);

        return this;
    }

    public void TakeDamage(float damage)
    {
        if (!_healtContainer.TryTakeDamage(damage))
        {
            return;
        }
    }
}