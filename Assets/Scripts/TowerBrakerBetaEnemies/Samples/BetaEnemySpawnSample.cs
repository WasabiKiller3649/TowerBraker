using R3;
using UnityEngine;

namespace TowerBraker.BetaEnemies.Samples
{
    /// <summary>
    /// <para>ベータ版敵3種を生成するサンプルです。空のGameObjectへ付けて使います。</para>
    /// </summary>
    public sealed class BetaEnemySpawnSample : MonoBehaviour
    {
        [SerializeField] private Transform _player;
        [SerializeField] private int _wave = 1;

        private void Start()
        {
            Spawn(BetaEnemyType.Striker, new Vector3(3.0f, 0.0f, 3.0f));
            Spawn(BetaEnemyType.Shooter, new Vector3(6.0f, 0.0f, 3.0f));
            Spawn(BetaEnemyType.Charger, new Vector3(9.0f, 0.0f, 3.0f));
        }

        private void Spawn(BetaEnemyType enemyType, Vector3 position)
        {
            BetaBaseEnemyController enemy = BetaEnemyFactory.Create(enemyType, position, _wave, _player);
            if (enemy == null)
            {
                return;
            }

            enemy.OnDied.Subscribe(OnEnemyDied)
                .AddTo(this);   
        }

        private void OnEnemyDied(BetaEnemyDeathInfo deathInfo)
        {
            Debug.Log($"経験値: {deathInfo.Experience} / 装備率: {deathInfo.EquipmentDropRate} / "
                + $"ポーション率: {deathInfo.PotionDropRate} / 位置: {deathInfo.Position}");
        }
    }
}
