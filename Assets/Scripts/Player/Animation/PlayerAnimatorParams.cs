using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// <para>シーンに依存しないアニメーションのパラメーターを保持します。</para>
/// </summary>
[CreateAssetMenu(fileName = "AnimatorParams", menuName = "Game/PlayerAnimatorParams")]
public sealed class PlayerAnimatorParams : ScriptableObject
{
    [SerializeField] private string _forwardSpeedName = string.Empty;
    [SerializeField] private string _horizontalSpeedZName = string.Empty;

    [SerializeField]
    [Range(0.0f, 1.0f)]
    private float _damping;

    [Header("Attack")]
    [SerializeField] private string _attackTriggerName = string.Empty;
    [SerializeField] [FormerlySerializedAs("_aniamtorAttackTypeName")] private string _animatorAttackTypeName = string.Empty;
    [SerializeField] private AttackTypePair[] _attackTypeParams = Array.Empty<AttackTypePair>();

    /// <summary>
    /// <para>コンボ段階とAnimatorの攻撃種別パラメーター値の対応を保持します。</para>
    /// </summary>
    [Serializable]
    public struct AttackTypePair
    {
        [SerializeField] [FormerlySerializedAs("AttackType")] private PlayerAttack _attackType;
        [SerializeField] [FormerlySerializedAs("ParameterNum")] private int _parameterNum;

        /// <summary>
        /// <para>対応するコンボ段階を取得します。</para>
        /// </summary>
        public PlayerAttack AttackType => _attackType;

        /// <summary>
        /// <para>Animatorへ設定する攻撃種別パラメーター値を取得します。</para>
        /// </summary>
        public int ParameterNum => _parameterNum;
    }

    /// <summary>
    /// <para>左右方向の速度パラメーター名を取得します。</para>
    /// </summary>
    public string HorizontalXName => _forwardSpeedName ?? string.Empty;

    /// <summary>
    /// <para>前後方向の速度パラメーター名を取得します。</para>
    /// </summary>
    public string HorizontalZName => _horizontalSpeedZName ?? string.Empty;

    /// <summary>
    /// <para>パラメーターの補間係数を取得します。0から1の範囲に補正します。</para>
    /// </summary>
    public float Damping => Mathf.Clamp01(float.IsNaN(_damping) || float.IsInfinity(_damping) ? 0.0f : _damping);

    /// <summary>
    /// <para>攻撃トリガーのパラメーター名を取得します。</para>
    /// </summary>
    public string AttackTriggerName => _attackTriggerName ?? string.Empty;

    /// <summary>
    /// <para>攻撃種別のパラメーター名を取得します。</para>
    /// </summary>
    public string AnimatorAttackTypeName => _animatorAttackTypeName ?? string.Empty;

    /// <summary>
    /// <para>コンボ段階に対応するAnimatorの攻撃種別パラメーター値を探します。</para>
    /// </summary>
    /// <param name="attackType">コンボ段階。</param>
    /// <param name="parameterNum">対応するパラメーター値。見つからない場合は0。</param>
    /// <returns>見つかった場合は true。</returns>
    public bool TryGetAnimatorAttackType(PlayerAttack attackType, out int parameterNum)
    {
        if (_attackTypeParams != null)
        {
            foreach (AttackTypePair attackTypePair in _attackTypeParams)
            {
                if (attackTypePair.AttackType == attackType)
                {
                    parameterNum = attackTypePair.ParameterNum;
                    return true;
                }
            }
        }

        parameterNum = 0;
        return false;
    }
}
