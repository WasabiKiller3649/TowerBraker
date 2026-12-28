using TowerBraker.BetaEnemies;
using UnityEngine;

/// <summary>
/// Wave進行を管理する
/// </summary>
public class WaveManager : MonoBehaviour {
    [SerializeField] private EnemySpawner _spawner = default;
    [SerializeField, Tooltip("出現させる敵の基本となる数")] private int _baseTotalEnemyCount = 8;
    [SerializeField, Tooltip("ステージ上に同時に出現できる敵の出現数")] private float _maxEnemyCount = 8;

    /// <summary>
    /// Wave数ごとに出現する敵の数
    /// </summary>
    private const int WAVE_PER_ENEMY = 2;

    private bool _isAllEnemyDown = false;
    private int _currentWave = 1;
    private int _currentEnemyCount = 0;

    private void Update() {
        if(_isAllEnemyDown) {
            ToNextWave();
        }
    }

    /// <summary>
    /// Waveを一段階進める
    /// </summary>
    private void ToNextWave() {
        int nextWave = _currentWave + 1;

        int appearanceEnemyCount = _baseTotalEnemyCount + nextWave * WAVE_PER_ENEMY;


    }

    /// <summary>
    /// 引数の分だけ敵をスポーンさせ、
    /// 敵の上限数、一定回数スポーンさせる、などの条件により
    /// スポーンが止まる
    /// </summary>
    /// <param name="count"></param>
    private void SpawnEnemy(int count) {
        while(_currentEnemyCount < 8 &&
            count < 1) {
            int random = Random.Range(0, 3);

            _spawner.SpawnEnemy((BetaEnemyType)random, _currentWave);
            _currentEnemyCount++;
        }
    }
}