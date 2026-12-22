using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>敵の頭上に表示するHPバーを管理します。</para>
    /// </summary>
    public sealed class BetaEnemyHealthBar : MonoBehaviour
    {
        private const float BAR_WIDTH = 1.2f;
        private const float BAR_HEIGHT = 0.12f;
        private const float FRONT_OFFSET = 0.01f;

        private Transform _foregroundTransform;
        private Camera _mainCamera;
        private Texture2D _texture;
        private Sprite _sprite;

        private float _maxValue = 0.0f;

        /// <summary>
        /// <para>HPバーを初期化します。</para>
        /// </summary>
        /// <param name="camera">向きを合わせるカメラ。null の場合は向きを変えません。</param>
        public void Initialize(Camera camera, float maxValue)
        {
            _mainCamera = camera;

            // NOTE:外部アセットと差し替え対象
            _texture = new Texture2D(1, 1);
            _texture.SetPixel(0, 0, Color.white);
            _texture.Apply();
            _sprite = Sprite.Create(_texture, new Rect(0.0f, 0.0f, 1.0f, 1.0f),
                new Vector2(0.5f, 0.5f), 1.0f);

            // NOTE:同じく差し替え対象、Prefabなどで対応
            GameObject background = new GameObject("Background");
            background.transform.SetParent(transform, false);
            SpriteRenderer backgroundRenderer = background.AddComponent<SpriteRenderer>();
            backgroundRenderer.sprite = _sprite;
            backgroundRenderer.color = Color.black;
            backgroundRenderer.sortingOrder = 10;
            background.transform.localScale = new Vector3(BAR_WIDTH, BAR_HEIGHT, 1.0f);

            // NOTE:何これ
            GameObject foreground = new GameObject("Foreground");
            foreground.transform.SetParent(transform, false);
            SpriteRenderer foregroundRenderer = foreground.AddComponent<SpriteRenderer>();
            foregroundRenderer.sprite = _sprite;
            foregroundRenderer.color = Color.green;
            foregroundRenderer.sortingOrder = 11;
            _foregroundTransform = foreground.transform;

            _maxValue = maxValue;

            SetHealth(1.0f, maxValue);
        }

        /// <summary>
        /// <para>HP割合を更新します。</para>
        /// </summary>
        /// <param name="currentHp">現在HP。</param>
        /// <param name="maxHp">最大HP。</param>
        public void SetHealth(float currentHp, float maxHp)
        {
            if (_foregroundTransform == null || maxHp <= 0.0f)
            {
                return;
            }

            float ratio = Mathf.Clamp01(currentHp / maxHp);
            _foregroundTransform.localScale = new Vector3(BAR_WIDTH * ratio, BAR_HEIGHT, 1.0f);

            // スプライトは中央基準のため、左端を固定して右へ伸ばす。
            _foregroundTransform.localPosition = new Vector3(
                -BAR_WIDTH * 0.5f + BAR_WIDTH * ratio * 0.5f, 0.0f, -FRONT_OFFSET);
        }

        private void LateUpdate()
        {
            if (_mainCamera == null)
            {
                _mainCamera = Camera.main;
                if (_mainCamera == null)
                {
                    return;
                }
            }

            Vector3 direction = transform.position - _mainCamera.transform.position;
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        }

        private void OnDestroy()
        {
            if (_sprite != null)
            {
                Destroy(_sprite);
            }

            if (_texture != null)
            {
                Destroy(_texture);
            }
        }
    }
}
