using UnityEngine;

namespace AnimationDemo
{
    /// <summary>
    /// デモ用に、対象から一定の位置関係を保ってカメラを追従させる。
    /// </summary>
    public sealed class ProvisionalCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Vector3 _offset = new Vector3(6f, 2.2f, 0f);
        [SerializeField] private Vector3 _lookOffset = new Vector3(0f, 1f, 0f);

        /// <summary>
        /// 追従対象を設定する。
        /// </summary>
        /// <param name="target">追従対象。</param>
        public void SetTarget(Transform target)
        {
            _target = target;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            transform.position = _target.position + _offset;
            transform.LookAt(_target.position + _lookOffset);
        }
    }
}
