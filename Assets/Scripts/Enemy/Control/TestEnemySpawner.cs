using TowerBraker.BetaEnemies;
using UnityEngine;

/// <summary>
/// 敵スポナーのテストクラス
/// </summary>
public class TestEnemySpawner : MonoBehaviour {
    [SerializeField] private BetaBaseEnemyController _enemyPrefab = default;
    [SerializeField] private Transform _spawnPoint = default;
    [SerializeField] private BetaEnemyParams _params = default;
    [SerializeField] private int _wave = 0;
    [SerializeField] private Transform _target = default;

    /// <summary>
    /// 敵スポーンと初期化
    /// </summary>
    public void SpawnEnemy() {
        BetaBaseEnemyController enemy = Instantiate(_enemyPrefab, _spawnPoint.position, 
            Quaternion.identity, transform);

        enemy.Initialize(_params, _wave, _target);
    }


    private void Awake() {
        SpawnEnemy();
    }
}