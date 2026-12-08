using System;
using UnityEngine;
using VContainer;

/// <summary>
/// <para>移動入力に応じてプレイヤーを水平面上で移動させ、進行方向へ回転させます。</para>
/// <para>入力の取得は <see cref="IPlayerMoveInput"/> に分離し、移動は <see cref="MoveValueAccumulator"/> を通じて行います。</para>
/// <para>入力のXはワールド空間のX、入力のYはワールド空間のZに対応します。</para>
/// <para>VContainerから注入する場合は <see cref="Construct"/> が呼ばれ、注入されない場合はStartでInspectorの設定から初期化します。</para>
/// <para>入力コンポーネントが破棄された場合は、移動を停止して自身を無効化します。</para>
/// </summary>
[DisallowMultipleComponent]
public sealed class OldPlayerController : MonoBehaviour
{
    #region Constants

    private const float DEFAULT_MOVE_SPEED = 5f;
    private const float DEFAULT_ROTATION_SPEED = 720f;

    #endregion

    #region Fields

    [SerializeField]
    [Tooltip("IPlayerMoveInputを実装した入力コンポーネント。未設定の場合は同じGameObjectから検索します")]
    private MonoBehaviour _moveInputSource;

    [SerializeField]
    [Min(0f)]
    [Tooltip("移動速度（ワールド単位/秒）")]
    private float _moveSpeed = DEFAULT_MOVE_SPEED;

    [SerializeField]
    [Min(0f)]
    [Tooltip("回転速度（度/秒）。0の場合は進行方向へ回転しません")]
    private float _rotationSpeed = DEFAULT_ROTATION_SPEED;

    private IPlayerMoveInput _moveInput;
    private MoveValueAccumulator _moveValueAccumulator;

    #endregion

    #region Properties

    /// <summary>
    /// <para>初期化が完了しているかどうかを取得します。</para>
    /// </summary>
    public bool IsInitialized => _moveValueAccumulator != null;

    /// <summary>
    /// <para>移動速度を取得します。</para>
    /// </summary>
    public float MoveSpeed => SanitizeNonNegative(_moveSpeed, DEFAULT_MOVE_SPEED);

    /// <summary>
    /// <para>回転速度を取得します。</para>
    /// </summary>
    public float RotationSpeed => SanitizeNonNegative(_rotationSpeed, DEFAULT_ROTATION_SPEED);

    #endregion

    #region Unity Events

    private void Start()
    {
        if (IsInitialized)
        {
            return;
        }

        IPlayerMoveInput moveInput = ResolveMoveInput();

        if (moveInput == null)
        {
            enabled = false;
            return;
        }

        Initialize(moveInput);
    }

    private void Update()
    {
        if (!IsInitialized)
        {
            return;
        }

        if (_moveInput is UnityEngine.Object moveInputObject && moveInputObject == null)
        {
            enabled = false;
            return;
        }

        float deltaTime = Time.deltaTime;

        if (deltaTime <= 0f)
        {
            return;
        }

        Vector2 moveInput = Vector2.ClampMagnitude(_moveInput.MoveInput, 1f);

        if (moveInput.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        Vector3 moveDirection = new Vector3(moveInput.x, 0f, moveInput.y);
        _moveValueAccumulator.AddMoveValue(moveDirection * (MoveSpeed * deltaTime));
        _moveValueAccumulator.ApplyMoveValue();
        RotateTowards(moveDirection, deltaTime);
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// <para>移動入力と移動先を指定して初期化します。DIや実行時の生成で使用します。</para>
    /// <para>移動先を省略した場合は自身のTransformへ適用します。</para>
    /// </summary>
    /// <param name="moveInput">移動入力。</param>
    /// <param name="moveTarget">移動量の適用先。省略した場合は自身のTransformへ適用します。</param>
    /// <exception cref="ArgumentNullException"><paramref name="moveInput"/> が null または破棄済みオブジェクトの場合、あるいは <paramref name="moveTarget"/> が破棄済みオブジェクトの場合。</exception>
    /// <exception cref="InvalidOperationException">既に初期化が完了している場合。</exception>
    public void Initialize(IPlayerMoveInput moveInput, IMoveTarget moveTarget = null)
    {
        if (moveInput == null
            || (moveInput is UnityEngine.Object moveInputObject && moveInputObject == null))
        {
            throw new ArgumentNullException(nameof(moveInput));
        }

        if (IsInitialized)
        {
            throw new InvalidOperationException("OldPlayerController は既に初期化されています。");
        }

        MoveValueAccumulator moveValueAccumulator = new MoveValueAccumulator(
            moveTarget ?? new TransformMoveTarget(transform));
        _moveInput = moveInput;
        _moveValueAccumulator = moveValueAccumulator;
    }

    /// <summary>
    /// <para>VContainerから移動入力を受け取って初期化します。</para>
    /// <para>LifetimeScopeへ <see cref="IPlayerMoveInput"/> の登録が必要です。移動先は自身のTransformを使用します。</para>
    /// </summary>
    /// <param name="moveInput">移動入力。</param>
    [Inject]
    public void Construct(IPlayerMoveInput moveInput)
    {
        Initialize(moveInput);
    }

    #endregion

    #region Private Methods

    private IPlayerMoveInput ResolveMoveInput()
    {
        if (_moveInputSource != null)
        {
            IPlayerMoveInput moveInput = _moveInputSource as IPlayerMoveInput;

            if (moveInput == null)
            {
                Debug.LogError("Move Input Source には IPlayerMoveInput を実装したコンポーネントを設定してください。", this);
            }

            return moveInput;
        }

        IPlayerMoveInput sameObjectMoveInput = GetComponent<IPlayerMoveInput>();

        if (sameObjectMoveInput == null)
        {
            Debug.LogError("IPlayerMoveInput を実装したコンポーネントが設定されていません。", this);
        }

        return sameObjectMoveInput;
    }

    private void RotateTowards(Vector3 moveDirection, float deltaTime)
    {
        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            RotationSpeed * deltaTime);
    }

    private static float SanitizeNonNegative(float value, float fallbackValue)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
        {
            return fallbackValue;
        }

        return Mathf.Max(0f, value);
    }

    #endregion
}
