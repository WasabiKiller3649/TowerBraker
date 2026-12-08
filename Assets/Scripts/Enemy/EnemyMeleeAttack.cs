using System;
using UnityEngine;

/// <summary>
/// <para>攻撃間隔を守りながら、対象へ近接ダメージを与えます。</para>
/// </summary>
public sealed class EnemyMeleeAttack : IEnemyAttack
{
    #region Fields

    private readonly IEnemyAttackSettings _settings;
    private float _remainingCooldown;

    #endregion

    #region Constructor

    /// <summary>
    /// <para>攻撃パラメーターを指定して初期化します。</para>
    /// </summary>
    /// <param name="settings">攻撃パラメーター。</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> が null または破棄済みオブジェクトの場合。</exception>
    public EnemyMeleeAttack(IEnemyAttackSettings settings)
    {
        if (settings == null
            || (settings is UnityEngine.Object settingsObject && settingsObject == null))
        {
            throw new ArgumentNullException(nameof(settings));
        }

        _settings = settings;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>攻撃までの待ち時間を進めます。</para>
    /// </summary>
    /// <param name="deltaTime">前回更新からの経過時間（秒）。有限な0以上の値である必要があります。</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="deltaTime"/> が負、NaN、または無限大の場合。</exception>
    public void UpdateCooldown(float deltaTime)
    {
        if (deltaTime < 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime))
        {
            throw new ArgumentOutOfRangeException(nameof(deltaTime), "経過時間は有限な0以上の値である必要があります。");
        }

        _remainingCooldown = Mathf.Max(0f, _remainingCooldown - deltaTime);
    }

    /// <summary>
    /// <para>待ち時間が終わっていれば対象へダメージを与えます。</para>
    /// </summary>
    /// <param name="target">攻撃対象。</param>
    /// <returns>攻撃を実行した場合は true、それ以外は false。</returns>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> が null の場合。</exception>
    public bool TryAttack(IAttackTarget target)
    {
        if (target == null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        if (_remainingCooldown > 0f || !target.IsAlive)
        {
            return false;
        }

        ValidateSettings();
        _remainingCooldown = _settings.AttackInterval;
        target.TakeDamage(_settings.AttackDamage);
        return true;
    }

    /// <summary>
    /// <para>攻撃までの待ち時間を初期化します。</para>
    /// </summary>
    public void ResetCooldown()
    {
        _remainingCooldown = 0f;
    }

    #endregion

    #region Private Methods

    private void ValidateSettings()
    {
        bool isDamageValid = _settings.AttackDamage >= 0;
        bool isIntervalValid = _settings.AttackInterval >= 0f
            && !float.IsNaN(_settings.AttackInterval)
            && !float.IsInfinity(_settings.AttackInterval);

        if (!isDamageValid || !isIntervalValid)
        {
            throw new InvalidOperationException("攻撃パラメーターが不正です。");
        }
    }

    #endregion
}
