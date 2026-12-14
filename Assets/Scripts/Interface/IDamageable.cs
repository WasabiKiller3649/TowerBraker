using UnityEngine;

public interface IDamageable {
    /// <summary>
    /// ダメージが正常に入ったらTrue
    /// ガード、回避などでダメージが入らなかったらFalse
    /// </summary>
    /// <param name="damage"></param>
    /// <param name="hitOrigin"></param>
    /// <returns></returns>
    AttackHitResult TakeDamage(float damage, Vector3 hitOrigin);
}