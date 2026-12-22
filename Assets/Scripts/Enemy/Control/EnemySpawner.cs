using R3;
using TowerBraker.BetaEnemies;
using UnityEngine;
using VContainer;

public class EnemySpawner : MonoBehaviour {
    [SerializeField] private BetaEnemyParams[] _enemyParams = default;
    [SerializeField] private BetaBaseEnemyController[] _enemyPrefabs = default;
    [SerializeField] private Transform _target = default;
    [SerializeField] private Transform _spawnPoint = default;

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
    public void SpawnEnemy(BetaEnemyType type, int wave) {
        BetaEnemyParams enemyParams = GetEnemyParams(type);
        BetaBaseEnemyController enemyPrefab = GetEnemyPrefab(type);

        BetaBaseEnemyController enemyInstance = Instantiate(enemyPrefab, _spawnPoint.position, Quaternion.identity, transform)
            .Initialize(enemyParams, wave, _target);
        enemyInstance.OnDied
            .Subscribe(deathInfo => _playerExperience.AddExperience(deathInfo.Experience))
            .AddTo(this);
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
}