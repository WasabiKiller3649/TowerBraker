using System.Collections.Generic;

public class OverHitGuard
{
    private HashSet<IOverHitGuard> _hitList = default;

    public OverHitGuard()
    {
        _hitList = new HashSet<IOverHitGuard>();
    }

    public bool TryRegister(IOverHitGuard hitGuard)
    {
        bool isContainer = _hitList.Contains(hitGuard);

        if(isContainer)
        {
            return false;
        }
        else
        {
            _hitList.Add(hitGuard);
            return true;
        }
    }

    public void Clear()
    {
        _hitList.Clear();
    }
}