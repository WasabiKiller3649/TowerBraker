using UnityEngine;

public class Flincher
{
    private IFlinchAnimation _flinchAnimation = default;
    private Transform _user = default;

    public Flincher(IFlinchAnimation flinchAnimation, Transform user)
    {
        _flinchAnimation = flinchAnimation;
        _user = user;
    }

    public void Flinch(Vector3 hitPosition)
    {
        Vector3 hitDirection = hitPosition - _user.position;

        //•ûŒü‚ð”»’f
        HitDirection directionType = GetHitDirection(hitDirection);

        _flinchAnimation.PlayFlinchAnimation(directionType);
    }

    private HitDirection GetHitDirection(Vector3 direction)
    {
        float forwardDot = Vector3.Dot(direction, _user.forward);
        float rightDot = Vector3.Dot(direction, _user.right);

        if (forwardDot > 0)//‘O•ûŒü‚É‚¢‚é‚Æ‚«
        {
            if (forwardDot >= 0.5f)
            {
                return HitDirection.Back;
            }
            else if (rightDot >= 0.5f)
            {
                return HitDirection.Right;
            }
            else
            {
                return HitDirection.Left;
            }
        }
        else
        {
            if (forwardDot <= 0.5f)
            {
                return HitDirection.Forward;
            }
            else if (rightDot >= 0.5f)
            {
                return HitDirection.Right;
            }
            else
            {
                return HitDirection.Left;
            }
        }
    }
}