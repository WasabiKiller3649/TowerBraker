using System;
using UnityEngine;

/// <summary>
/// <para>プレイヤーの移動を統括します。</para>
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    [Header("Reference")]
    [SerializeField] private Transform _cameraTransform = default;
    [SerializeField] private MainSceneInputReceiver _inputReceiver = default;

    private MoveContext _moveContext = default;
    private PlayerMovement _movement = default;
    private IMoveApply _moveApply = default;

    /// <summary>
    /// <para>移動に必要な依存関係を指定して初期化します。</para>
    /// </summary>
    /// <param name="moveContext">移動量の累積先。</param>
    /// <param name="movement">移動量の算出。</param>
    /// <param name="moveApply">移動量の適用先。</param>
    /// <returns>初期化した自身。</returns>
    /// <exception cref="ArgumentNullException">引数が null の場合。</exception>
    public PlayerController Initialize(MoveContext moveContext, PlayerMovement movement, IMoveApply moveApply)
    {
        _moveContext = moveContext ?? throw new ArgumentNullException(nameof(moveContext));
        _movement = movement ?? throw new ArgumentNullException(nameof(movement));
        _moveApply = moveApply ?? throw new ArgumentNullException(nameof(moveApply));

        return this;
    }

    private void Update()
    {
        if (_moveContext == null || _movement == null || _moveApply == null)
        {
            return;
        }

        _moveContext.AddMoveValue(_movement.GetMoveValue(Time.deltaTime));

        Vector3 moveValue = _moveContext.ConsumeMoveValue();
        _moveApply.Move(moveValue);
    }
}
