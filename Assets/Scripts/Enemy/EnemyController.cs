using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>敵の体力、プレイヤーの追跡、攻撃を統括します。</para>
/// <para>シーンに依存しないパラメーターは <see cref="EnemyData"/> から取得します。</para>
/// <para>発見と攻撃の判定には3D距離を使い、移動と回転は水平面上で行います。</para>
/// <para>移動は <see cref="MoveValueAccumulator"/> を通じて行います。</para>
/// <para>死亡時は行動だけを停止します。GameObjectやColliderの無効化・破棄は <see cref="Died"/> の購読側で行います。</para>
/// <para>VContainerから注入する場合は <see cref="Construct"/> が呼ばれ、注入されない場合はStartでInspectorの設定から初期化します。</para>
/// </summary>
[DisallowMultipleComponent]
public sealed class EnemyController : MonoBehaviour, IDamageable, IAttackTarget
{
    #region Constants

    private const float ATTACK_RANGE_EPSILON = 0.0001f;

    #endregion

    #region Fields

    [SerializeField]
    [Tooltip("シーンに依存しない敵のパラメーター")]
    private EnemyData _data;

    [SerializeField]
    [Tooltip("追跡対象のプレイヤー Transform")]
    private Transform _playerTransform;

    [SerializeField]
    [Tooltip("プレイヤーの IDamageable 実装。未設定の場合は Player Transform から検索します")]
    private MonoBehaviour _playerDamageable;

    private EnemyHealth _health;
    private MoveValueAccumulator _moveValueAccumulator;
    private IEnemyAttack _attack;
    private IAttackTarget _playerTarget;
    private EnemyState _currentState = EnemyState.Uninitialized;
    private bool _hasDetectedPlayer;
    private bool _hasInjectedPlayerTarget;

    #endregion

    #region Events

    /// <summary>
    /// <para>体力が変化したときに通知します。引数は現在体力と最大体力です。</para>
    /// </summary>
    public event Action<int, int> HealthChanged = delegate { };

    /// <summary>
    /// <para>死亡したときに一度だけ通知します。</para>
    /// </summary>
    public event Action Died = delegate { };

    #endregion

    #region Properties

    /// <summary>
    /// <para>初期化が完了しているかどうかを取得します。</para>
    /// </summary>
    public bool IsInitialized => _health != null;

    /// <summary>
    /// <para>現在の行動状態を取得します。</para>
    /// </summary>
    public EnemyState CurrentState => _currentState;

    /// <summary>
    /// <para>最大体力を取得します。未初期化の場合は0です。</para>
    /// </summary>
    public int MaxHealth => _health != null ? _health.MaxHealth : 0;

    /// <summary>
    /// <para>現在体力を取得します。未初期化の場合は0です。</para>
    /// </summary>
    public int CurrentHealth => _health != null ? _health.CurrentHealth : 0;

    /// <summary>
    /// <para>初期化済みで、生存しているかどうかを取得します。</para>
    /// </summary>
    public bool IsAlive => _health != null && _health.IsAlive;

    /// <summary>
    /// <para>敵のワールド座標を取得します。</para>
    /// </summary>
    public Vector3 Position => transform.position;

    #endregion

    #region Unity Events

    private void Start()
    {
        if (IsInitialized)
        {
            return;
        }

        if (!TryInitialize(_data, null, null))
        {
            _currentState = EnemyState.Uninitialized;
            enabled = false;
        }
    }

    private void Update()
    {
        if (!IsInitialized)
        {
            _currentState = EnemyState.Uninitialized;
            enabled = false;
            return;
        }

        if (!IsAlive)
        {
            _currentState = EnemyState.Dead;
            return;
        }

        bool hasAlivePlayerTarget = HasAlivePlayerTarget();

        if (!hasAlivePlayerTarget)
        {
            _hasDetectedPlayer = false;
            _currentState = EnemyState.Idle;
        }

        float deltaTime = Time.deltaTime;

        if (deltaTime <= 0f)
        {
            return;
        }

        IAttackTarget playerTarget = _playerTarget;
        _attack.UpdateCooldown(deltaTime);
        _moveValueAccumulator.ApplyMoveValue();

        if (this == null || !IsAlive)
        {
            return;
        }

        if (!hasAlivePlayerTarget || _playerTarget != playerTarget || !HasAlivePlayerTarget())
        {
            _hasDetectedPlayer = false;
            _currentState = EnemyState.Idle;
            return;
        }

        Vector3 toPlayer = playerTarget.Position - transform.position;
        float distanceToPlayer = toPlayer.magnitude;
        Vector3 horizontalToPlayer = toPlayer;
        horizontalToPlayer.y = 0f;
        float horizontalDistanceToPlayer = horizontalToPlayer.magnitude;

        UpdateDetection(distanceToPlayer);

        if (!_hasDetectedPlayer)
        {
            _currentState = EnemyState.Idle;
            return;
        }

        RotateTowards(horizontalToPlayer, deltaTime);

        if (distanceToPlayer <= _data.AttackRange + ATTACK_RANGE_EPSILON)
        {
            _currentState = EnemyState.Attack;

            if (IsPlayerWithinAttackAngle(horizontalToPlayer))
            {
                _attack.TryAttack(playerTarget);
            }

            return;
        }

        _currentState = EnemyState.Chase;
        ChasePlayer(horizontalToPlayer, horizontalDistanceToPlayer, toPlayer.y, deltaTime);
    }

    private void OnDestroy()
    {
        if (_health == null)
        {
            return;
        }

        _health.HealthChanged -= HandleHealthChanged;
        _health.Died -= HandleDied;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>敵を明示的に初期化します。Startより前に呼ぶ場合や、初期化失敗後に再試行する場合に使用します。</para>
    /// <para>攻撃方法と移動先を省略した場合は、近接攻撃とTransform移動を使用します。</para>
    /// </summary>
    /// <param name="data">シーンに依存しない敵のパラメーター。</param>
    /// <param name="playerTarget">追跡・攻撃対象。省略した場合はInspectorの設定から解決します。</param>
    /// <param name="attack">攻撃方法。省略した場合は近接攻撃を使用します。</param>
    /// <param name="moveTarget">移動量の適用先。省略した場合は自身のTransformへ適用します。</param>
    /// <exception cref="ArgumentNullException"><paramref name="data"/> が null の場合、または <paramref name="attack"/> / <paramref name="moveTarget"/> が破棄済みオブジェクトの場合。</exception>
    /// <exception cref="InvalidOperationException">既に初期化が完了している場合。</exception>
    public void Initialize(
        EnemyData data,
        IAttackTarget playerTarget = null,
        IEnemyAttack attack = null,
        IMoveTarget moveTarget = null)
    {
        if (data == null)
        {
            throw new ArgumentNullException(nameof(data));
        }

        if (IsInitialized)
        {
            throw new InvalidOperationException("EnemyController は既に初期化されています。");
        }

        if (attack is UnityEngine.Object attackObject && attackObject == null)
        {
            throw new ArgumentNullException(nameof(attack));
        }

        if (moveTarget is UnityEngine.Object moveTargetObject && moveTargetObject == null)
        {
            throw new ArgumentNullException(nameof(moveTarget));
        }

        if (playerTarget != null)
        {
            SetPlayerTarget(playerTarget);
        }

        if (!TryInitialize(data, attack, moveTarget))
        {
            _currentState = EnemyState.Uninitialized;
            enabled = false;
            throw new InvalidOperationException("EnemyController の初期化に失敗しました。");
        }

        enabled = IsAlive;
    }

    /// <summary>
    /// <para>VContainerから依存関係を受け取って初期化します。</para>
    /// <para>LifetimeScopeへ <see cref="EnemyData"/> と <see cref="IAttackTarget"/> の登録が必要です。</para>
    /// <para>攻撃方法と移動先は敵ごとに状態を持つため、既定の近接攻撃と自身のTransformへの移動を使用します。差し替える場合は <see cref="Initialize"/> を使用してください。</para>
    /// </summary>
    /// <param name="data">シーンに依存しない敵のパラメーター。</param>
    /// <param name="playerTarget">追跡・攻撃対象。</param>
    [Inject]
    public void Construct(EnemyData data, IAttackTarget playerTarget)
    {
        Initialize(data, playerTarget);
    }

    /// <summary>
    /// <para>追跡・攻撃対象を設定します。nullを指定すると対象を解除します。</para>
    /// <para>プレイヤーが敵より後に生成される場合など、実行時の差し替えに使用します。</para>
    /// </summary>
    /// <param name="playerTarget">新しい対象、または解除する場合は null。</param>
    /// <exception cref="ArgumentException">対象がこの敵自身の場合。</exception>
    public void SetPlayerTarget(IAttackTarget playerTarget)
    {
        if (playerTarget is EnemyController enemyController && enemyController == this)
        {
            throw new ArgumentException("敵自身を追跡・攻撃対象にはできません。", nameof(playerTarget));
        }

        if (playerTarget is TransformAttackTarget transformAttackTarget
            && (transformAttackTarget.TargetTransform == transform
                || transformAttackTarget.Damageable == (IDamageable)this))
        {
            throw new ArgumentException("敵自身を追跡・攻撃対象にはできません。", nameof(playerTarget));
        }

        _playerTarget = playerTarget;
        _hasInjectedPlayerTarget = true;
        _hasDetectedPlayer = false;

        if (!IsInitialized)
        {
            _currentState = EnemyState.Uninitialized;
            return;
        }

        _currentState = IsAlive ? EnemyState.Idle : EnemyState.Dead;
    }

    /// <summary>
    /// <para>外部処理からの移動量を累積します。ノックバックなどに使用できます。</para>
    /// </summary>
    /// <param name="moveValue">累積する移動量。有限値である必要があります。</param>
    /// <exception cref="ArgumentException"><paramref name="moveValue"/> に NaN または無限大が含まれる場合。</exception>
    /// <exception cref="InvalidOperationException">初期化が完了していない場合。</exception>
    public void AddMoveValue(Vector3 moveValue)
    {
        EnsureInitialized();
        _moveValueAccumulator.AddMoveValue(moveValue);
    }

    /// <summary>
    /// <para>累積された移動量を適用します。</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">初期化が完了していない場合。</exception>
    public void ApplyMoveValue()
    {
        EnsureInitialized();
        _moveValueAccumulator.ApplyMoveValue();
    }

    /// <summary>
    /// <para>敵へダメージを与えます。</para>
    /// </summary>
    /// <param name="damage">与えるダメージ量。0以上である必要があります。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が負の場合。</exception>
    /// <exception cref="InvalidOperationException">初期化が完了していない場合。</exception>
    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), "ダメージ量は0以上である必要があります。");
        }

        EnsureInitialized();
        _health.TakeDamage(damage);
    }

    /// <summary>
    /// <para>体力を最大値へ戻し、行動を再開します。オブジェクトプールでの再利用などに使用します。</para>
    /// </summary>
    /// <exception cref="InvalidOperationException">初期化が完了していない場合。</exception>
    public void ResetHealth()
    {
        EnsureInitialized();
        bool wasAlive = IsAlive;
        _hasDetectedPlayer = false;
        _currentState = EnemyState.Idle;
        _attack.ResetCooldown();
        _moveValueAccumulator.ClearMoveValue();

        try
        {
            _health.ResetHealth();
        }
        finally
        {
            if (!wasAlive && IsAlive)
            {
                enabled = true;
            }
        }
    }

    #endregion

    #region Private Methods

    private bool TryInitialize(
        EnemyData data,
        IEnemyAttack attack,
        IMoveTarget moveTarget)
    {
        if (data == null)
        {
            Debug.LogError("EnemyData が設定されていません。", this);
            return false;
        }

        // 依存関係の生成がすべて終わってからフィールドへ反映し、失敗時に中途半端な初期化状態を残さない
        EnemyHealth health = new EnemyHealth(data.MaxHealth);
        MoveValueAccumulator moveValueAccumulator = new MoveValueAccumulator(
            moveTarget ?? new TransformMoveTarget(transform));
        IEnemyAttack resolvedAttack = attack ?? new EnemyMeleeAttack(data);
        IAttackTarget playerTarget = _hasInjectedPlayerTarget
            ? _playerTarget
            : ResolvePlayerTarget();

        _data = data;
        _health = health;
        _health.HealthChanged += HandleHealthChanged;
        _health.Died += HandleDied;
        _moveValueAccumulator = moveValueAccumulator;
        _attack = resolvedAttack;
        _playerTarget = playerTarget;
        _currentState = IsAlive ? EnemyState.Idle : EnemyState.Dead;
        return true;
    }

    private bool HasAlivePlayerTarget()
    {
        if (_playerTarget == null)
        {
            return false;
        }

        if (_playerTarget is UnityEngine.Object playerTargetObject && playerTargetObject == null)
        {
            return false;
        }

        return _playerTarget.IsAlive;
    }

    private IAttackTarget ResolvePlayerTarget()
    {
        if (_playerDamageable != null)
        {
            IDamageable playerDamageable = _playerDamageable as IDamageable;

            if (playerDamageable == null)
            {
                Debug.LogError("Player Damageable には IDamageable を実装したコンポーネントを設定してください。", this);
                return null;
            }

            Transform playerTransform = _playerTransform != null
                ? _playerTransform
                : _playerDamageable.transform;

            if (playerTransform == transform || playerDamageable is EnemyController)
            {
                Debug.LogError("敵自身を追跡・攻撃対象にはできません。", this);
                return null;
            }

            if (!_playerDamageable.transform.IsChildOf(playerTransform))
            {
                Debug.LogError("Player Damageable は Player Transform 自身またはその子オブジェクトに設定してください。", this);
                return null;
            }

            return new TransformAttackTarget(playerTransform, playerDamageable);
        }

        if (_playerTransform == null)
        {
            return null;
        }

        IDamageable damageable = _playerTransform.GetComponent<IDamageable>();

        if (damageable == null)
        {
            Debug.LogError("プレイヤーに IDamageable を実装したコンポーネントがありません。", this);
            return null;
        }

        if (_playerTransform == transform || damageable is EnemyController)
        {
            Debug.LogError("敵自身を追跡・攻撃対象にはできません。", this);
            return null;
        }

        return new TransformAttackTarget(_playerTransform, damageable);
    }

    private void EnsureInitialized()
    {
        if (!IsInitialized)
        {
            throw new InvalidOperationException("EnemyController が初期化されていません。EnemyData の設定を確認してください。");
        }
    }

    private void UpdateDetection(float distanceToPlayer)
    {
        if (_hasDetectedPlayer)
        {
            _hasDetectedPlayer = distanceToPlayer <= _data.LoseTargetRange;
            return;
        }

        _hasDetectedPlayer = distanceToPlayer <= _data.DetectionRange;
    }

    private void ChasePlayer(
        Vector3 horizontalToPlayer,
        float horizontalDistanceToPlayer,
        float heightDifference,
        float deltaTime)
    {
        float attackRangeSquared = _data.AttackRange * _data.AttackRange;
        float heightDifferenceSquared = heightDifference * heightDifference;
        float targetHorizontalDistance = Mathf.Sqrt(
            Mathf.Max(0f, attackRangeSquared - heightDifferenceSquared));
        float remainingDistance = horizontalDistanceToPlayer - targetHorizontalDistance;
        float moveDistance = Mathf.Min(_data.MoveSpeed * deltaTime, remainingDistance);

        if (moveDistance <= 0f || horizontalDistanceToPlayer <= 0f)
        {
            return;
        }

        Vector3 moveValue = horizontalToPlayer / horizontalDistanceToPlayer * moveDistance;
        _moveValueAccumulator.AddMoveValue(moveValue);
        _moveValueAccumulator.ApplyMoveValue();
    }

    private void RotateTowards(Vector3 horizontalDirection, float deltaTime)
    {
        if (horizontalDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(horizontalDirection);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            _data.RotationSpeed * deltaTime);
    }

    private bool IsPlayerWithinAttackAngle(Vector3 horizontalToPlayer)
    {
        if (horizontalToPlayer.sqrMagnitude <= Mathf.Epsilon)
        {
            return true;
        }

        Vector3 forward = transform.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude <= Mathf.Epsilon)
        {
            return true;
        }

        float angleToPlayer = Vector3.Angle(forward, horizontalToPlayer);
        return angleToPlayer <= _data.AttackAngle * 0.5f;
    }

    private void HandleHealthChanged(int currentHealth, int maxHealth)
    {
        HealthChanged.Invoke(currentHealth, maxHealth);
    }

    private void HandleDied()
    {
        _currentState = EnemyState.Dead;
        enabled = false;
        Died.Invoke();
    }

    #endregion
}
