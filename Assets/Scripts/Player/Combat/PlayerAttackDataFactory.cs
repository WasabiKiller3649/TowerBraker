using UnityEngine;

public class PlayerAttackDataFactory {
    private readonly PlayerAttackData[] _playerAttackDatas = default;

    public PlayerAttackDataFactory(PlayerAttackData[] playerAttackDatas) {
        _playerAttackDatas = playerAttackDatas;
    }

    public PlayerAttackData GetAttackData(PlayerAttack attack) {
        bool isFound = TrySerchAttackData(attack, out PlayerAttackData attackData);

        if(!isFound) {
            Debug.LogError("AttackData None");

            if(_playerAttackDatas == null ||
                _playerAttackDatas.Length == 0) {
                Debug.LogError("PlayerAttackDataArray NotSet");
                return null;
            }
            return _playerAttackDatas[0];
        }

        return attackData;
    }

    private bool TrySerchAttackData(PlayerAttack attack, out PlayerAttackData attackData) {
        if(_playerAttackDatas == null) {
            Debug.LogError("AttackDataArray Null");
            attackData = null;
            return false;
        }

        foreach (PlayerAttackData data in _playerAttackDatas) {
            if (data.AttackType == attack) {
                attackData = data;
                return true;
            }
        }

        attackData = null;
        return false;
    }
}