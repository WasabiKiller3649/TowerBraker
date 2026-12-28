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
    private WaveState _currentWaveState = default;

    private void Update() {
        switch(_currentWaveState) {
            case WaveState.Waiting:
                OnWaiting();
                break;
            case WaveState.InBattle:
                OnInBattle();
                break;
            case WaveState.BetweenWave:
                OnBetweenWave();
                break;
        }
    }

    /// <summary>
    /// Wave開始前の状態，報酬選択終了などの合図待ち
    /// </summary>
    private void OnWaiting() {

    }

    /// <summary>
    /// 戦闘中の状態，敵の残り数，敵の残りスポーン数等を監視する
    /// </summary>
    private void OnInBattle() {

    }

    /// <summary>
    /// WaveとWaveの間，報酬三択の表示など
    /// </summary>
    private void OnBetweenWave() {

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