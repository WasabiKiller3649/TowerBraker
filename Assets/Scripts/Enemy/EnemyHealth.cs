using System;

/// <summary>
/// <para>敵の体力と死亡状態を管理します。</para>
/// </summary>
public sealed class EnemyHealth : IDamageable
{
    #region Fields

    private int _currentHealth;
    private bool _hasNotifiedDied;
    private int _deathNotificationGeneration;

    #endregion

    #region Events

    /// <summary>
    /// <para>体力が変化したときに通知します。引数は現在体力と最大体力です。</para>
    /// </summary>
    public event Action<int, int> HealthChanged = delegate { };

    /// <summary>
    /// <para>体力が0になったときに一度だけ通知します。</para>
    /// </summary>
    public event Action Died = delegate { };

    #endregion

    #region Properties

    /// <summary>
    /// <para>最大体力を取得します。</para>
    /// </summary>
    public int MaxHealth { get; }

    /// <summary>
    /// <para>現在体力を取得します。</para>
    /// </summary>
    public int CurrentHealth => _currentHealth;

    /// <summary>
    /// <para>生存しているかどうかを取得します。</para>
    /// </summary>
    public bool IsAlive => _currentHealth > 0;

    #endregion

    #region Constructor

    /// <summary>
    /// <para>最大体力を指定して初期化します。</para>
    /// </summary>
    /// <param name="maxHealth">最大体力。1以上である必要があります。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxHealth"/> が1未満の場合。</exception>
    public EnemyHealth(int maxHealth)
    {
        if (maxHealth < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(maxHealth), "最大体力は1以上である必要があります。");
        }

        MaxHealth = maxHealth;
        _currentHealth = maxHealth;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>ダメージを受け、体力を減らします。</para>
    /// </summary>
    /// <param name="damage">受けるダメージ量。0以上である必要があります。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が負の場合。</exception>
    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), "ダメージ量は0以上である必要があります。");
        }

        if (!IsAlive || damage == 0)
        {
            return;
        }

        _currentHealth = Math.Max(0, _currentHealth - damage);
        bool shouldNotifyDied = !IsAlive && !_hasNotifiedDied;
        int deathNotificationGeneration = _deathNotificationGeneration;

        if (shouldNotifyDied)
        {
            _hasNotifiedDied = true;
        }

        try
        {
            HealthChanged.Invoke(_currentHealth, MaxHealth);
        }
        finally
        {
            bool isSameDeath = deathNotificationGeneration == _deathNotificationGeneration;

            if (shouldNotifyDied && isSameDeath && !IsAlive)
            {
                Died.Invoke();
            }
        }
    }

    /// <summary>
    /// <para>体力を最大値へ戻し、死亡通知済み状態を解除します。</para>
    /// </summary>
    public void ResetHealth()
    {
        bool hasChanged = _currentHealth != MaxHealth || _hasNotifiedDied;
        _currentHealth = MaxHealth;
        _hasNotifiedDied = false;
        _deathNotificationGeneration++;

        if (hasChanged)
        {
            HealthChanged.Invoke(_currentHealth, MaxHealth);
        }
    }

    #endregion
}
