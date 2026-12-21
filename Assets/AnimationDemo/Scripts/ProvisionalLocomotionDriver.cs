using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AnimationDemo
{
    /// <summary>
    /// <para>仮の前進・後退デモ用に、目標速度へ滑らかに追従してキャラクターを移動させ、</para>
    /// <para>AnimatorのMoveZパラメーター（単位はメートル毎秒）へ現在速度を渡す。</para>
    /// </summary>
    public sealed class ProvisionalLocomotionDriver : MonoBehaviour
    {
        // クリップのルート移動量から求めた速度。前進・後退とも同じ大きさになる。
        public const float WALK_SPEED = 1.896f;
        public const float RUN_SPEED = 4.74f;
        public const float SPRINT_SPEED = 7.584f;

        private const string MOVE_Z_PARAMETER = "MoveZ";
        private const float AUTO_DEMO_STEP_SECONDS = 2f;
        private const float GRAVITY_SPEED = 2f;

        private static readonly int _moveZParameterHash = Animator.StringToHash(MOVE_Z_PARAMETER);
        private static readonly float[] _autoDemoSpeeds =
        {
            WALK_SPEED,
            RUN_SPEED,
            0f,
            -WALK_SPEED,
            -RUN_SPEED,
            0f,
        };

        [SerializeField] private Animator _animator;
        [SerializeField] private float _acceleration = 6f;
        [SerializeField] private bool _autoDemo = true;

        private CharacterController _characterController;
        private float _currentSpeed;
        private float _targetSpeed;
        private float _buttonSpeed;
        private int _buttonFrame = -1;
        private float _autoDemoTime;

        /// <summary>
        /// 現在の移動速度（メートル毎秒）。前進が正、後退が負。
        /// </summary>
        public float CurrentSpeed => _currentSpeed;

        /// <summary>
        /// 入力値を目標速度へ変換する。-1で後退走行、1で前進走行になる。
        /// </summary>
        /// <param name="input">-1から1までの入力値。</param>
        public void SetMoveInput(float input)
        {
            _autoDemo = false;
            _targetSpeed = Mathf.Clamp(input, -1f, 1f) * RUN_SPEED;
        }

        /// <summary>
        /// 目標速度を直接指定する。後退走行からダッシュまでの範囲に制限される。
        /// </summary>
        /// <param name="speed">目標速度（メートル毎秒）。</param>
        public void SetTargetSpeed(float speed)
        {
            _autoDemo = false;
            _targetSpeed = Mathf.Clamp(speed, -RUN_SPEED, SPRINT_SPEED);
        }

        private void Awake()
        {
            if (_animator == null)
            {
                _animator = GetComponentInChildren<Animator>();
            }

            _characterController = GetComponent<CharacterController>();
        }

        private void Update()
        {
            UpdateTargetSpeed();

            _currentSpeed = Mathf.MoveTowards(
                _currentSpeed,
                _targetSpeed,
                _acceleration * Time.deltaTime);

            if (_animator != null)
            {
                _animator.SetFloat(_moveZParameterHash, _currentSpeed);
            }

            Vector3 velocity = transform.forward * _currentSpeed;
            if (_characterController != null)
            {
                velocity.y = -GRAVITY_SPEED;
                _characterController.Move(velocity * Time.deltaTime);
            }
            else
            {
                transform.position += velocity * Time.deltaTime;
            }
        }

        private void UpdateTargetSpeed()
        {
            if (TryReadKeyboard(out float keyboardSpeed))
            {
                _autoDemo = false;
                _targetSpeed = keyboardSpeed;
                return;
            }

            if (_buttonFrame == Time.frameCount)
            {
                _targetSpeed = _buttonSpeed;
                return;
            }

            if (_autoDemo)
            {
                _autoDemoTime += Time.deltaTime;
                int step = Mathf.FloorToInt(_autoDemoTime / AUTO_DEMO_STEP_SECONDS)
                    % _autoDemoSpeeds.Length;
                _targetSpeed = _autoDemoSpeeds[step];
            }
        }

        private bool TryReadKeyboard(out float speed)
        {
            speed = 0f;
            bool isForward = false;
            bool isBackward = false;
            bool isSprint = false;
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return false;
            }

            isForward = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
            isBackward = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
            isSprint = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            isForward = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            isBackward = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            isSprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
            if (isForward == isBackward)
            {
                return isForward;
            }

            if (isBackward)
            {
                speed = -RUN_SPEED;
            }
            else
            {
                speed = isSprint ? SPRINT_SPEED : RUN_SPEED;
            }

            return true;
        }

        private void OnGUI()
        {
            float buttonWidth = Mathf.Min(150f, Screen.width / 5f - 8f);
            float buttonHeight = 44f;
            float y = Screen.height - buttonHeight - 12f;
            float x = 8f;

            DrawHoldButton(new Rect(x, y, buttonWidth, buttonHeight), "後退（走行）", -RUN_SPEED);
            x += buttonWidth + 8f;
            DrawHoldButton(new Rect(x, y, buttonWidth, buttonHeight), "後退（歩行）", -WALK_SPEED);
            x += buttonWidth + 8f;
            DrawHoldButton(new Rect(x, y, buttonWidth, buttonHeight), "前進（歩行）", WALK_SPEED);
            x += buttonWidth + 8f;
            DrawHoldButton(new Rect(x, y, buttonWidth, buttonHeight), "前進（走行）", RUN_SPEED);
            x += buttonWidth + 8f;
            DrawHoldButton(new Rect(x, y, buttonWidth, buttonHeight), "ダッシュ", SPRINT_SPEED);

            string autoLabel = _autoDemo ? "自動再生：入" : "自動再生：切";
            if (GUI.Button(new Rect(8f, 8f, 150f, 36f), autoLabel))
            {
                _autoDemo = !_autoDemo;
                _autoDemoTime = 0f;
                if (!_autoDemo)
                {
                    _targetSpeed = 0f;
                }
            }

            GUI.Label(
                new Rect(166f, 14f, 320f, 28f),
                $"速度 {_currentSpeed:0.00} m/s（W/Sキーでも操作可）");
        }

        private void DrawHoldButton(Rect rect, string label, float speed)
        {
            if (GUI.RepeatButton(rect, label))
            {
                _autoDemo = false;
                _buttonSpeed = speed;
                _buttonFrame = Time.frameCount;
            }
        }
    }
}
