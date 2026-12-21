using UnityEngine;

namespace TowerBraker.BetaEnemies {
    /// <summary>
    /// <para>敵の死亡情報を表します。</para>
    /// </summary>
    public struct BetaEnemyDeathInfo {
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
        public BetaEnemyDeathInfo(int experience, float equipmentDropRate, float potionDropRate, Vector3 position) {
            Experience = experience;
            EquipmentDropRate = equipmentDropRate;
            PotionDropRate = potionDropRate;
            Position = position;
        }
    }
}