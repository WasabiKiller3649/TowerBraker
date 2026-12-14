using UnityEngine;

/// <summary>
/// <para>メインシーンの管理を行います。</para>
/// <para>プレイヤーの依存関係の組み立ては PlayerLifeTimeScope（VContainer）が行うため、
/// ここでは初期化処理を持ちません。</para>
/// </summary>
public sealed class MainGameSceneManager : MonoBehaviour
{
    private void Awake()
    {
    }
}
