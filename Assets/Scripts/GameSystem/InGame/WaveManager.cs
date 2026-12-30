using System.Collections.Generic;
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

    private List<BetaBaseEnemyController> _currentEnemies = default;

    private int _currentWave = 1;
    private WaveState _currentWaveState = WaveState.Waiting;

    private void Awake() {
        _currentEnemies = new List<BetaBaseEnemyController>();
    }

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
        Debugger.Log(_currentWaveState.ToString(), e_debuggerTag.tag_2);
    }

    /// <summary>
    /// Wave開始前の状態，報酬選択終了などの合図待ち
    /// </summary>
    private void OnWaiting() {
        bool shouldSltart = true;

        if(shouldSltart) {
            StartWave(_currentWave);
        }
    }

    /// <summary>
    /// 戦闘中の状態，敵の残り数，敵の残りスポーン数等を監視する
    /// </summary>
    private void OnInBattle() {
        int enemyCount = _currentEnemies.Count;

        // 敵リストを見て，死んでいる敵がいたら、敵リストから除外する
        for(int i  = enemyCount - 1; 0 <= i;  i--) {
            // NOTE:敵リストから死んだ敵を除外しているので，オブジェクトプール化などにしたらここの処理を変える必要あり
            if (!_currentEnemies[i].IsAlive) {
                _currentEnemies.Remove(_currentEnemies[i]);
            }
        }

        // 現在の敵数が最大敵数を下回っていた時，追加で敵をスポーンさせる
        if (0 < _remainingEnemyQuantity &&
            enemyCount < _maxEnemyCount) {
            SpawnEnemy();
        }

        // 残り敵数が０かつステージ上の敵数０のとき，Waveを終了させる
        if(enemyCount <= 0 &&
            _remainingEnemyQuantity <= 0) {
            EndCurrentWave();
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
    /// Wave数に応じたWaveの開始処理をする
    /// </summary>
    /// <param name="waveCount"></param>
    private void StartWave(int waveCount) {
        _remainingEnemyQuantity = GetRemainingEnemyCount(waveCount);
        Debugger.Log("EnemyTotal" + _remainingEnemyQuantity);
        _currentWaveState = WaveState.InBattle;
    }

    /// <summary>
    /// 引数の分だけ敵をスポーンさせ、
    /// 敵の上限数、一定回数スポーンさせる、などの条件により
    /// スポーンが止まる
    /// </summary>
    /// <param name="count"></param>
    private void SpawnEnemy() {
        while(0 < _remainingEnemyQuantity &&
            _currentEnemies.Count < _maxEnemyCount) {
            int random = Random.Range(0, 3);

            Debugger.Log("EnemySpawn");
            _currentEnemies.Add(
                _spawner.SpawnEnemy((BetaEnemyType)random, _currentWave)
                );            
            DecreaseRemainingEnemy();
        }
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
        _currentWave++;
        StartWave(_currentWave);
    }
}