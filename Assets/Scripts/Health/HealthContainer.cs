using R3;
using System;

public class HealthContainer : IDisposable
{
    public ReadOnlyReactiveProperty<float> Health => _health;
    public Observable<Unit> OnDead => _onDead;

    private ReactiveProperty<float> _health = default;
    private Subject<Unit> _onDead = default;
    private CompositeDisposable _disposables = default;
    private bool _isDead = false;
    public bool IsDead
    {
        get { return _isDead; }
    }

    private readonly float _maxHealth = 0.0f;

    public HealthContainer(float maxHealth)
    {
        _maxHealth = maxHealth;

        _disposables = new CompositeDisposable();
        _health = new ReactiveProperty<float>(maxHealth).AddTo(_disposables);
        _onDead = new Subject<Unit>().AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    public bool TryTakeDamage(float damage)
    {
        if (_isDead)
        {
            return false;
        }

        float possibleHealth = _health.CurrentValue;
        possibleHealth -= damage;

        if(possibleHealth <= 0)
        {
            _health.Value = 0.0f;
            _onDead.OnNext(Unit.Default);
            _isDead = true;
            return false;
        }

        _health.Value = possibleHealth;
        return true;
    }

    public bool TakeHeal(float value)
    {
        if (_isDead)
        {
            return false;
        }

        float possibleHealth = _health.CurrentValue + value;

        if (possibleHealth >= _maxHealth)
        {
            _health.Value = _maxHealth;
            return true;
        }
        else if(possibleHealth <= 0)
        {
            _health.Value = 0.0f;
            return false;
        }
        else
        {
            _health.Value = possibleHealth;
            return true;
        }
    }
}