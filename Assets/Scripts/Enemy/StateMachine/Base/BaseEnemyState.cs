/// <summary>
/// 敵Stateの基底クラス
/// </summary>
public abstract class BaseEnemyState {
    protected readonly EnemyContext _context = default;
    protected readonly EnemyStateFactory _stateFactory = default;  

    public BaseEnemyState(EnemyContext context, EnemyStateFactory stateFactory) {
        _context = context;
        _stateFactory = stateFactory;
    }

    public virtual void OnEnter() { }

    /// <summary>
    /// StateMachineから呼び出す。
    /// 全Stateで共通したい処理はここに書く
    /// </summary>
    /// <param name="deltaTime"></param>
    /// <returns></returns>
    public virtual BaseEnemyState OnUpdate(float deltaTime) { 
        BaseEnemyState nextState = OnStateUpdate(deltaTime);
        _context.ApplyMove();
        return nextState;
    }

    /// <summary>
    /// Stateごとの処理をここに書く
    /// </summary>
    /// <param name="deltaTime"></param>
    /// <returns></returns>
    protected abstract BaseEnemyState OnStateUpdate(float deltaTime);

    public virtual void OnExit() { }
}