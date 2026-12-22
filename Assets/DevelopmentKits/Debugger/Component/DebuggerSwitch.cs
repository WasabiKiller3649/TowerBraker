using UnityEngine;

#if UNITY_EDITOR
[DefaultExecutionOrder(-4000)]
public sealed class DebuggerSwitch : MonoBehaviour {
    [SerializeField] private e_debuggerTag _tag = default;
    public e_debuggerTag Tag => _tag;

    public void Awake() {
        DontDestroyOnLoad(this.gameObject);
        Debugger.SetLogTag(_tag);
    }

    public void OnTagUpdated() {
        Debugger.SetLogTag(_tag);
    }
}
#endif