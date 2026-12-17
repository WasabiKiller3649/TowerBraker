using UnityEngine;

public class TargetFinder
{
    private readonly Transform _userTransform = default;
    private readonly Transform _target = default;

    public TargetFinder(Transform user)
    {
        _userTransform = user;
    }

    public bool IsInRange(float findRange)
    {
        float distance = Vector3.Distance(_target.position, _userTransform.position);

        if (distance <= findRange)
        {
            return true;
        }

        return false;
    }
}