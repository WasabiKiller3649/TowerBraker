using System;
using UnityEngine;

/// <summary>
/// <para>入力を押された時刻で記録し、設定した時間内だけ有効として扱います。</para>
/// <para>時刻はポーズ中も進む <see cref="Time.unscaledTime"/> を使います。</para>
/// </summary>
public sealed class InputBuffer
{
    // 設定が無い入力は負の値で表し、有効な入力として扱わない。
    private const float UNCONFIGURED_BUFFER_TIME = -1.0f;

    private readonly float[] _bufferTimes;
    private readonly float[] _lastInputTimes;

    /// <summary>
    /// <para>入力ごとのバッファ時間を指定して初期化します。</para>
    /// </summary>
    /// <param name="inputBufferDatas">入力ごとのバッファ時間。並び順は問いません。</param>
    /// <exception cref="ArgumentNullException"><paramref name="inputBufferDatas"/> が null の場合。</exception>
    public InputBuffer(InputBufferData[] inputBufferDatas)
    {
        if (inputBufferDatas == null)
        {
            throw new ArgumentNullException(nameof(inputBufferDatas));
        }

        int inputCount = Enum.GetValues(typeof(PlayerInput)).Length;
        _bufferTimes = new float[inputCount];
        _lastInputTimes = new float[inputCount];

        for (int i = 0; i < inputCount; i++)
        {
            _bufferTimes[i] = UNCONFIGURED_BUFFER_TIME;
            _lastInputTimes[i] = float.NegativeInfinity;
        }

        foreach (InputBufferData inputBufferData in inputBufferDatas)
        {
            if (inputBufferData == null)
            {
                continue;
            }

            int index = (int)inputBufferData.InputType;

            if (index < 0 || index >= inputCount)
            {
                continue;
            }

            float bufferTime = inputBufferData.BufferTime;
            _bufferTimes[index] = float.IsNaN(bufferTime) || float.IsInfinity(bufferTime)
                || bufferTime < 0.0f
                ? 0.0f
                : bufferTime;
        }
    }

    /// <summary>
    /// <para>入力が押されたことを記録します。</para>
    /// </summary>
    /// <param name="input">押された入力。</param>
    public void AddInput(PlayerInput input)
    {
        if (TryGetIndex(input, out int index))
        {
            _lastInputTimes[index] = Time.unscaledTime;
        }
    }

    /// <summary>
    /// <para>入力がバッファ時間内にあるかどうかを取得します。</para>
    /// </summary>
    /// <param name="input">確認する入力。</param>
    /// <returns>設定があり、押されてからバッファ時間内の場合は true。</returns>
    public bool CanUseInput(PlayerInput input)
    {
        if (!TryGetIndex(input, out int index) || _bufferTimes[index] < 0.0f)
        {
            return false;
        }

        return Time.unscaledTime - _lastInputTimes[index] <= _bufferTimes[index];
    }

    /// <summary>
    /// <para>指定した入力の記録を消し、同じ入力を再び使えないようにします。</para>
    /// </summary>
    /// <param name="input">消す入力。</param>
    public void ClearInput(PlayerInput input)
    {
        if (TryGetIndex(input, out int index))
        {
            _lastInputTimes[index] = float.NegativeInfinity;
        }
    }

    /// <summary>
    /// <para>指定した入力の記録を消します。<see cref="ClearInput"/> と同じです。</para>
    /// </summary>
    /// <param name="input">消す入力。</param>
    public void ClearBuffer(PlayerInput input)
    {
        ClearInput(input);
    }

    /// <summary>
    /// <para>すべての入力の記録を消します。</para>
    /// </summary>
    public void ClearAllBuffer()
    {
        ClearBuffer();
    }

    /// <summary>
    /// <para>すべての入力の記録を消します。</para>
    /// </summary>
    public void ClearBuffer()
    {
        for (int i = 0; i < _lastInputTimes.Length; i++)
        {
            _lastInputTimes[i] = float.NegativeInfinity;
        }
    }

    /// <summary>
    /// <para>入力に対応する配列の添字を取得します。</para>
    /// </summary>
    /// <param name="input">対象の入力。</param>
    /// <param name="index">対応する添字。範囲外の場合は -1。</param>
    /// <returns>添字が範囲内の場合は true。</returns>
    private bool TryGetIndex(PlayerInput input, out int index)
    {
        index = (int)input;

        return index >= 0 && index < _bufferTimes.Length;
    }
}
