using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>ベータ版敵のパラメーターを保持します。</para>
    /// <para>Initialize は値を直接書き換えるため、複数の敵で同一インスタンスを共有しないでください。</para>
    /// </summary>
    [CreateAssetMenu(fileName = "BetaEnemyParams", menuName = "TowerBraker/Beta Enemies/Enemy Params")]
    public sealed class BetaEnemyParams : ScriptableObject
    {
        private const float WAVE_SCALE_RATE = 0.1f;
        private const int MIN_WAVE = 1;

        [Header("Identity")]
        [SerializeField] private BetaEnemyType _enemyType;

        [Header("Combat")]
        [SerializeField] [Min(1.0f)] private float _maxHp = 30.0f;
        [SerializeField] [Min(0.0f)] private float _attackPower = 8.0f;
        [SerializeField] [Min(0.0f)] private float _moveSpeed = 3.2f;
        [SerializeField, Range(0.0f, 1.0f)] private float _rotateSmooth = 0.0f;
        [SerializeField] [Min(0.0f)] private float _detectionDistance = 15.0f;
        [SerializeField] [Min(0.0f)] private float _attackDistance = 1.8f;
        [SerializeField] [Min(0.0f)] private float _preparationTime = 0.5f;
        [SerializeField] [Min(0.0f)] private float _attackCooldown = 1.2f;

        [Header("Reward")]
        [SerializeField] [Min(0)] private int _experience = 10;
        [SerializeField] [Range(0.0f, 1.0f)] private float _equipmentDropRate = 0.15f;
        [SerializeField] [Range(0.0f, 1.0f)] private float _potionDropRate = 0.2f;

        [Header("ChaseParams")]
        [SerializeField] private float _minKeepDistance = 0.0f;
        [SerializeField] private float _maxKeepDistance = 0.0f;

        private bool _isWaveScaleApplied;

        /// <summary>
        /// <para>敵の種類を取得します。</para>
        /// </summary>
        public BetaEnemyType EnemyType => _enemyType;

        /// <summary>
        /// <para>最大HPを取得します。</para>
        /// </summary>
        public float MaxHp => _maxHp;

        /// <summary>
        /// <para>攻撃力を取得します。</para>
        /// </summary>
        public float AttackPower => _attackPower;

        /// <summary>
        /// <para>移動速度を取得します。</para>
        /// </summary>
        public float MoveSpeed => _moveSpeed;

        /// <summary>
        /// 回転の補間地を取得します。
        /// </summary>
        public float RotateSmooth => _rotateSmooth;

        /// <summary>
        /// <para>発見距離を取得します。</para>
        /// </summary>
        public float DetectionDistance => _detectionDistance;

        /// <summary>
        /// <para>攻撃距離を取得します。</para>
        /// </summary>
        public float AttackDistance => _attackDistance;

        /// <summary>
        /// <para>攻撃予備動作時間を取得します。</para>
        /// </summary>
        public float PreparationTime => _preparationTime;

        /// <summary>
        /// <para>攻撃クールダウンを取得します。</para>
        /// </summary>
        public float AttackCooldown => _attackCooldown;

        /// <summary>
        /// <para>獲得経験値を取得します。</para>
        /// </summary>
        public int Experience => _experience;

        /// <summary>
        /// <para>装備ドロップ率を取得します。</para>
        /// </summary>
        public float EquipmentDropRate => _equipmentDropRate;

        /// <summary>
        /// <para>ポーションドロップ率を取得します。</para>
        /// </summary>
        public float PotionDropRate => _potionDropRate;

        /// <summary>
        /// <para>ウェーブに応じたHPと攻撃力の補正を適用します。二重適用はしません。</para>
        /// </summary>
        /// <param name="wave">現在のウェーブ番号。1未満の場合は1として扱います。</param>
        public void Initialize(int wave)
        {
            if (_isWaveScaleApplied)
            {
                return;
            }

            _isWaveScaleApplied = true;

            int validWave = Mathf.Max(MIN_WAVE, wave);
            float scale = 1.0f + WAVE_SCALE_RATE * (validWave - 1);
            _maxHp *= scale;
            _attackPower *= scale;
        }

        /// <summary>
        /// <para>敵種別に対応した既定パラメーターを生成します。</para>
        /// </summary>
        /// <param name="enemyType">生成する敵の種類。</param>
        /// <returns>新しい敵パラメーター。未定義の種類の場合は null。</returns>
        public static BetaEnemyParams CreateDefault(BetaEnemyType enemyType)
        {
            BetaEnemyParams parameters = CreateInstance<BetaEnemyParams>();
            parameters._enemyType = enemyType;

            switch (enemyType)
            {
                case BetaEnemyType.Striker:
                    parameters.SetValues(30.0f, 8.0f, 3.2f, 15.0f, 1.8f, 0.5f, 1.2f, 10, 0.15f, 0.2f);
                    break;
                case BetaEnemyType.Shooter:
                    parameters.SetValues(20.0f, 6.0f, 2.6f, 18.0f, 12.0f, 0.7f, 2.0f, 14, 0.2f, 0.15f);
                    break;
                case BetaEnemyType.Charger:
                    parameters.SetValues(50.0f, 14.0f, 2.8f, 16.0f, 12.0f, 0.8f, 2.5f, 20, 0.25f, 0.1f);
                    break;
                default:
                    Destroy(parameters);
                    return null;
            }

            return parameters;
        }

        private void SetValues(float maxHp, float attackPower, float moveSpeed, float detectionDistance,
            float attackDistance, float preparationTime, float attackCooldown, int experience,
            float equipmentDropRate, float potionDropRate)
        {
            _maxHp = maxHp;
            _attackPower = attackPower;
            _moveSpeed = moveSpeed;
            _detectionDistance = detectionDistance;
            _attackDistance = attackDistance;
            _preparationTime = preparationTime;
            _attackCooldown = attackCooldown;
            _experience = experience;
            _equipmentDropRate = equipmentDropRate;
            _potionDropRate = potionDropRate;
        }
    }
}
