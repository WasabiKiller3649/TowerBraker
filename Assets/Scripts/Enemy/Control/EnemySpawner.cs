using R3;
using TowerBraker.BetaEnemies;
using UnityEngine;
using VContainer;

public class EnemySpawner : MonoBehaviour {
    [SerializeField] private BetaEnemyParams[] _enemyParams = default;
    [SerializeField] private BetaBaseEnemyController[] _enemyPrefabs = default;
    [SerializeField] private Transform _target = default;
    [SerializeField] private Transform _spawnPoint = default;
    [SerializeField] private float _spawnRadius = 0.0f;

    [SerializeField] private int _debugwave = default;

    private PlayerExperience _playerExperience;

    [Inject]
    public void Construct(PlayerExperience playerExperience) {
        _playerExperience = playerExperience;
    }

    /// <summary>
    /// EnemyTypeに応じた敵を出現させます。
    /// </summary>
    /// <param name="type"></param>
    public BetaBaseEnemyController SpawnEnemy(BetaEnemyType type, int wave) {
        BetaEnemyParams enemyParams = GetEnemyParams(type);
        BetaBaseEnemyController enemyPrefab = GetEnemyPrefab(type);

        Vector3 spawnPosition = GetRandomPositionInCircle(_spawnPoint.position, _spawnRadius, _spawnPoint.position.y);
        BetaBaseEnemyController enemyInstance = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity, transform)
            .Initialize(enemyParams, wave, _target);
        enemyInstance.OnDied
            .Subscribe(deathInfo => _playerExperience.AddExperience(deathInfo.Experience))
            .AddTo(this);

        return enemyInstance;
    }

    private BetaEnemyParams GetEnemyParams(BetaEnemyType type) {
        if (_enemyParams == null) {
            Debug.LogError("EnemyParamsArray Null");
            return null;
        }

        foreach (BetaEnemyParams enemyParams in _enemyParams) {
            if (enemyParams.EnemyType == type) {
                return enemyParams;
            }
        }

        return null;
    }
    public void Debubb(int type) {
        Debug.Log("Spawn" + (BetaEnemyType)type);
        SpawnEnemy((BetaEnemyType)type, _debugwave);
    }

    private BetaBaseEnemyController GetEnemyPrefab(BetaEnemyType type) {
        if (_enemyPrefabs == null) {
            Debug.LogError("EnemyPrefabsArray Null");
            return null;
        }

        foreach (BetaBaseEnemyController enemyController in _enemyPrefabs) {
            switch (type) {
                case BetaEnemyType.Charger:
                    if(enemyController is BetaChargerEnemy) {
                        return enemyController;
                    }
                    break;
                case BetaEnemyType.Shooter:
                    if(enemyController is BetaShooterEnemy) {
                        return enemyController;
                    }
                    break;
                case BetaEnemyType.Striker:
                    if(enemyController is BetaStrikerEnemy) {
                        return enemyController;
                    }
                    break;
            }
        }

        return null;
    }

    /// <summary>
    /// 円形の範囲内からランダムな座標を取得する
    /// </summary>
    /// <param name="center"></param>
    /// <param name="radius"></param>
    /// <param name="y"></param>
    /// <returns></returns>
    private Vector3 GetRandomPositionInCircle(Vector3 center, float radius, float y) {
        Vector2 offset = Random.insideUnitCircle * radius;

        return new Vector3(center.x + offset.x, y, center.z + offset.y);
    }
}