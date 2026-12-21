using System;
using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>ベータ版敵の共通動作を管理する基底クラスです。</para>
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public abstract class BetaBaseEnemyController : MonoBehaviour, IDamageable
    {
        private const float HIT_STUN_DURATION = 0.2f;
        private const float KNOCKBACK_INITIAL_SPEED = 5.0f;
        private const float KNOCKBACK_DECAY = 12.0f;
        private const float GRAVITY = -20.0f;
        private const float GROUND_VELOCITY = -2.0f;
        private const float BLINK_INTERVAL = 0.05f;
        private const float DEATH_DESTROY_DELAY = 3.0f;
        private const float TARGET_SEARCH_INTERVAL = 0.5f;
        private const float LOST_DISTANCE_MULTIPLIER = 1.5f;
        private const string PLAYER_TAG = "Player";

        private enum EnemyState
        {
            Idle,
            Chase,
            Attack,
            Hit,
            Dead,
        }

        /// <summary>
        /// <para>敵の死亡情報を表します。</para>
        /// </summary>
        public struct BetaEnemyDeathInfo
        {
            /// <summary>
            /// <para>獲得経験値。</para>
            /// </summary>
            public int Experience { get; }

            /// <summary>
            /// <para>装備ドロップ率。</para>
            /// </summary>
            public float EquipmentDropRate { get; }

            /// <summary>
            /// <para>ポーションドロップ率。</para>
            /// </summary>
            public float PotionDropRate { get; }

            /// <summary>
            /// <para>死亡位置。</para>
            /// </summary>
            public Vector3 Position { get; }

            /// <summary>
            /// <para>死亡情報を初期化します。</para>
            /// </summary>
            /// <param name="experience">獲得経験値。</param>
            /// <param name="equipmentDropRate">装備ドロップ率。</param>
            /// <param name="potionDropRate">ポーションドロップ率。</param>
            /// <param name="position">死亡位置。</param>
            public BetaEnemyDeathInfo(int experience, float equipmentDropRate, float potionDropRate, Vector3 position)
            {
                Experience = experience;
                EquipmentDropRate = equipmentDropRate;
                PotionDropRate = potionDropRate;
                Position = position;
            }
        }

        [Header("References")]
        [SerializeField] private BetaEnemyParams _parameters;
        [SerializeField] private Transform _target;
        [SerializeField] private BetaEnemyHealthBar _healthBar;

        [Header("HP Bar")]
        [SerializeField] private Vector3 _healthBarOffset = new Vector3(0.0f, 2.3f, 0.0f);

        private CharacterController _characterController;
        private Renderer[] _renderers;
        private Color[] _originalColors;
        private EnemyState _currentState;
        private float _currentHp;
        private float _hitTimer;
        private float _blinkTimer;
        private float _targetSearchTimer;
        private float _destroyTimer;
        private float _knockbackSpeed;
        private Vector3 _knockbackDirection;
        private Vector3 _verticalVelocity;
        private bool _isBlinking;
        private bool _isInitialized;
        private bool _hasDeathEventInvoked;

        /// <summary>
        /// <para>死亡時に死亡情報を通知します。</para>
        /// </summary>
        public event Action<BetaEnemyDeathInfo> Died;

        /// <summary>
        /// <para>現在HPを取得します。</para>
        /// </summary>
        public float CurrentHp => _currentHp;

        /// <summary>
        /// <para>最大HPを取得します。</para>
        /// </summary>
        public float MaxHp => _parameters != null ? _parameters.MaxHp : 0.0f;

        /// <summary>
        /// <para>生存しているか取得します。</para>
        /// </summary>
        public bool IsAlive => _currentState != EnemyState.Dead;

        /// <summary>
        /// <para>現在のターゲットを取得します。</para>
        /// </summary>
        public Transform Target => _target;

        /// <summary>
        /// <para>敵のパラメーターを取得します。</para>
        /// </summary>
        public BetaEnemyParams Parameters => _parameters;

        /// <summary>
        /// <para>敵の初期化を行います。</para>
        /// </summary>
        /// <param name="parameters">敵のパラメーター。</param>
        /// <param name="wave">現在のウェーブ。</param>
        /// <param name="target">攻撃対象。null の場合は Player タグを検索します。</param>
        /// <exception cref="ArgumentNullException"><paramref name="parameters"/> が null の場合。</exception>
        public void Initialize(BetaEnemyParams parameters, int wave, Transform target)
        {
            if (parameters == null)
            {
                throw new ArgumentNullException(nameof(parameters));
            }

            _parameters = parameters;
            _target = target;
            _parameters.Initialize(wave);

            _characterController = GetComponent<CharacterController>();
            _renderers = GetComponentsInChildren<Renderer>();
            _originalColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                _originalColors[i] = GetRendererColor(_renderers[i]);
            }

            _currentHp = _parameters.MaxHp;
            _currentState = EnemyState.Idle;
            _verticalVelocity = Vector3.zero;

            if (_healthBar == null)
            {
                GameObject healthBarObject = new GameObject("HealthBar");
                healthBarObject.transform.SetParent(transform, false);
                healthBarObject.transform.localPosition = _healthBarOffset;
                _healthBar = healthBarObject.AddComponent<BetaEnemyHealthBar>();
            }

            _healthBar.Initialize(Camera.main);
            _healthBar.SetHealth(_currentHp, _parameters.MaxHp);
            _isInitialized = true;
            OnInitialized();
        }

        /// <summary>
        /// <para>ダメージを受けます。</para>
        /// </summary>
        /// <param name="damage">受けるダメージ。</param>
        /// <param name="hitOrigin">攻撃元の位置。</param>
        /// <returns>ダメージ適用結果。</returns>
        public AttackHitResult TakeDamage(float damage, Vector3 hitOrigin)
        {
            if (!_isInitialized || float.IsNaN(damage) || float.IsInfinity(damage) || damage <= 0.0f)
            {
                return AttackHitResult.None;
            }

            if (_currentState == EnemyState.Dead)
            {
                return AttackHitResult.Dead;
            }

            _currentHp = Mathf.Max(0.0f, _currentHp - damage);
            _healthBar.SetHealth(_currentHp, _parameters.MaxHp);

            if (_currentHp <= 0.0f)
            {
                Die();
                return AttackHitResult.Killed;
            }

            Vector3 direction = transform.position - hitOrigin;
            direction.y = 0.0f;
            if (direction.sqrMagnitude > Mathf.Epsilon)
            {
                _knockbackDirection = direction.normalized;
                _knockbackSpeed = KNOCKBACK_INITIAL_SPEED;
            }

            _hitTimer = HIT_STUN_DURATION;
            _currentState = EnemyState.Hit;
            _isBlinking = true;
            _blinkTimer = 0.0f;
            OnHit();
            return AttackHitResult.Hit;
        }

        /// <summary>
        /// <para>敵を死亡させます。</para>
        /// </summary>
        public void Die()
        {
            if (_currentState == EnemyState.Dead)
            {
                return;
            }

            _currentState = EnemyState.Dead;
            _currentHp = 0.0f;

            if (_healthBar != null)
            {
                _healthBar.SetHealth(0.0f, _parameters.MaxHp);
                _healthBar.gameObject.SetActive(false);
            }

            if (_characterController != null)
            {
                _characterController.enabled = false;
            }

            Collider[] colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }

            StopBlink();

            if (!_hasDeathEventInvoked)
            {
                _hasDeathEventInvoked = true;
                Died?.Invoke(new BetaEnemyDeathInfo(_parameters.Experience,
                    _parameters.EquipmentDropRate, _parameters.PotionDropRate, transform.position));
            }

            OnDeath();
            _destroyTimer = DEATH_DESTROY_DELAY;
        }

        /// <summary>
        /// <para>初期化完了時に派生クラスから呼び出されます。</para>
        /// </summary>
        protected virtual void OnInitialized()
        {
        }

        /// <summary>
        /// <para>被弾時に派生クラスから呼び出されます。</para>
        /// </summary>
        protected virtual void OnHit()
        {
        }

        /// <summary>
        /// <para>死亡時に派生クラスから呼び出されます。</para>
        /// </summary>
        protected virtual void OnDeath()
        {
        }

        /// <summary>
        /// <para>Chase状態の行動を実行します。</para>
        /// </summary>
        protected abstract void OnChase();

        /// <summary>
        /// <para>Attack状態の行動を実行します。</para>
        /// </summary>
        protected abstract void OnAttack();

        /// <summary>
        /// <para>現在の状態をChaseへ変更します。</para>
        /// </summary>
        protected void SetChaseState()
        {
            if (_currentState != EnemyState.Dead)
            {
                _currentState = EnemyState.Chase;
            }
        }

        /// <summary>
        /// <para>現在の状態をAttackへ変更します。</para>
        /// </summary>
        protected void SetAttackState()
        {
            if (_currentState != EnemyState.Dead)
            {
                _currentState = EnemyState.Attack;
            }
        }

        /// <summary>
        /// <para>現在の状態をIdleへ変更します。</para>
        /// </summary>
        protected void SetIdleState()
        {
            if (_currentState != EnemyState.Dead)
            {
                _currentState = EnemyState.Idle;
            }
        }

        /// <summary>
        /// <para>対象との水平距離を取得します。</para>
        /// </summary>
        /// <returns>水平距離。対象が無い場合は正の無限大。</returns>
        protected float GetTargetDistance()
        {
            if (_target == null)
            {
                return float.PositiveInfinity;
            }

            Vector3 direction = _target.position - transform.position;
            direction.y = 0.0f;
            return direction.magnitude;
        }

        /// <summary>
        /// <para>対象方向を水平面で取得します。</para>
        /// </summary>
        /// <returns>正規化された方向。対象が無い場合はゼロ。</returns>
        protected Vector3 GetTargetDirection()
        {
            if (_target == null)
            {
                return Vector3.zero;
            }

            Vector3 direction = _target.position - transform.position;
            direction.y = 0.0f;
            return direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : Vector3.zero;
        }

        /// <summary>
        /// <para>敵を指定方向に移動させます。重力も適用します。</para>
        /// </summary>
        /// <param name="direction">移動方向。</param>
        /// <param name="speed">移動速度。</param>
        protected void Move(Vector3 direction, float speed)
        {
            if (_characterController == null || !_characterController.enabled)
            {
                return;
            }

            direction.y = 0.0f;
            if (direction.sqrMagnitude > Mathf.Epsilon)
            {
                direction.Normalize();
                transform.rotation = Quaternion.LookRotation(direction);
            }

            ApplyGravity();
            Vector3 movement = direction * speed + _verticalVelocity;
            _characterController.Move(movement * Time.deltaTime);
        }

        /// <summary>
        /// <para>指定した方向に敵を向けます。</para>
        /// </summary>
        /// <param name="direction">向く方向。</param>
        protected void FaceDirection(Vector3 direction)
        {
            direction.y = 0.0f;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        /// <summary>
        /// <para>ターゲットへダメージを与えます。</para>
        /// </summary>
        /// <param name="damage">ダメージ量。</param>
        protected void DamageTarget(float damage)
        {
            if (_target == null)
            {
                return;
            }

            IDamageable damageable = _target.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                damageable = _target.GetComponentInChildren<IDamageable>();
            }

            damageable?.TakeDamage(damage, transform.position);
        }

        /// <summary>
        /// <para>ターゲットが指定距離内か確認します。</para>
        /// </summary>
        /// <param name="distance">判定距離。</param>
        /// <returns>指定距離内なら true。</returns>
        protected bool IsWithinDistance(float distance)
        {
            return GetTargetDistance() <= distance;
        }

        /// <summary>
        /// <para>敵のレンダラーの色を変更します。</para>
        /// </summary>
        /// <param name="color">変更する色。</param>
        protected void SetRendererColor(Color color)
        {
            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                SetRendererColor(_renderers[i], color);
            }
        }

        /// <summary>
        /// <para>元のレンダラー色に戻します。</para>
        /// </summary>
        protected void RestoreRendererColors()
        {
            if (_renderers == null || _originalColors == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                SetRendererColor(_renderers[i], _originalColors[i]);
            }
        }

        private void Start()
        {
            if (_target == null)
            {
                SearchTargetOnce();
            }

            if (!_isInitialized && _parameters != null)
            {
                Initialize(_parameters, 1, _target);
            }
        }

        private void Update()
        {
            if (!_isInitialized)
            {
                return;
            }

            if (_currentState == EnemyState.Dead)
            {
                _destroyTimer -= Time.deltaTime;
                if (_destroyTimer <= 0.0f)
                {
                    Destroy(gameObject);
                }

                return;
            }

            switch (_currentState)
            {
                case EnemyState.Idle:
                    UpdateIdle();
                    break;
                case EnemyState.Chase:
                    UpdateChase();
                    break;
                case EnemyState.Attack:
                    OnAttack();
                    break;
                case EnemyState.Hit:
                    UpdateHit();
                    break;
            }
        }

        private void LateUpdate()
        {
            if (_healthBar == null || !_healthBar.gameObject.activeSelf)
            {
                return;
            }

            _healthBar.transform.position = transform.position + _healthBarOffset;
        }

        private void UpdateIdle()
        {
            Move(Vector3.zero, 0.0f);
            SearchTargetPeriodically();

            if (_target != null && GetTargetDistance() <= _parameters.DetectionDistance)
            {
                _currentState = EnemyState.Chase;
            }
        }

        private void UpdateChase()
        {
            if (_target == null)
            {
                _currentState = EnemyState.Idle;
                return;
            }

            if (GetTargetDistance() > _parameters.DetectionDistance * LOST_DISTANCE_MULTIPLIER)
            {
                _currentState = EnemyState.Idle;
                return;
            }

            OnChase();
        }

        private void UpdateHit()
        {
            _hitTimer -= Time.deltaTime;
            UpdateBlink();
            ApplyKnockback();

            if (_hitTimer > 0.0f)
            {
                return;
            }

            StopBlink();
            _knockbackSpeed = 0.0f;

            if (_target != null
                && GetTargetDistance() <= _parameters.DetectionDistance * LOST_DISTANCE_MULTIPLIER)
            {
                _currentState = EnemyState.Chase;
            }
            else
            {
                _currentState = EnemyState.Idle;
            }
        }

        private void ApplyGravity()
        {
            if (_characterController.isGrounded && _verticalVelocity.y < 0.0f)
            {
                _verticalVelocity.y = GROUND_VELOCITY;
            }

            _verticalVelocity.y += GRAVITY * Time.deltaTime;
        }

        private void ApplyKnockback()
        {
            if (_knockbackSpeed <= 0.0f)
            {
                Move(Vector3.zero, 0.0f);
                return;
            }

            Move(_knockbackDirection, _knockbackSpeed);
            _knockbackSpeed = Mathf.MoveTowards(_knockbackSpeed, 0.0f, KNOCKBACK_DECAY * Time.deltaTime);
        }

        private void SearchTargetPeriodically()
        {
            if (_target != null)
            {
                return;
            }

            _targetSearchTimer -= Time.deltaTime;
            if (_targetSearchTimer > 0.0f)
            {
                return;
            }

            _targetSearchTimer = TARGET_SEARCH_INTERVAL;
            SearchTargetOnce();
        }

        /// <summary>
        /// PlayerTagを探し、Targetへセット
        /// </summary>
        private void SearchTargetOnce()
        {
            GameObject player = GameObject.FindGameObjectWithTag(PLAYER_TAG);
            if (player != null)
            {
                _target = player.transform;
            }
        }

        private void UpdateBlink()
        {
            _blinkTimer -= Time.deltaTime;
            if (_blinkTimer > 0.0f)
            {
                return;
            }

            _blinkTimer = BLINK_INTERVAL;
            SetRendererColor(_isBlinking ? Color.white : Color.red);
            _isBlinking = !_isBlinking;
        }

        private void StopBlink()
        {
            _isBlinking = false;
            RestoreRendererColors();
        }

        private static Color GetRendererColor(Renderer renderer)
        {
            if (renderer is SpriteRenderer spriteRenderer)
            {
                return spriteRenderer.color;
            }

            if (renderer != null && renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Color"))
            {
                return renderer.sharedMaterial.color;
            }

            return Color.white;
        }

        private static void SetRendererColor(Renderer renderer, Color color)
        {
            if (renderer is SpriteRenderer spriteRenderer)
            {
                spriteRenderer.color = color;
                return;
            }

            if (renderer == null)
            {
                return;
            }

            MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_Color", color);
            renderer.SetPropertyBlock(propertyBlock);
        }
    }
}
