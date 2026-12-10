using UnityEngine;

public class GuardDecision
{
    private Transform _transform = default;
    private float _guardDot = 0.7f;
    private bool _isGuard = false;
    private float _guardElapsedTime = 0.0f;
    private float _justGuardTime = 0.0f;

    public float GuardElapsedTime
    {
        get { return _guardElapsedTime; }
        set { _guardElapsedTime = value; }
    }


    public GuardDecision(Transform userTransform, float guardDot, float justGuardTime)
    {
        _transform = userTransform;
        _guardDot = guardDot;
        _justGuardTime = justGuardTime;
    }

    public void StartGuard()
    {
        _isGuard = true;
        _guardElapsedTime = 0.0f;
    }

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

        if(hitDot >= _guardDot)
        {
            return true;
        }
        else
        {
            return false;
        }
    }

    public bool IsJustGuard()
    {
        return _isGuard && _guardElapsedTime <= _justGuardTime;
    }

    public void EndGuard()
    {
        _isGuard = false;
    }
}