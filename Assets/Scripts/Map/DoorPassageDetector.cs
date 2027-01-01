using R3;
using UnityEngine;

/// <summary>
/// 境界面方式でPlayerのドア通過を検知する。
/// このオブジェクトの位置を開口部の中心、forwardを内向きとする。
/// </summary>
public sealed class DoorPassageDetector : MonoBehaviour
{
    private const float DEFAULT_WIDTH = 5f;
    private const float DEFAULT_HEIGHT = 4.2f;
    private const float DEFAULT_HYSTERESIS = 0.1f;
    private const float HALF = 0.5f;
    private const float GIZMO_DIRECTION_LENGTH = 1f;

    [SerializeField] private Transform _player;

    [SerializeField] private int _floorNumber = 1;
    [SerializeField, Min(0f)] private float _width = DEFAULT_WIDTH;
    [SerializeField, Min(0f)] private float _height = DEFAULT_HEIGHT;
    [SerializeField, Min(0f)] private float _hysteresis = DEFAULT_HYSTERESIS;

    private readonly Subject<DoorPassageEvent> _onPassed = new Subject<DoorPassageEvent>();

    private Vector3 _previousPosition;
    private bool _hasPlayerSide;
    private bool _isPlayerInside;
    private bool _hasCrossedOpening;

    /// <summary>Playerがドアを通過したときの通知。</summary>
    public Observable<DoorPassageEvent> OnPassed => _onPassed;

    /// <summary>Playerの側が判定済みかどうか。</summary>
    public bool HasPlayerSide => _hasPlayerSide;

    /// <summary>
    /// Playerが内側にいるかどうか。HasPlayerSideがfalseの場合はfalse。
    /// 開口部の外を回り込んだ場合も、境界面のどちら側かを表す。
    /// </summary>
    public bool IsPlayerInside => _hasPlayerSide && _isPlayerInside;

    /// <summary>
    /// 有効化時に前位置と状態を初期化する。
    /// </summary>
    private void OnEnable()
    {
        ResetPreviousPosition();
    }

    /// <summary>
    /// 前フレームからの移動をもとに通過を判定する。
    /// </summary>
    private void Update()
    {
        if (!CanDetect())
        {
            // 再アクティブ化した際に、古い位置との比較を防ぐ
            _hasPlayerSide = false;
            return;
        }

        if (!_hasPlayerSide)
        {
            ResetPreviousPosition();
            return;
        }

        Vector3 currentPosition = _player.position;
        float previousDistance = CalculateSignedDistance(_previousPosition);
        float currentDistance = CalculateSignedDistance(currentPosition);

        RecordCrossing(currentPosition, previousDistance, currentDistance);
        _previousPosition = currentPosition;
        UpdateSide(currentDistance);
    }

    /// <summary>
    /// 購読先を破棄する。
    /// </summary>
    private void OnDestroy()
    {
        _onPassed.Dispose();
    }

    /// <summary>
    /// 判定対象のPlayerを設定し、状態を初期化する。
    /// </summary>
    /// <param name="player">PlayerのTransform。nullの場合は判定しない。</param>
    public void SetPlayer(Transform player)
    {
        _player = player;
        ResetPreviousPosition();
    }

    /// <summary>
    /// 前位置を現在位置へリセットする。Playerをワープさせた直後に呼ぶ。
    /// </summary>
    public void ResetPreviousPosition()
    {
        _hasCrossedOpening = false;
        _hasPlayerSide = CanDetect();

        if (!_hasPlayerSide)
        {
            return;
        }

        _previousPosition = _player.position;
        _isPlayerInside = CalculateSignedDistance(_previousPosition) >= 0f;
    }

    /// <summary>
    /// 判定可能な状態かを調べる。
    /// </summary>
    /// <returns>Playerが設定済みかつアクティブならtrue。</returns>
    private bool CanDetect()
    {
        return _player != null && _player.gameObject.activeInHierarchy;
    }

    /// <summary>
    /// 境界面からの符号付き距離を計算する。
    /// </summary>
    /// <param name="position">ワールド座標。</param>
    /// <returns>正なら内側、負なら外側の距離。</returns>
    private float CalculateSignedDistance(Vector3 position)
    {
        return Vector3.Dot(position - transform.position, transform.forward);
    }

    /// <summary>
    /// 境界面を横切った場合に、交点が開口部内だったかを記録する。
    /// </summary>
    /// <param name="currentPosition">現在位置。</param>
    /// <param name="previousDistance">前位置の符号付き距離。</param>
    /// <param name="currentDistance">現在位置の符号付き距離。</param>
    private void RecordCrossing(Vector3 currentPosition, float previousDistance, float currentDistance)
    {
        bool wasPositive = previousDistance >= 0f;
        bool isPositive = currentDistance >= 0f;

        if (wasPositive == isPositive)
        {
            return;
        }

        float ratio = previousDistance / (previousDistance - currentDistance);
        Vector3 intersection = Vector3.Lerp(_previousPosition, currentPosition, ratio);
        _hasCrossedOpening = IsInsideOpening(intersection);
    }

    /// <summary>
    /// 境界面上の点が開口部の範囲内かを調べる。
    /// </summary>
    /// <param name="point">境界面上のワールド座標。</param>
    /// <returns>幅と高さの範囲内ならtrue。</returns>
    private bool IsInsideOpening(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        float horizontal = Vector3.Dot(offset, transform.right);
        float vertical = Vector3.Dot(offset, transform.up);

        return Mathf.Abs(horizontal) <= _width * HALF && Mathf.Abs(vertical) <= _height * HALF;
    }

    /// <summary>
    /// ヒステリシスを超えて側が変わった場合に状態を確定し、必要なら通知する。
    /// </summary>
    /// <param name="distance">現在位置の符号付き距離。</param>
    private void UpdateSide(float distance)
    {
        bool hasEntered = !_isPlayerInside && distance > _hysteresis;
        bool hasExited = _isPlayerInside && distance < -_hysteresis;

        if (!hasEntered && !hasExited)
        {
            return;
        }

        _isPlayerInside = hasEntered;

        // 開口部の外を回り込んだ場合は、状態の更新のみ行う
        if (!_hasCrossedOpening)
        {
            return;
        }

        _hasCrossedOpening = false;
        DoorPassageDirection direction = hasEntered
            ? DoorPassageDirection.Entered
            : DoorPassageDirection.Exited;
        _onPassed.OnNext(new DoorPassageEvent(direction, _floorNumber, _player));
    }

    /// <summary>
    /// 選択中に開口部の矩形と内向き方向を描画する。
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(_width, _height, 0f));
        Gizmos.color = Color.blue;
        Gizmos.DrawLine(Vector3.zero, Vector3.forward * GIZMO_DIRECTION_LENGTH);

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}

// WaveManager側の購読例(usingに R3 が必要)
//
// [SerializeField] private DoorPassageDetector _floorEntrance;
//
// private void Start()
// {
//     _floorEntrance.OnPassed
//         .Where(passage => passage.Direction == DoorPassageDirection.Entered)
//         .Subscribe(passage => HandleFloorReached(passage.FloorNumber))
//         .AddTo(this);
// }
//
// Playerをワープさせた場合は、移動直後に _floorEntrance.ResetPreviousPosition() を呼ぶ。
