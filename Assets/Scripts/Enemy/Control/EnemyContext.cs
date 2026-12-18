using UnityEngine;
using VContainer;

public class EnemyContext {
    private readonly EnemyAttackData[] _attackDatas = default;
    private readonly MoveContext _moveContext = default;
    private readonly EnemyCombat _combat = default;
    private readonly Transform _enemyTransform = default;
    private readonly Transform _playerTransform = default;
    private readonly IMoveApply _moveApply = default;
    private readonly IMoveApplySetting _moveApplySetting = default;

    private EnemyAttackData _currentAttackData = default;

    public EnemyAttackData CurrentAttackData => _currentAttackData;

    public EnemyContext(MoveContext moveContext, EnemyCombat combat,
        [Key("EnemyTransform")]Transform enemyTransform, 
        [Key("PlayerTransform")]Transform playerTransform,
        EnemyAttackData[] attackDatas,
        IMoveApply moveApply,
        IMoveApplySetting moveApplySetting) {
        _combat = combat;
        _moveContext = moveContext;
        _moveApply = moveApply;
        _moveApplySetting = moveApplySetting;
        _attackDatas = attackDatas;
        _enemyTransform = enemyTransform;
        _playerTransform = playerTransform;
    }

    public void AddMoveValue(Vector3 value) {
        _moveContext.AddMoveValue(value);
    }

    public void Attack(EnemyAttackData attackData) {
        _combat.Attack(attackData);
    }

    /// <summary>
    /// Playerとの距離を測り、攻撃可能かどうかを確認し、
    /// 攻撃可能ならCurrentAttackをセットした後、Trueを返す
    /// 不可ならFalseを返す
    /// </summary>
    /// <returns></returns>
    public bool CanStartAttack() {
        float distance = Utility.HorizontalDistance(_enemyTransform.position, _playerTransform.position);

        if(!TrySelectAttack(out EnemyAttackData attackData)) {
            return false;
        }

        if(!attackData.IsInRange(distance)) {
            return false;
        }

        _currentAttackData = attackData;

        return true;
    }

    public void ApplyMove() {
        Vector3 value = _moveContext.ConsumeMoveValue();
        Vector3 nockbackTarget = _moveContext.ConsumeNockbackValue();
        Vector3 nockback = Vector3.Lerp(Vector3.zero, nockbackTarget, _moveApplySetting.MovePolate) * Time.deltaTime;

        _moveContext.AddNockbackValue(nockbackTarget - nockback);
        value += nockback;

        _moveApply.Move(value);
    }

    /// <summary>
    /// 攻撃データを選ぶ
    /// </summary>
    /// <param name="result"></param>
    /// <returns></returns>
    private bool TrySelectAttack(out EnemyAttackData result) {
        result = null;

        //_attacksに何も入ってなかったらfalseを返す
        if (_attackDatas.Length == 0) {
            return false;
        }

        //_attacksが一つしか無かったら一つ目を返す
        if (_attackDatas.Length == 1) {
            result = _attackDatas[0];
            return true;
        }

        //_attacksの重みに応じたAttackDataを返す
        float total = 0.0f;
        for (int i = 0; i < _attackDatas.Length; i++) {
            if (_attackDatas[i] == null) continue;

            total += _attackDatas[i].Weight;
        }

        float randomJudge = Random.Range(0.0f, total);
        for (int i = 0; i < _attackDatas.Length; i++) {
            if (_attackDatas[i] == null) continue;

            randomJudge -= _attackDatas[i].Weight;

            if (randomJudge <= 0.0f) {
                result = _attackDatas[i];
                return true;
            }
        }

        return false;
    }
}