using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>ベータ版敵を実行時に生成するファクトリです。</para>
    /// </summary>
    public static class BetaEnemyFactory
    {
        private const float ENEMY_RADIUS = 0.5f;
        private const float ENEMY_HEIGHT = 2.0f;
        private const float ENEMY_CENTER_Y = 1.0f;
        private const float ENEMY_SKIN_WIDTH = 0.08f;

        private static readonly Color STRIKER_COLOR = new Color(0.2f, 0.8f, 0.2f);
        private static readonly Color SHOOTER_COLOR = new Color(0.2f, 0.5f, 1.0f);
        private static readonly Color CHARGER_COLOR = new Color(1.0f, 0.5f, 0.1f);

        /// <summary>
        /// <para>指定した種類の敵を生成します。</para>
        /// </summary>
        /// <param name="enemyType">生成する敵の種類。</param>
        /// <param name="position">生成位置。</param>
        /// <param name="wave">ウェーブ番号。</param>
        /// <param name="target">攻撃対象。null の場合は Player タグを検索します。</param>
        /// <param name="parent">生成した敵の親Transform。</param>
        /// <returns>生成した敵。生成に失敗した場合は null。</returns>
        public static BetaBaseEnemyController Create(BetaEnemyType enemyType, 
            Vector3 position,
            int wave = 1, Transform target = null, Transform parent = null)
        {
            // NOTE:Spawnerから注入するので不要
            BetaEnemyParams parameters = BetaEnemyParams.CreateDefault(enemyType);
            if (parameters == null)
            {
                return null;
            }

            // NOTE:Prefabを使用する
            GameObject enemyObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyObject.name = GetEnemyName(enemyType);

            // NOTE:座標はSpawnerでランダム化
            enemyObject.transform.position = position;

            if (parent != null)
            {
                enemyObject.transform.SetParent(parent, true);
            }

            // NOTE:不要
            CapsuleCollider capsuleCollider = enemyObject.GetComponent<CapsuleCollider>();
            if (capsuleCollider != null)
            {
                Object.Destroy(capsuleCollider);
            }

            // NOTE:CharacterController設定はPrefabで対応するので不要
            CharacterController characterController = enemyObject.AddComponent<CharacterController>();
            characterController.radius = ENEMY_RADIUS;
            characterController.height = ENEMY_HEIGHT;
            characterController.center = new Vector3(0.0f, ENEMY_CENTER_Y, 0.0f);
            characterController.skinWidth = ENEMY_SKIN_WIDTH;
            characterController.minMoveDistance = 0.0f;

            // NOTE:不要
            Renderer enemyRenderer = enemyObject.GetComponent<Renderer>();
            if (enemyRenderer != null)
            {
                enemyRenderer.material.color = GetEnemyColor(enemyType);
            }

            // NOTE:Prefabに事前に付けるので不要
            BetaBaseEnemyController controller = AddEnemyController(enemyObject, enemyType);
            if (controller == null)
            {
                Object.Destroy(enemyObject);
                Object.Destroy(parameters);
                return null;
            }

            // NOTE:Spawnerで行うので不要
            controller.Initialize(parameters, wave, target);
            return controller;
        }

        /// <summary>
        /// 引数のオブジェクトにEnemyTypeに応じたControllerコンポーネントをアタッチ
        /// </summary>
        /// <param name="enemyObject"></param>
        /// <param name="enemyType"></param>
        /// <returns></returns>
        private static BetaBaseEnemyController AddEnemyController(GameObject enemyObject, BetaEnemyType enemyType)
        {
            switch (enemyType)
            {
                case BetaEnemyType.Striker:
                    return enemyObject.AddComponent<BetaStrikerEnemy>();
                case BetaEnemyType.Shooter:
                    return enemyObject.AddComponent<BetaShooterEnemy>();
                case BetaEnemyType.Charger:
                    return enemyObject.AddComponent<BetaChargerEnemy>();
                default:
                    return null;
            }
        }

        private static string GetEnemyName(BetaEnemyType enemyType)
        {
            switch (enemyType)
            {
                case BetaEnemyType.Striker:
                    return "Beta_Striker";
                case BetaEnemyType.Shooter:
                    return "Beta_Shooter";
                case BetaEnemyType.Charger:
                    return "Beta_Charger";
                default:
                    return "Beta_Unknown";
            }
        }

        private static Color GetEnemyColor(BetaEnemyType enemyType)
        {
            switch (enemyType)
            {
                case BetaEnemyType.Striker:
                    return STRIKER_COLOR;
                case BetaEnemyType.Shooter:
                    return SHOOTER_COLOR;
                case BetaEnemyType.Charger:
                    return CHARGER_COLOR;
                default:
                    return Color.white;
            }
        }
    }
}
