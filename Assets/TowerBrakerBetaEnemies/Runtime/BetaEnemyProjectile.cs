using UnityEngine;

namespace TowerBraker.BetaEnemies
{
    /// <summary>
    /// <para>シューターが発射する弾丸を管理します。</para>
    /// </summary>
    public sealed class BetaEnemyProjectile : MonoBehaviour
    {
        private const float MIN_DIRECTION_SQR_MAGNITUDE = 0.0001f;
        private const float MIN_RADIUS = 0.01f;

        private Vector3 _direction;
        private float _speed;
        private float _radius;
        private float _lifetime;
        private float _damage;
        private Transform _target;
        private bool _isInitialized;
        private bool _hasHit;

        /// <summary>
        /// <para>弾丸を初期化します。</para>
        /// </summary>
        /// <param name="direction">飛行方向。</param>
        /// <param name="speed">飛行速度。</param>
        /// <param name="radius">当たり判定半径。</param>
        /// <param name="lifetime">寿命（秒）。</param>
        /// <param name="damage">命中時のダメージ。</param>
        /// <param name="target">攻撃対象。</param>
        public void Initialize(Vector3 direction, float speed, float radius, float lifetime,
            float damage, Transform target)
        {
            if (direction.sqrMagnitude < MIN_DIRECTION_SQR_MAGNITUDE)
            {
                Destroy(gameObject);
                return;
            }

            _direction = direction.normalized;
            _speed = Mathf.Max(0.0f, speed);
            _radius = Mathf.Max(MIN_RADIUS, radius);
            _lifetime = Mathf.Max(0.0f, lifetime);
            _damage = Mathf.Max(0.0f, damage);
            _target = target;
            CreateVisual();
            _isInitialized = true;
        }

        private void Update()
        {
            if (!_isInitialized || _hasHit)
            {
                return;
            }

            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0.0f)
            {
                Destroy(gameObject);
                return;
            }

            float movementDistance = _speed * Time.deltaTime;
            if (movementDistance <= 0.0f)
            {
                return;
            }

            if (Physics.SphereCast(transform.position, _radius, _direction, out RaycastHit hit,
                movementDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                HandleCollision(hit);
                return;
            }

            transform.position += _direction * movementDistance;
            CheckTargetDistance();
        }

        private void CreateVisual()
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "ProjectileVisual";
            sphere.transform.SetParent(transform, false);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localScale = Vector3.one * (_radius * 2.0f);

            Collider collider = sphere.GetComponent<Collider>();
            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer projectileRenderer = sphere.GetComponent<Renderer>();
            if (projectileRenderer != null)
            {
                projectileRenderer.material.color = Color.red;
            }
        }

        private void HandleCollision(RaycastHit hit)
        {
            _hasHit = true;

            if (hit.collider != null && _target != null && hit.collider.transform.IsChildOf(_target))
            {
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                damageable?.TakeDamage(_damage, transform.position);
            }

            Destroy(gameObject);
        }

        private void CheckTargetDistance()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 difference = _target.position + Vector3.up - transform.position;
            if (difference.sqrMagnitude > _radius * _radius)
            {
                return;
            }

            IDamageable damageable = _target.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                damageable = _target.GetComponentInChildren<IDamageable>();
            }

            damageable?.TakeDamage(_damage, transform.position);
            _hasHit = true;
            Destroy(gameObject);
        }
    }
}
