using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>突進攻撃を行うチャージャー型の敵です。</para>
    /// </summary>
    public sealed class BetaChargerEnemy : BetaBaseEnemyController
    {
        private const float CHARGE_MIN_DISTANCE = 6.0f;
        private const float CHARGE_MAX_DISTANCE = 12.0f;
        private const float CHARGE_SPEED = 10.0f;
        private const float CHARGE_DURATION = 0.7f;
        private const float WALL_STUN_DURATION = 1.5f;
        private const float CHARGE_HIT_DISTANCE = 1.0f;
        private const float WALL_NORMAL_Y_THRESHOLD = 0.5f;

        private static readonly Color WARNING_COLOR = new Color(1.0f, 0.05f, 0.05f, 1.0f);

        private enum ChargerState
        {
            Normal,
            Preparing,
            Charging,
            Stunned,
            Cooldown,
        }

        private ChargerState _chargerState;
        private Vector3 _lockedDirection;
        private float _stateTimer;
        private bool _hasDamagedTarget;

        /// <summary>
        /// <para>初期化時の固有処理を行います。</para>
        /// </summary>
        protected override void OnInitialized()
        {
            _chargerState = ChargerState.Normal;
            _stateTimer = 0.0f;
            _hasDamagedTarget = false;
        }

        /// <summary>
        /// <para>Chase状態の行動を実行します。</para>
        /// </summary>
        protected override void OnChase()
        {
            if (Target == null)
            {
                SetIdleState();
                return;
            }

            if (_chargerState == ChargerState.Stunned)
            {
                UpdateStunned();
                return;
            }

            if (_chargerState == ChargerState.Cooldown)
            {
                UpdateCooldown();
                return;
            }

            float distance = GetTargetDistance();
            Vector3 direction = GetTargetDirection();

            if (distance < CHARGE_MIN_DISTANCE)
            {
                Move(direction, Parameters.MoveSpeed);
                return;
            }

            if (distance <= CHARGE_MAX_DISTANCE && _chargerState == ChargerState.Normal)
            {
                BeginChargePreparation();
                return;
            }

            Move(direction, Parameters.MoveSpeed);
        }

        /// <summary>
        /// <para>Attack状態の行動を実行します。</para>
        /// </summary>
        protected override void OnAttack()
        {
            switch (_chargerState)
            {
                case ChargerState.Preparing:
                    UpdatePreparation();
                    break;
                case ChargerState.Charging:
                    UpdateCharging();
                    break;
                case ChargerState.Stunned:
                    UpdateStunned();
                    break;
                case ChargerState.Cooldown:
                    UpdateCooldown();
                    break;
                default:
                    SetChaseState();
                    break;
            }
        }

        /// <summary>
        /// <para>被弾時の固有処理を行います。</para>
        /// </summary>
        protected override void OnHit()
        {
            RestoreRendererColors();
            _chargerState = ChargerState.Normal;
        }

        /// <summary>
        /// <para>死亡時の固有処理を行います。</para>
        /// </summary>
        protected override void OnDeath()
        {
            RestoreRendererColors();
        }

        private void BeginChargePreparation()
        {
            _lockedDirection = GetTargetDirection();
            if (_lockedDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            FaceDirection(_lockedDirection);
            _stateTimer = Parameters.PreparationTime;
            _chargerState = ChargerState.Preparing;
            SetRendererColor(WARNING_COLOR);
            SetAttackState();
        }

        private void UpdatePreparation()
        {
            Move(Vector3.zero, 0.0f);
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > 0.0f)
            {
                return;
            }

            RestoreRendererColors();
            _hasDamagedTarget = false;
            _stateTimer = CHARGE_DURATION;
            _chargerState = ChargerState.Charging;
        }

        private void UpdateCharging()
        {
            _stateTimer -= Time.deltaTime;
            Vector3 previousPosition = transform.position;
            Move(_lockedDirection, CHARGE_SPEED);
            CheckChargeCollision(previousPosition);

            if (_chargerState != ChargerState.Charging)
            {
                return;
            }

            if (_stateTimer <= 0.0f)
            {
                FinishCharge();
            }
        }

        private void CheckChargeCollision(Vector3 previousPosition)
        {
            if (Target == null || _hasDamagedTarget)
            {
                return;
            }

            Vector3 segment = transform.position - previousPosition;
            float segmentLength = segment.magnitude;
            if (segmentLength <= Mathf.Epsilon)
            {
                return;
            }

            float projection = Vector3.Dot(Target.position - previousPosition, segment.normalized);
            float clampedProjection = Mathf.Clamp(projection, 0.0f, segmentLength);
            Vector3 closestPoint = previousPosition + segment.normalized * clampedProjection;
            Vector3 difference = Target.position - closestPoint;
            difference.y = 0.0f;

            if (difference.magnitude > CHARGE_HIT_DISTANCE)
            {
                return;
            }

            _hasDamagedTarget = true;
            DamageTarget(Parameters.AttackPower);
        }

        private void FinishCharge()
        {
            _chargerState = ChargerState.Cooldown;
            _stateTimer = Parameters.AttackCooldown;
            SetChaseState();
        }

        private void UpdateCooldown()
        {
            Move(Vector3.zero, 0.0f);
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > 0.0f)
            {
                return;
            }

            _chargerState = ChargerState.Normal;
            SetChaseState();
        }

        private void UpdateStunned()
        {
            Move(Vector3.zero, 0.0f);
            _stateTimer -= Time.deltaTime;
            if (_stateTimer > 0.0f)
            {
                return;
            }

            _chargerState = ChargerState.Cooldown;
            _stateTimer = Parameters.AttackCooldown;
            SetChaseState();
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (_chargerState != ChargerState.Charging)
            {
                return;
            }

            if (hit.collider == null || hit.collider.isTrigger)
            {
                return;
            }

            if (Target != null && hit.collider.transform.IsChildOf(Target))
            {
                return;
            }

            if (hit.normal.y > WALL_NORMAL_Y_THRESHOLD)
            {
                return;
            }

            _chargerState = ChargerState.Stunned;
            _stateTimer = WALL_STUN_DURATION;
            SetChaseState();
        }
    }
}
