using System;
using SimpleMan.VisualRaycast;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>攻撃判定をCastするクラスです。</para>
/// </summary>
public sealed class PlayerAttackCaster : MonoBehaviour
{
    private PlayerAttackDataFactory _attackDataFactory;
    private LayerMask _targetLayer;

    /// <summary>
    /// <para>VContainer用の初期化メソッドです。</para>
    /// </summary>
    /// <param name="attackDataFactory">コンボ段階ごとの攻撃データの取得元。</param>
    /// <param name="layerMasksSettings">レイヤーマスクの設定。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    [Inject]
    public void Construct(PlayerAttackDataFactory attackDataFactory, LayerMasksSettings layerMasksSettings)
    {
        _attackDataFactory = attackDataFactory
            ?? throw new ArgumentNullException(nameof(attackDataFactory));

        if (layerMasksSettings == null)
        {
            throw new ArgumentNullException(nameof(layerMasksSettings));
        }

        _targetLayer = layerMasksSettings.PlayerAttackTargetLayer;
    }

    /// <summary>
    /// <para>コンボ段階に応じた形で判定をCastし、取得結果を返します。</para>
    /// </summary>
    /// <param name="attackType">コンボ段階。</param>
    /// <param name="castOrigin">判定の開始位置。</param>
    /// <returns>Cast結果。未初期化、または攻撃データが無い場合は空の結果です。</returns>
    public CastResult GetCastResult(PlayerAttack attackType, out Vector3 castOrigin)
    {
        castOrigin = transform.position;

        if (_attackDataFactory == null)
        {
            Debug.LogError("PlayerAttackCasterが初期化されていません。", this);
            return new CastResult();
        }

        if (!TryGetShape(attackType, out PlayerAttackCastShape shape))
        {
            return new CastResult();
        }

        return this.SphereCast(true, transform.position, transform.forward, shape.Radius, shape.Range, _targetLayer);
    }

    /// <summary>
    /// <para>コンボ段階に応じた判定の形を取得します。</para>
    /// </summary>
    /// <param name="attackType">コンボ段階。</param>
    /// <param name="shape">判定の形。攻撃データが無い場合は既定値です。</param>
    /// <returns>取得できた場合は true。</returns>
    private bool TryGetShape(PlayerAttack attackType, out PlayerAttackCastShape shape)
    {
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(attackType);

        if (attackData == null)
        {
            shape = default;
            return false;
        }

        shape = new PlayerAttackCastShape
        {
            Radius = attackData.AttackCastRadius,
            Range = attackData.AttackCastDistance,
        };

        return true;
    }
}
