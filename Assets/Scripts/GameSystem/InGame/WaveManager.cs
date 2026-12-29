using TowerBraker.BetaEnemies;
using UnityEngine;

/// <summary>
/// Wave進行を管理する
/// </summary>
public class WaveManager : MonoBehaviour {
    [SerializeField] private EnemySpawner _spawner = default;
    [SerializeField, Tooltip("出現させる敵の基本となる数")] private int _baseTotalEnemyCount = 8;
    [SerializeField, Tooltip("ステージ上に同時に出現できる敵の出現数")] private int _maxEnemyCount = 8;

    /// <summary>
    /// Wave数ごとに出現する敵の数
    /// </summary>
    private const int WAVE_PER_ENEMY = 2;

    /// <summary>
    /// ステージに出現させる残りの敵数
    /// </summary>
    private int _remainingEnemyQuantity = 0;

    private int _currentWave = 1;
    private int _currentEnemyCount = 0;
    private WaveState _currentWaveState = WaveState.Waiting;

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
        Debugger.Log(_currentWaveState.ToString());
    }

    /// <summary>
    /// Wave開始前の状態，報酬選択終了などの合図待ち
    /// </summary>
    private void OnWaiting() {
        bool shouldSltart = true;

        if(shouldSltart) {
            _remainingEnemyQuantity = GetRemainingEnemyCount(_currentWave);
            _currentWaveState = WaveState.InBattle;
        }
    }

    /// <summary>
    /// 戦闘中の状態，敵の残り数，敵の残りスポーン数等を監視する
    /// </summary>
    private void OnInBattle() {
        // 現在の敵数が最大敵数を下回っていた時，追加で敵をスポーンさせる
        if (0 < _remainingEnemyQuantity &&
            _currentEnemyCount < _maxEnemyCount) {
            Debugger.Log("EnemySpawn");
            SpawnEnemy();
        }
        Debugger.Log("EnemyRemain" + (0 < _remainingEnemyQuantity) +
            "EnemyCount" + (_currentEnemyCount < _maxEnemyCount));

        // 残り敵数が０かつステージ上の敵数０のとき，Waveを終了させる
        if(_currentEnemyCount <= 0 &&
            _remainingEnemyQuantity <= 0) {

        }
    }

    /// <summary>
    /// WaveとWaveの間，報酬三択の表示など
    /// </summary>
    private void OnBetweenWave() {

    }

    private int GetRemainingEnemyCount(int wave) {
        return _baseTotalEnemyCount + wave * WAVE_PER_ENEMY;
    }

    /// <summary>
    /// 引数の分だけ敵をスポーンさせ、
    /// 敵の上限数、一定回数スポーンさせる、などの条件により
    /// スポーンが止まる
    /// </summary>
    /// <param name="count"></param>
    private void SpawnEnemy() {
        while(0 < _remainingEnemyQuantity &&
            _currentEnemyCount < _maxEnemyCount) {
            int random = Random.Range(0, 3);

            _spawner.SpawnEnemy((BetaEnemyType)random, _currentWave);
            IncrementCurrentEnemy();
            DecreaseRemainingEnemy();
        }
    }

    private void IncrementCurrentEnemy() {
        if(_maxEnemyCount <= _currentEnemyCount) {
            _currentEnemyCount = _maxEnemyCount;
            return;
        }

        _currentEnemyCount++; 
    }

    private void DecreaseRemainingEnemy() {
        if(_remainingEnemyQuantity <= 0) {
            _remainingEnemyQuantity = 0;
            return;
        }
        _remainingEnemyQuantity--;
    }

    /// <summary>
    /// 現在のWaveを終了させる
    /// </summary>
    private void EndCurrentWave() {

    }
}