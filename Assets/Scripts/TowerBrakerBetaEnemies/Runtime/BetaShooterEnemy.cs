using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>遠距離射撃を行うシューター型の敵です。</para>
    /// </summary>
    public sealed class BetaShooterEnemy : BetaBaseEnemyController
    {
        private const float MIN_KEEP_DISTANCE = 8.0f;
        private const float MAX_KEEP_DISTANCE = 12.0f;
        private const float PROJECTILE_SPEED = 12.0f;
        private const float PROJECTILE_RADIUS = 0.3f;
        private const float PROJECTILE_LIFETIME = 3.0f;
        private const float PROJECTILE_SPAWN_HEIGHT = 1.0f;
        private const float PROJECTILE_SPAWN_FORWARD = 1.0f;

        private float _preparationTimer;
        private float _cooldownTimer;
        private Vector3 _lockedDirection;
        private bool _isPreparing;

        /// <summary>
        /// <para>初期化時の固有処理を行います。</para>
        /// </summary>
        protected override void OnInitialized()
        {
            _preparationTimer = 0.0f;
            _cooldownTimer = 0.0f;
            _isPreparing = false;
        }

        /// <summary>
        /// <para>Chase状態の行動を実行します。</para>
        /// </summary>
        protected override void OnChase()
        {
            _cooldownTimer -= Time.deltaTime;

            if (Target == null)
            {
                SetIdleState();
                return;
            }

            float distance = GetTargetDistance();
            Vector3 direction = GetTargetDirection();

            if (distance < MIN_KEEP_DISTANCE)
            {
                Move(-direction, Parameters.MoveSpeed);
                FaceDirection(direction);
                return;
            }

            if (distance > MAX_KEEP_DISTANCE)
            {
                Move(direction, Parameters.MoveSpeed);
                FaceDirection(direction);
                return;
            }

            Move(Vector3.zero, 0.0f);
            FaceDirection(direction);

            if (_cooldownTimer <= 0.0f)
            {
                BeginAttack();
            }
        }

        /// <summary>
        /// <para>Attack状態の行動を実行します。</para>
        /// </summary>
        protected override void OnAttack()
        {
            Move(Vector3.zero, 0.0f);

            if (!_isPreparing)
            {
                SetChaseState();
                return;
            }

            _preparationTimer -= Time.deltaTime;
            if (_preparationTimer > 0.0f)
            {
                return;
            }

            _isPreparing = false;
            Shoot();
            _cooldownTimer = Parameters.AttackCooldown;
            SetChaseState();
        }

        private void BeginAttack()
        {
            _lockedDirection = GetTargetDirection();
            if (_lockedDirection.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            FaceDirection(_lockedDirection);
            _preparationTimer = Parameters.PreparationTime;
            _isPreparing = true;
            SetAttackState();
            
            // NOTE:リファクタ対象
            _animator.PlayAttackAnimation();
        }

        private void Shoot()
        {
            if (Target == null)
            {
                return;
            }

            // NOTE:プロジェクタイルの取得、差し替え対象
            GameObject projectileObject = new GameObject("BetaEnemyProjectile");

            // NOTE:座標の調整
            projectileObject.transform.position = transform.position
                + Vector3.up * PROJECTILE_SPAWN_HEIGHT
                + _lockedDirection * PROJECTILE_SPAWN_FORWARD;

            // NOTE:プロジェクタイルの初期化、取得処理にまとめるので不要
            BetaEnemyProjectile projectile = projectileObject.AddComponent<BetaEnemyProjectile>();
            projectile.Initialize(_lockedDirection, PROJECTILE_SPEED, PROJECTILE_RADIUS,
                PROJECTILE_LIFETIME, Parameters.AttackPower, Target);
        }
    }
}
