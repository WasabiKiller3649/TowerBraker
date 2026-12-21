using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>近接攻撃を行うストライカー型の敵です。</para>
    /// </summary>
    public sealed class BetaStrikerEnemy : BetaBaseEnemyController
    {
        private const float ATTACK_ANGLE = 90.0f;
        private const float ATTACK_HALF_ANGLE = ATTACK_ANGLE * 0.5f;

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

            Vector3 targetDirection = GetTargetDirection();

            if (GetTargetDistance() <= Parameters.AttackDistance)
            {
                if (_cooldownTimer <= 0.0f)
                {
                    BeginAttack();
                    return;
                }

                FaceDirection(targetDirection);
                Move(Vector3.zero, 0.0f);
                return;
            }

            Move(targetDirection, Parameters.MoveSpeed);
            FaceDirection(targetDirection);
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
            ExecuteAttack();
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

        private void ExecuteAttack()
        {
            if (Target == null)
            {
                return;
            }

            Vector3 direction = Target.position - transform.position;
            direction.y = 0.0f;
            float distance = direction.magnitude;

            if (distance > Parameters.AttackDistance || distance <= Mathf.Epsilon)
            {
                return;
            }

            float angle = Vector3.Angle(_lockedDirection, direction.normalized);
            if (angle > ATTACK_HALF_ANGLE)
            {
                return;
            }

            DamageTarget(Parameters.AttackPower);
        }
    }
}
