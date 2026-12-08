using System;
using UnityEngine;

/// <summary>
/// <para><see cref="Transform"/> と <see cref="IDamageable"/> を攻撃対象として扱います。</para>
/// </summary>
public sealed class TransformAttackTarget : IAttackTarget
{
    #region Fields

    private readonly Transform _transform;
    private readonly IDamageable _damageable;

    #endregion

    #region Properties

    /// <summary>
    /// <para>対象の Transform を取得します。</para>
    /// </summary>
    public Transform TargetTransform => _transform;

    /// <summary>
    /// <para>ダメージ受付先を取得します。</para>
    /// </summary>
    public IDamageable Damageable => _damageable;

    /// <summary>
    /// <para>対象のワールド座標を取得します。</para>
    /// </summary>
    /// </summary>
    /// <exception cref="InvalidOperationException">Transform が破棄されている場合。</exception>
    public Vector3 Position
    {
        get
        {
            if (_transform == null)
            {
                throw new InvalidOperationException("攻撃対象の Transform が破棄されています。");
            }

            return _transform.position;
        }
    }

    /// <summary>
    /// <para>対象が存在し、生存しているかどうかを取得します。</para>
    /// </summary>
    public bool IsAlive
    {
        get
        {
            if (_transform == null)
            {
                return false;
            }

            if (_damageable is UnityEngine.Object damageableObject && damageableObject == null)
            {
                return false;
            }

            return _damageable.IsAlive;
        }
    }

    #endregion

    #region Constructor

    /// <summary>
    /// <para>攻撃対象の Transform とダメージ受付先を指定して初期化します。</para>
    /// </summary>
    /// <param name="transform">攻撃対象の Transform。</param>
    /// <param name="damageable">ダメージ受付先。</param>
    /// <exception cref="ArgumentNullException">引数のいずれかが null の場合。</exception>
    public TransformAttackTarget(Transform transform, IDamageable damageable)
    {
        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
        _damageable = damageable ?? throw new ArgumentNullException(nameof(damageable));
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>対象が生存している場合にダメージを与えます。</para>
    /// </summary>
    /// <param name="damage">与えるダメージ量。0以上である必要があります。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="damage"/> が負の場合。</exception>
    public void TakeDamage(int damage)
    {
        if (damage < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damage), "ダメージ量は0以上である必要があります。");
        }

        if (!IsAlive)
        {
            return;
        }

        _damageable.TakeDamage(damage);
    }

    #endregion
}
