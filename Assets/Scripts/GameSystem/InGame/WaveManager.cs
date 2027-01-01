using System.Collections.Generic;
using System.Collections;
using TowerBraker.BetaEnemies;
using UnityEngine;
using Unity.VisualScripting;

/// <summary>
/// Wave進行を管理する
/// </summary>
public class WaveManager : MonoBehaviour {
    [SerializeField] private EnemySpawner _spawner = default;
    [SerializeField, Tooltip("出現させる敵の基本となる数")] private int _baseTotalEnemyCount = 8;
    [SerializeField, Tooltip("ステージ上に同時に出現できる敵の出現数")] private int _maxEnemyCount = 8;

    [SerializeField, Tooltip("Wave終了から、レベルアップの報酬が提示されるまでの時間")] private float _levelUpTime = 0.0f;

    /// <summary>
    /// Wave数ごとに出現する敵の数
    /// </summary>
    private const int WAVE_PER_ENEMY = 2;

    /// <summary>
    /// ステージに出現させる残りの敵数
    /// </summary>
    private int _remainingEnemyQuantity = 0;

    /// <summary>
    /// Wave終了後の報酬を出し終わっているか
    /// </summary>
    private bool _isRewardServed = false;

    /// <summary>
    /// 報酬を表示し、Playerの選択町の状態に使う
    /// </summary>
    private bool _isRewardDisplaying = false;

    /// <summary>
    /// Playerが次の階に到達したかどうか
    /// </summary>
    private bool _isPlayerReachedNextFloor = false;

    private List<BetaBaseEnemyController> _currentEnemies = default;

    private int _currentWave = 1;
    private float _elapsedTime = 0.0f;
    private WaveState _currentWaveState = WaveState.Waiting;
    private LevelUpController _levelUpController = default;
    private StairGate _gate = default;

    private void Awake() {
        _currentEnemies = new List<BetaBaseEnemyController>();
    }

    private void Update() {
        float deltaTime = Time.deltaTime;
        _elapsedTime += deltaTime;

        switch (_currentWaveState) {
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

    private void ChangeState(WaveState next) {
        _currentWaveState = next;
        _elapsedTime = 0.0f;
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
            ChangeState(WaveState.BetweenWave);
        }
    }

    /// <summary>
    /// WaveとWaveの間，報酬三択の表示など
    /// </summary>
    private void OnBetweenWave() {
        /*/
         * 報酬フェーズ
         * ドア開放
         * 次の階に到達したらInBattleへ遷移
        */

        if(_isRewardDisplaying) {
            return;
        }

        if(!_isRewardServed) {
            if (_levelUpTime <= _elapsedTime) {
                /*/処理の流れ
                 * 1.報酬を出す
                 * 2.Playerが選択するまで待つ
                 * 3.選択町が終わったら、次の報酬を出すか、次の処理へ進むか判断する
                 * 4.報酬を出す場合は、1.に戻る。次へ進む場合は、_isRewardServedをTrueにする
                */

                if(_levelUpController.ServeReward()) {
                    _isRewardDisplaying = true;
                }
                else {
                    _isRewardServed = true;
                }
            }
            return;
        }

        // NOTE:報酬の表示を全部出しきったら階の出入り口ドアを開放する
        if(_gate.IsClosed) {
            _gate.Open();
        }

        // NOTE:出入口ドアを通過したらInBattleへ遷移する
        // 条件：報酬がすべて出ているかつ、Playerが上階へ到達した
        if(_isPlayerReachedNextFloor && _isRewardServed) {
            _currentWave++;
            StartWave(_currentWave);
            ChangeState(WaveState.InBattle);
        }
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
        _isPlayerReachedNextFloor = false;
        _isRewardServed = false;
        ChangeState(WaveState.InBattle);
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
    /// Playerが報酬を選択したときに呼ぶ
    /// </summary>
    public void OnSelectReward() {
        _isRewardDisplaying = false;
    }

    /// <summary>
    /// Playerが居る会の出入り口ドアをセットする
    /// </summary>
    /// <param name="gate"></param>
    public void SetGate(StairGate gate) {
        _gate = gate;
    }
}