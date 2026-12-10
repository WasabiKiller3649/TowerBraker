using UnityEngine;
using SimpleMan.VisualRaycast;
using System.Collections.Generic;
using R3;

public class PlayerCombat
{
    public Observable<PlayerAttack> OnAttacked => _onAttacked;
    public bool IsAttacked => _isAttacked;  

    private bool _isAttacked = false;
    private float _elapsedTime = 0.0f;
    private float _activeAttackCoolTime = 0.0f;

    private readonly Component _user = default;
    private PlayerAttack _currentAttackCombo = PlayerAttack.Attack1;
    private readonly PlayerAttackDataFactory _attackDataFactory = default;
    private readonly CompositeDisposable _disposables = default;
    private readonly Subject<PlayerAttack> _onAttacked = default;

    public PlayerCombat(Component user, PlayerAttackDataFactory attackDataFactory) {
        _user = user;
        _attackDataFactory = attackDataFactory;

        _disposables = new CompositeDisposable();

        _onAttacked = new Subject<PlayerAttack>().AddTo(_disposables);
    }

    /// <summary>
    /// Performs an attack using the current combo and damages detected targets.
    /// </summary>
    /// <remarks>Advances the attack combo after processing the attack.</remarks>
    /// <param name="castOrigin">The origin point of the attack cast.</param>
    /// <param name="castDirection">The direction in which to cast the attack.</param>
    /// <returns>The result of the attack hit check.</returns>
    public AttackHitResult Attack(Vector3 castOrigin, Vector3 castDirection)
    {
        //攻撃種（コンボ）によって変わる当たり判定をCastする
        //Cast時に、IDamageableを配列で取得する

        // Note : 必要な情報
        /*/
         * 攻撃する方向
         * 攻撃するサイズ（BoxCastならVector3、Sphereなら半径Float）
         * CastするLayer
         */
        List<IDamageable> targets = new List<IDamageable>();
        PlayerAttackData attackData = _attackDataFactory.GetAttackData(_currentAttackCombo);
        _activeAttackCoolTime = attackData.AttackCoolTime;
        _elapsedTime = 0.0f;

        CastResult castResult = _user.SphereCast(true, castOrigin, castDirection, 
            attackData.AttackCastRadius, attackData.AttackCastDistance);
        foreach (RaycastHit raycastHit in castResult.Hits)
        {
            if (raycastHit.collider.TryGetComponent(out IDamageable damageable))
            {
                // 取得したDamageableをターゲットにする
                targets.Add(damageable);
            }
        }

        foreach (IDamageable target in targets)
        {
            target.TakeDamage(attackData.AttackDamage, castOrigin);
        }

        _onAttacked.OnNext(_currentAttackCombo);
        _isAttacked = true;

        _currentAttackCombo = GetNextAttack(_currentAttackCombo);

        return AttackHitResult.None;
    }

    public void UpdateElapsedTime(float deltaTime) {
        _elapsedTime += deltaTime;

        if (_elapsedTime >= _activeAttackCoolTime) {
            _isAttacked = false;
            _elapsedTime = 0.0f;
        }
    }

    /// <summary>
    /// currentAttackの次のコンボを返す
    /// </summary>
    /// <param name="currentAttack"></param>
    /// <returns></returns>
    private PlayerAttack GetNextAttack(PlayerAttack currentAttack) {
        switch (currentAttack) {
            case PlayerAttack.Attack1:
                return PlayerAttack.Attack2;
            case PlayerAttack.Attack2:
                return PlayerAttack.Attack3;
            case PlayerAttack.Attack3:
                return PlayerAttack.Attack1;
            default:
                return PlayerAttack.Attack1;
        }
    }
}