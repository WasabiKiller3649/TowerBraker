using UnityEngine;

/// <summary>
/// プレイヤーのレベルアップの回数を記録する
/// </summary>
public class LevelUpCountHoldQueue {
    private int _count = 0;

    public void Increment() {
        Debug.Log("Increment");
        _count++;
    }

    public void Decrement() {
        if(_count <= 0 ) {
            return;
        }

        _count--;
    }

    /// <summary>
    /// レベルアップするべきかだけ判断し、
    /// 回数の消費は行わない
    /// </summary>
    /// <returns></returns>
    public bool ShouldLevelUp() {
        return _count > 0;
    }

    public void Reset() {
        _count = 0;
    }
}