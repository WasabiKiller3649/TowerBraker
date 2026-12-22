#if UNITY_EDITOR
using UnityEditor;

[CustomEditor(typeof(DebuggerSwitch)), CanEditMultipleObjects]
public sealed class DebuggerSwitchEditor : Editor {
    private e_debuggerTag _tag = default;
    private void OnEnable() {
         _tag = (target as DebuggerSwitch).Tag;
    }
    public override void OnInspectorGUI() {
        base.OnInspectorGUI();

        DebuggerSwitch instance = target as DebuggerSwitch;
        e_debuggerTag currentTag = instance.Tag;
        if (currentTag != _tag) {
            _tag = currentTag;
            instance.OnTagUpdated();
        }
    }
}
#endif