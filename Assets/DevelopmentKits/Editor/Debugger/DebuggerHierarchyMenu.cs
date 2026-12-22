#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using System.Diagnostics;
#endif

public sealed class DebuggerHierarchyMenu {
#if UNITY_EDITOR
    [MenuItem("DevelopentKits/DebuggerSwitch", false, 20), Conditional("UNITY_EDITOR")]
    private static void CreateDebuggerSwitch(MenuCommand menu) {
        DebuggerSwitch existed = GameObject.FindAnyObjectByType<DebuggerSwitch>(FindObjectsInactive.Include);
        if (existed != null) {
            UnityEngine.Debug.LogWarning($"既に DebuggerSwitch が存在します\n{existed.gameObject.name}");
            return;
        }

        GameObject instance = new GameObject("DebuggerSwitch");
        instance.AddComponent<DebuggerSwitch>();
        Undo.RegisterCreatedObjectUndo(instance, "Create DebuggerSwitch");
        Selection.activeObject = instance;
    }
#endif
}