using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>プレイヤー内で共通して扱う入力、Transform、攻撃、移動・回転の適用を保持します。</para>
/// </summary>
public sealed class PlayerContext
{
    private readonly PlayerInputProvider _inputProvider;
    private readonly Transform _transform;
    private readonly PlayerCombat _combat;
    private readonly MoveContext _moveContext;
    private readonly RotateContext _rotateContext;
    private readonly IMoveApply _moveApply;
    private readonly IRotateApply _rotateApply;

    private PlayerAttack _currentAttackCombo = PlayerAttack.Attack1;

    /// <summary>
    /// <para>状態が共通で参照する依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="inputProvider">バッファ済み入力の取得。</param>
    /// <param name="transform">プレイヤーのTransform。</param>
    /// <param name="combat">攻撃処理。</param>
    /// <param name="rotateContext">回転の累積先。</param>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <param name="rotateApply">回転の適用先。</param>
    /// <exception cref="ArgumentNullException">引数が null の場合、または破棄済みオブジェクトの場合。</exception>
    public PlayerContext(PlayerInputProvider inputProvider,
        [Key(PlayerKey.PlayerTransform)] Transform transform,
        PlayerCombat combat, RotateContext rotateContext,
        MoveContext moveContext,
        IMoveApply moveApply, IRotateApply rotateApply)
    {
        _inputProvider = inputProvider ?? throw new ArgumentNullException(nameof(inputProvider));

        if (transform == null)
        {
            throw new ArgumentNullException(nameof(transform));
        }

        _transform = transform;
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        _rotateContext = rotateContext ?? throw new ArgumentNullException(nameof(rotateContext));
        _moveContext = moveContext ?? throw new ArgumentNullException(nameof(moveContext));
        _moveApply = moveApply ?? throw new ArgumentNullException(nameof(moveApply));
        _rotateApply = rotateApply ?? throw new ArgumentNullException(nameof(rotateApply));
    }

    /// <summary>
    /// <para>バッファ内に攻撃入力があるかどうかを取得します。</para>
    /// </summary>
    public bool ShouldAttack => _inputProvider.ExistsAttackInput();

    /// <summary>
    /// <para>バッファ内の移動入力を取得します。無い場合は零ベクトルです。</para>
    /// </summary>
    public Vector2 MoveInput => _inputProvider.ExistsMoveInput(out Vector2 moveInput)
        ? moveInput
        : Vector2.zero;

    /// <summary>
    /// <para>移動入力がしきい値を超えているかどうかを取得します。</para>
    /// </summary>
    public bool ShouldMove => MoveInput.sqrMagnitude > PlayerConstants.MOVE_INPUT_THRESHOLD;

    /// <summary>
    /// <para>バッファ内に回避入力があるかどうかを取得します。</para>
    /// </summary>
    public bool ShouldDodge => _inputProvider.ExistsDodgeInput();

    /// <summary>
    /// <para>プレイヤーの現在の回転を取得します。</para>
    /// </summary>
    public Quaternion Rotation => _transform.rotation;

    /// <summary>
    /// <para>プレイヤーの前方を取得します。</para>
    /// </summary>
    public Vector3 Forward => _transform.forward;

    /// <summary>
    /// <para>現在のコンボ段階を取得します。</para>
    /// </summary>
    public PlayerAttack CurrentAttack => _currentAttackCombo;

    /// <summary>
    /// <para>現在のコンボ段階で攻撃します。</para>
    /// </summary>
    public void Attack()
    {
        // 同じ攻撃入力がバッファ内に残って再攻撃しないよう、先に消費する。
        _inputProvider.ConsumeAttackInput();
        _combat.Attack(_currentAttackCombo);
    }

    /// <summary>
    /// <para>指定したコンボ段階で攻撃します。攻撃入力の消費は呼び出し側で行います。</para>
    /// </summary>
    /// <param name="attackType">発生させる攻撃のコンボ段階。</param>
    public void Attack(PlayerAttack attackType)
    {
        _combat.Attack(attackType);
    }

    /// <summary>
    /// <para>攻撃コンボを次の段階に進めます。</para>
    /// </summary>
    public void SetNextAttack()
    {
        _currentAttackCombo = _combat.GetNextAttack(_currentAttackCombo);
    }

    /// <summary>
    /// <para>コンボ段階を最初の段階に戻します。</para>
    /// </summary>
    public void ResetAttackType()
    {
        _currentAttackCombo = PlayerAttack.Attack1;
    }

    /// <summary>
    /// <para>コントローラーの入力を読み取ります。</para>
    /// </summary>
    public void ReadInput()
    {
        _inputProvider.UpdateInput();
    }

    /// <summary>
    /// <para>蓄積された回転と移動量を消費し、適用します。</para>
    /// </summary>
    public void ApplyMovement()
    {
        Quaternion rotation = _rotateContext.ConsumeRotation();
        Vector3 moveValue = _moveContext.ConsumeMoveValue();

        _moveApply.Move(moveValue);
        _rotateApply.ApplyRotation(rotation);
    }

    /// <summary>
    /// <para>回避方向を取得します。移動入力が無い場合はプレイヤーの前方です。</para>
    /// </summary>
    /// <returns>回避方向。</returns>
    public Vector3 GetDodgeDirection()
    {
        if (!_inputProvider.TryGetDodgeDirection(out Vector3 dodgeDirection))
        {
            dodgeDirection = _transform.forward;
        }

        return dodgeDirection;
    }

    /// <summary>
    /// <para>攻撃の重複ヒット防止を解除します。</para>
    /// </summary>
    public void ClearOverHitGuard()
    {
        _combat.ClearOverHitGuard();
    }
}
