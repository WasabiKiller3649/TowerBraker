using UnityEngine;

/// <summary>
/// <para>コンボ段階に対応する攻撃データと攻撃ステップデータを取得します。</para>
/// </summary>
public sealed class PlayerAttackDataFactory
{
    private readonly PlayerAttackData[] _playerAttackDatas;
    private readonly AttackStepData[] _attackStepDatas;

    /// <summary>
    /// <para>攻撃データと攻撃ステップデータの一覧を指定して初期化します。</para>
    /// </summary>
    /// <param name="playerAttackDatas">コンボ段階ごとの攻撃データ。</param>
    /// <param name="attackStepDatas">コンボ段階ごとの攻撃ステップデータ。</param>
    public PlayerAttackDataFactory(PlayerAttackData[] playerAttackDatas,
        AttackStepData[] attackStepDatas)
    {
        _playerAttackDatas = playerAttackDatas;
        _attackStepDatas = attackStepDatas;
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃データを取得します。</para>
    /// </summary>
    /// <param name="attack">取得する攻撃のコンボ段階。</param>
    /// <returns>対応する攻撃データ。見つからない場合は先頭のデータ、未設定の場合はnullです。</returns>
    public PlayerAttackData GetAttackData(PlayerAttack attack)
    {
        if (TrySearchAttackData(attack, out PlayerAttackData attackData))
        {
            return attackData;
        }

        Debug.LogError($"攻撃種別 {attack} に対応するPlayerAttackDataがありません。");

        if (_playerAttackDatas == null || _playerAttackDatas.Length == 0)
        {
            Debug.LogError("PlayerAttackDataが設定されていません。");
            return null;
        }

        return _playerAttackDatas[0];
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃ステップデータを取得します。</para>
    /// </summary>
    /// <param name="attack">取得する攻撃のコンボ段階。</param>
    /// <returns>対応する攻撃ステップデータ。見つからない場合は先頭のデータ、未設定の場合はnullです。</returns>
    public AttackStepData GetAttackStepData(PlayerAttack attack)
    {
        if (TrySearchAttackData(attack, out AttackStepData attackStepData))
        {
            return attackStepData;
        }

        Debug.LogError($"攻撃種別 {attack} に対応するAttackStepDataがありません。");

        if (_attackStepDatas == null || _attackStepDatas.Length == 0)
        {
            Debug.LogError("AttackStepDataが設定されていません。");
            return null;
        }

        return _attackStepDatas[0];
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃データを探します。</para>
    /// </summary>
    /// <param name="attack">探す攻撃のコンボ段階。</param>
    /// <param name="attackData">見つかった攻撃データ。見つからない場合はnullです。</param>
    /// <returns>見つかった場合は true。</returns>
    private bool TrySearchAttackData(PlayerAttack attack, out PlayerAttackData attackData)
    {
        attackData = null;

        if (_playerAttackDatas == null)
        {
            return false;
        }

        foreach (PlayerAttackData data in _playerAttackDatas)
        {
            if (data != null && data.AttackType == attack)
            {
                attackData = data;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃ステップデータを探します。</para>
    /// </summary>
    /// <param name="attack">探す攻撃のコンボ段階。</param>
    /// <param name="attackStepData">見つかった攻撃ステップデータ。見つからない場合はnullです。</param>
    /// <returns>見つかった場合は true。</returns>
    private bool TrySearchAttackData(PlayerAttack attack, out AttackStepData attackStepData)
    {
        attackStepData = null;

        if (_attackStepDatas == null)
        {
            return false;
        }

        foreach (AttackStepData data in _attackStepDatas)
        {
            if (data != null && data.AttackType == attack)
            {
                attackStepData = data;
                return true;
            }
        }

        return false;
    }
}
