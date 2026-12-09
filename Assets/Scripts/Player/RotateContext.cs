using UnityEngine;

/// <summary>
/// <para>回転を累積し、消費時に取り出せるようにします。</para>
/// </summary>
public sealed class RotateContext
{
    private Quaternion _rotation = Quaternion.identity;

    /// <summary>
    /// <para>回転を累積します。</para>
    /// </summary>
    /// <param name="rotate">合成する回転。</param>
    public void AddRotation(Quaternion rotate)
    {
        _rotation *= rotate;
    }

    /// <summary>
    /// <para>累積した回転を取り出し、累積を無回転に戻します。</para>
    /// </summary>
    /// <returns>累積していた回転。</returns>
    public Quaternion ConsumeRotation()
    {
        Quaternion rotation = _rotation;
        _rotation = Quaternion.identity;

        return rotation;
    }
}
