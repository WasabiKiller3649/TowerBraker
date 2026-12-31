using UnityEngine;

/// <summary>
/// 階段入口の扉を、同じオブジェクト内の格子の退避、描画、当たり判定の切替で開閉する。
/// <para>開閉条件の判定はゲーム側が持ち、このクラスは状態の反映だけを担当する。</para>
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Renderer))]
[RequireComponent(typeof(Collider))]
public sealed class StairGate : MonoBehaviour
{
    [SerializeField] private Renderer _gateRenderer;
    [SerializeField] private Collider _gateCollider;
    [SerializeField] private MeshFilter _meshFilter;
    [SerializeField] private Mesh _closedMesh;
    [SerializeField] private Mesh _retractedMesh;
    [SerializeField] private bool _isClosed;

    /// <summary>扉が閉鎖中かどうか。</summary>
    public bool IsClosed => _isClosed;

    /// <summary>閉鎖時と退避時の格子を登録し、現在の状態を反映する。</summary>
    /// <param name="closedMesh">開口部を塞ぐ形状。</param>
    /// <param name="retractedMesh">入口上部の壁の中へ収まる形状。</param>
    public void SetMeshes(Mesh closedMesh, Mesh retractedMesh)
    {
        _closedMesh = closedMesh;
        _retractedMesh = retractedMesh;
        ApplyState();
    }

    /// <summary>扉を開く。開放中は通行できる。</summary>
    [ContextMenu("Open Gate")]
    public void Open()
    {
        SetClosed(false);
    }

    /// <summary>扉を閉じる。閉鎖中は通行できない。</summary>
    [ContextMenu("Close Gate")]
    public void Close()
    {
        SetClosed(true);
    }

    /// <summary>開閉状態を設定し、見た目と当たり判定へ反映する。</summary>
    /// <param name="isClosed">閉鎖する場合はtrue。</param>
    public void SetClosed(bool isClosed)
    {
        _isClosed = isClosed;
        ApplyState();
    }

    /// <summary>保存された状態を再生開始時に反映する。</summary>
    private void Awake()
    {
        ApplyState();
    }

    /// <summary>コンポーネント追加時に参照を保存する。</summary>
    private void Reset()
    {
        CacheComponents();
    }

    /// <summary>未取得の参照だけを取得する。</summary>
    private void CacheComponents()
    {
        if (_gateRenderer == null)
        {
            _gateRenderer = GetComponent<Renderer>();
        }

        if (_meshFilter == null)
        {
            _meshFilter = GetComponent<MeshFilter>();
        }

        if (_gateCollider == null)
        {
            _gateCollider = GetComponent<Collider>();
        }
    }

    /// <summary>現在の状態を描画と当たり判定へ反映する。</summary>
    private void ApplyState()
    {
        // 非アクティブ階ではAwake前に呼ばれ得るため、ここでも参照を確認する。
        CacheComponents();
        var mesh = _isClosed ? _closedMesh : _retractedMesh;
        if (_meshFilter != null && mesh != null)
        {
            _meshFilter.sharedMesh = mesh;
        }

        _gateRenderer.enabled = _isClosed;
        _gateCollider.enabled = _isClosed;
    }
}
