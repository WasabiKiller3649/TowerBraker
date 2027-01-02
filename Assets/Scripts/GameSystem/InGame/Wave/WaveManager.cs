using UnityEngine;

/// <summary>
/// 現在のWave数の保持と外部公開をする
/// </summary>
public class WaveManager : MonoBehaviour {
    private int _currentWave = 0;

    public int CurrentWave => _currentWave;

    /// <summary>
    /// Waveを一つ進める
    /// </summary>
    public void IncrementWave() {
        _currentWave++;
    }
}