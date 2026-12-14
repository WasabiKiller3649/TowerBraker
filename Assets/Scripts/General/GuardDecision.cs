using UnityEngine;

public class GuardDecision
{
    private readonly Transform _transform = default;
    private readonly IGuardParams _params = default;
    private bool _isGuard = false;
    private float _guardElapsedTime = 0.0f;

    public float GuardElapsedTime
    {
        get { return _guardElapsedTime; }
        set { _guardElapsedTime = value; }
    }

    public GuardDecision(Transform userTransform, IGuardParams guardParams)
    {
        _transform = userTransform;
        _params = guardParams;
    }

    /// <summary>
    /// ガード判定を有効かする
    /// </summary>
    public void StartGuard()
    {
        _isGuard = true;
        _guardElapsedTime = 0.0f;
    }

    /// <summary>
    /// ガードできたかを判定する
    /// </summary>
    /// <param name="hitOrigin"></param>
    /// <returns></returns>
    public bool IsBrocked(Vector3 hitOrigin)
    {
        if(!_isGuard)
        {
            return false;
        }

        Vector3 direction = hitOrigin - _transform.position;
        direction.y = 0;
        direction.Normalize();

        float hitDot = Vector3.Dot(direction, _transform.forward);

        if(hitDot >= _params.GuardDot)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    /// <summary>
    /// ジャストガードかどうかを判定する
    /// </summary>
    /// <returns></returns>
    public bool IsJustGuard()
    {
        return _isGuard && _guardElapsedTime <= _params.JustGuardTime;
    }

    /// <summary>
    /// ガード判定を終了する
    /// </summary>
    public void EndGuard()
    {
        _isGuard = false;
    }
}