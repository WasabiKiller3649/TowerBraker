using UnityEngine;

/// <summary>
/// ドア通過の通知データ。
/// </summary>
public readonly struct DoorPassageEvent
{
    /// <summary>通過した向き。</summary>
    public DoorPassageDirection Direction { get; }

    /// <summary>ドアに設定された階番号。</summary>
    public int FloorNumber { get; }

    /// <summary>通過したPlayerのTransform。</summary>
    public Transform Player { get; }

    /// <summary>
    /// 通知データを生成する。
    /// </summary>
    /// <param name="direction">通過した向き。</param>
    /// <param name="floorNumber">階番号。</param>
    /// <param name="player">通過したPlayerのTransform。</param>
    public DoorPassageEvent(DoorPassageDirection direction, int floorNumber, Transform player)
    {
        Direction = direction;
        FloorNumber = floorNumber;
        Player = player;
    }
}
