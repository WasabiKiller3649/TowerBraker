using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// コンストラクタからPlayerInputを設定し、そのInputを一定時間バッファするクラス
/// 入力を押されたときのUnscaledTimeを記録し、読み取り時との差分で判定する
/// </summary>
public class InputBuffer {
    /// <summary>
    /// 入力とバッファ時間を紐づける
    /// </summary>
    private readonly InputBufferData[] _inputBufferDatas = default;

    /// <summary>
    /// 最後に押された時間を記録する
    /// 添え字は対応させる
    /// </summary>
    private readonly float[] _lastInputTime = default;

    public InputBuffer(InputBufferData[] inputBufferDatas) {
        _inputBufferDatas = SortArray(inputBufferDatas);

        int max = 0;
        for(int i = 0; i < _inputBufferDatas.Length; i++) {
            int index = (int)_inputBufferDatas[i].InputType;
            if (index > max) {
                max = index;
            }
        }

        // 添え字をInputTypeに対応させるため、最大値+1の配列を作る
        _lastInputTime = new float[max + 1];

        for (int i = 0; i < _lastInputTime.Length; i++) {
            _lastInputTime[i] = -1.0f;
        }
    }

    public void AddInput(PlayerInput input) {
        int index = (int)input;
        _lastInputTime[index] = Time.unscaledTime;
    }

    public bool CanUseInput(PlayerInput input) {
        int index = (int)input;
        float bufferTime = _inputBufferDatas[index].BufferTime;

        // バッファ時間がマイナスの時は未入力と見なす
        if (bufferTime < 0.0f){
            return false;
        }

        float lastInputTime = _lastInputTime[index];

        bool canUse = Time.unscaledTime - lastInputTime <= bufferTime;

        return canUse;
    }

    /// <summary>
    /// 全入力バッファを消去
    /// </summary>
    public void ClearAllBuffer() {
        for (int i = 0; i < _lastInputTime.Length; i++) {
            _lastInputTime[i] = -1.0f;
        }
    }

    /// <summary>
    /// 入力バッファを消去
    /// </summary>
    /// <param name="inputType"></param>
    public void ClearBuffer(PlayerInput inputType) {
        int index = (int)inputType;
        _lastInputTime[index] = -1.0f;
    }

    /// <summary>
    /// ソートしたい配列を渡し、
    /// ソート済みの別配列を返す
    /// </summary>
    /// <param name="array"></param>
    /// <returns></returns>
    private InputBufferData[] SortArray(InputBufferData[] array) {
        InputBufferData[] nextArray = new InputBufferData[array.Length];

        foreach (InputBufferData data in array) {
            int index = (int)data.InputType;
            nextArray[index] = data;
        }

        return nextArray;
    }

}