using System;
using UnityEngine;

/// <summary>
/// <para>コンボ段階に対応する攻撃データを取得します。</para>
/// </summary>
public sealed class PlayerAttackDataFactory
{
    private readonly PlayerAttackData[] _playerAttackDatas;

    /// <summary>
    /// <para>攻撃データの一覧を指定して初期化します。</para>
    /// </summary>
    /// <param name="playerAttackDatas">コンボ段階ごとの攻撃データ。nullの場合は未設定として扱います。</param>
    public PlayerAttackDataFactory(PlayerAttackData[] playerAttackDatas)
    {
        _playerAttackDatas = playerAttackDatas ?? Array.Empty<PlayerAttackData>();
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃データを取得します。見つからない場合は先頭の有効なデータを返します。</para>
    /// </summary>
    /// <param name="attack">コンボ段階。</param>
    /// <returns>攻撃データ。有効なデータが1件も無い場合は null。</returns>
    public PlayerAttackData GetAttackData(PlayerAttack attack)
    {
        if (TrySearchAttackData(attack, out PlayerAttackData attackData))
        {
            return attackData;
        }

        Debug.LogError("指定したコンボ段階の攻撃データが設定されていません。");

        foreach (PlayerAttackData data in _playerAttackDatas)
        {
            if (data != null)
            {
                return data;
            }
        }

        Debug.LogError("有効な攻撃データが設定されていません。");
        return null;
    }

    /// <summary>
    /// <para>指定したコンボ段階の攻撃データを探します。</para>
    /// </summary>
    /// <param name="attack">コンボ段階。</param>
    /// <param name="attackData">見つかった攻撃データ。見つからない場合は null。</param>
    /// <returns>見つかった場合は true。</returns>
    private bool TrySearchAttackData(PlayerAttack attack, out PlayerAttackData attackData)
    {
        foreach (PlayerAttackData data in _playerAttackDatas)
        {
            if (data != null && data.AttackType == attack)
            {
                attackData = data;
                return true;
            }
        }

        attackData = null;
        return false;
    }
}
