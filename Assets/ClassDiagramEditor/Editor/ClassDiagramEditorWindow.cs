using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ClassDiagramEditor.Core;
using UnityEditor;
using UnityEngine;

namespace ClassDiagramEditor.Editor
{
    /// <summary>
    /// IMGUI based class diagram editor window. Deliberately avoids the
    /// experimental GraphView API so it stays compatible with Unity 6000.3
    /// and later. All model / generation logic lives in the Runtime core.
    /// </summary>
    public sealed partial class ClassDiagramEditorWindow : EditorWindow
    {
        private ClassDiagram diagram = new ClassDiagram();
        private string selectedClassId = "";
        private string selectedRelationshipId = "";

        private Vector2 pan = new Vector2(24f, 24f);
        private float zoom = 1f;
        private Rect lastCanvasRect;
        private bool pendingFitView;
        private bool diagramLoadFailed;
        private bool rulesLoadFailed;
        private string diagramLoadNotice = "";
        private string rulesLoadNotice = "";
        private string saveErrorNotice = "";
        // Written instead of JSON that exceeded the EditorPrefs size
        // limit, so the next launch can explain the empty state.
        private const string PrefsOverflowMarker =
            "\u0001ClassDiagramEditor.Overflow";
        private bool prefsOverflowNotified;
        // Distinct draw errors already reported (context + type +
        // message), so a persistent exception does not overwrite the
        // status line every frame, while different errors still log.
        private readonly HashSet<string> reportedDrawErrors =
            new HashSet<string>();
        // Snapshot of the state as loaded from EditorPrefs. Legacy
        // shared keys are only deleted when a save actually changes
        // something relative to this baseline, so merely opening and
        // closing the window in another project does not claim (and
        // delete) the legacy data.
        private string baselineDiagramJson;
        private string baselineRulesJson;
        private int baselineMode;
        private string baselineUnityVersion = "";
        private string baselineOutputFolder = "";
        private bool baselinesCaptured;
        // Out-of-range enum values corrected since the last warning.
        private int enumCorrectionCount;
        private float toolbarBottom = 44f;

        private readonly List<string> undoStack = new List<string>();
        private readonly List<string> redoStack = new List<string>();

        private bool connectMode;
        private string connectSourceId = "";
        private RelationshipKind pendingRelationshipKind = RelationshipKind.Association;

        private string draggingClassId = "";
        private Vector2 dragOffset;
        private string preDragSnapshot = "";
        private bool dragRecorded;
        private bool panning;
        private Vector2 panStartMouse;
        private Vector2 panStartValue;

        private Vector2 inspectorScroll;
        private readonly HashSet<string> expandedMembers = new HashSet<string>();
        private bool showLifecycle = true;
        private bool showUnityAttributes = true;
        private string enumTextBuffer = "";
        private string enumTextBufferClassId = "";

        private GenerationMode generationMode = GenerationMode.Unity;
        private string unityVersion = "6000.3";
        private string outputFolder = "Assets/Scripts/Generated";
        private string statusMessage = "";
        // Notices that must survive later statusMessage updates
        // (e.g. EditorPrefs overflow after a JSON load warning).
        private string persistentNotice = "";
        private float lastSidePanelWidth = 350f;

        private static readonly string[] AccessOptions = new string[]
        {
            "public", "private", "protected", "internal",
            "protected internal", "private protected"
        };

        private static readonly string[] KindOptions = new string[]
        {
            "class", "abstract class", "interface", "enum", "struct"
        };

        private static readonly string[] UnityBaseOptions = new string[]
        {
            "なし", "MonoBehaviour", "ScriptableObject"
        };

        private static readonly string[] RelationshipOptions = new string[]
        {
            "継承 (Inheritance)", "実装 (Realization)", "関連 (Association)",
            "集約 (Aggregation)", "コンポジション (Composition)", "依存 (Dependency)"
        };

        [MenuItem("Tools/Class Diagram Editor")]
        public static void Open()
        {
            ClassDiagramEditorWindow window =
                GetWindow<ClassDiagramEditorWindow>("Class Diagram");
            window.minSize = new Vector2(980f, 620f);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(980f, 620f);
            wantsMouseMove = true;
            LoadStateFromEditorPrefs();
        }

        private void OnDisable()
        {
            SaveStateToEditorPrefs();
        }

        private static string ProjectPrefsKey(string suffix)
        {
            string path = (Application.dataPath ?? "")
                .Replace('\\', '/').TrimEnd('/').ToLowerInvariant();
            // FNV-1a hash; stable across sessions, no crypto needed.
            uint hash = 2166136261u;
            for (int i = 0; i < path.Length; i++)
            {
                hash ^= path[i];
                hash *= 16777619u;
            }
            return "ClassDiagramEditor." + hash.ToString("x8") + "." + suffix;
        }

        private static string LegacyPrefsKey(string suffix)
        {
            return "ClassDiagramEditor." + suffix;
        }

        private static string GetProjectString(string suffix, string fallback)
        {
            string key = ProjectPrefsKey(suffix);
            if (EditorPrefs.HasKey(key)) return EditorPrefs.GetString(key, fallback);
            // Migrate from the pre-1.0.4 shared key only when this
            // project has no value of its own yet. The legacy key is
            // deleted by SaveStateToEditorPrefs only once the user
            // actually edits something in this project, so merely
            // opening/closing the window elsewhere does not claim it.
            string legacy = LegacyPrefsKey(suffix);
            if (EditorPrefs.HasKey(legacy)) return EditorPrefs.GetString(legacy, fallback);
            return fallback;
        }

        private static int GetProjectInt(string suffix, int fallback)
        {
            string key = ProjectPrefsKey(suffix);
            if (EditorPrefs.HasKey(key)) return EditorPrefs.GetInt(key, fallback);
            string legacy = LegacyPrefsKey(suffix);
            if (EditorPrefs.HasKey(legacy)) return EditorPrefs.GetInt(legacy, fallback);
            return fallback;
        }

        private void NormalizeDiagramEnums(ClassDiagram target)
        {
            if (target == null) return;
            if (target.Classes != null)
            {
                for (int i = 0; i < target.Classes.Count; i++)
                {
                    ClassDefinition cls = target.Classes[i];
                    if (cls == null) continue;
                    cls.Kind = (ClassKind)NormalizeEnumIndex(
                        (int)cls.Kind, KindOptions.Length,
                        (int)ClassKind.Class);
                    cls.UnityBase = (UnityBaseKind)NormalizeEnumIndex(
                        (int)cls.UnityBase, UnityBaseOptions.Length,
                        (int)UnityBaseKind.None);
                }
            }
            if (target.Relationships != null)
            {
                for (int i = 0; i < target.Relationships.Count; i++)
                {
                    RelationshipDefinition rel = target.Relationships[i];
                    if (rel == null) continue;
                    rel.Kind = (RelationshipKind)NormalizeEnumIndex(
                        (int)rel.Kind, RelationshipOptions.Length,
                        (int)RelationshipKind.Association);
                }
            }
        }

        private GenerationMode NormalizedGenerationMode()
        {
            generationMode = (GenerationMode)NormalizeEnumIndex(
                (int)generationMode, 2, (int)GenerationMode.Unity);
            string warning = TakeEnumCorrectionWarning();
            if (warning.Length > 0) statusMessage = warning;
            return generationMode;
        }

        // Out-of-range enum values (corrupt prefs / hand-edited JSON)
        // fall back to the documented default instead of being
        // clamped to the last option, which would silently turn a
        // class into a struct, a relationship into Dependency, etc.
        private int NormalizeEnumIndex(int value, int count, int defaultIndex)
        {
            if (value >= 0 && value < count) return value;
            enumCorrectionCount++;
            return defaultIndex;
        }

        private string TakeEnumCorrectionWarning()
        {
            if (enumCorrectionCount == 0) return "";
            int count = enumCorrectionCount;
            enumCorrectionCount = 0;
            return "範囲外の列挙値 " + count + " 件を既定値" +
                "（class／なし／関連／Unity向け）に修正しました。";
        }

        private void ReportEnumCorrections()
        {
            string warning = TakeEnumCorrectionWarning();
            if (warning.Length > 0) statusMessage = warning;
        }

        private void LoadStateFromEditorPrefs()
        {
            try
            {
                string json = GetProjectString("DiagramJson", "");
                if (json == PrefsOverflowMarker)
                {
                    diagram = new ClassDiagram();
                    // Keep the marker until the user creates/loads a
                    // diagram, so the explanation is not lost.
                    diagramLoadFailed = true;
                    diagramLoadNotice =
                        "前回のクラス図は大きすぎてEditorPrefsへ自動保存" +
                        "されていません。JSON保存したファイルがあれば" +
                        "「JSONを開く」から読み込んでください。";
                }
                else if (!string.IsNullOrEmpty(json))
                {
                    diagram = DiagramSerializer.Deserialize(json);
                    NormalizeDiagramEnums(diagram);
                    pendingFitView = diagram.Classes.Count > 0;
                    diagramLoadFailed = false;
                    diagramLoadNotice = "";
                }
                else
                {
                    diagramLoadFailed = false;
                    diagramLoadNotice = "";
                }
            }
            catch (Exception e)
            {
                diagram = new ClassDiagram();
                diagramLoadFailed = true;
                diagramLoadNotice =
                    "保存済みクラス図を読み込めなかったため、空の図を" +
                    "表示しています。元の保存データは上書きしません。" +
                    "「JSONを開く」か新規作成で置き換えると自動保存を" +
                    "再開します。詳細: " + e.Message;
                Debug.LogException(e);
            }
            try
            {
                generationMode = (GenerationMode)NormalizeEnumIndex(
                    GetProjectInt("Mode", (int)GenerationMode.Unity), 2,
                    (int)GenerationMode.Unity);
                unityVersion = GetProjectString("UnityVersion", "6000.3");
                outputFolder = GetProjectString(
                    "OutputFolder", "Assets/Scripts/Generated");
            }
            catch (Exception e)
            {
                generationMode = GenerationMode.Unity;
                statusMessage = "保存済み設定を読み込めませんでした: " + e.Message;
                Debug.LogException(e);
            }
            try
            {
                string rulesJson = GetProjectString("RulesJson", "");
                if (rulesJson == PrefsOverflowMarker)
                {
                    // Same protection as the diagram marker: do not
                    // overwrite the marker with an empty bundle just
                    // by closing the window, or the explanation (and
                    // any unread legacy rules) would be lost. Loading
                    // or importing rules clears the flag. Rules still
                    // held in memory keep saving normally.
                    rulesLoadFailed = ruleSets.Count == 0;
                    rulesLoadNotice =
                        "前回のコード規約は大きすぎてEditorPrefsへ自動保存" +
                        "されていません。規約JSONファイルがあれば" +
                        "読み込んでください（MD/PDFの読み込みでも" +
                        "自動保存を再開します）。";
                }
                else if (!string.IsNullOrEmpty(rulesJson) && ruleSets.Count == 0)
                {
                    CodingRuleBundle bundle =
                        CodingRuleSerializer.DeserializeBundle(rulesJson);
                    if (bundle != null)
                    {
                        ruleSets = bundle.Sets ?? new List<CodingRuleSet>();
                        ruleConflictResolutions = bundle.ConflictResolutions ??
                            new Dictionary<string, string>();
                    }
                    rulesLoadFailed = false;
                    rulesLoadNotice = "";
                }
            }
            catch (Exception e)
            {
                // Never overwrite the stored rules with an empty bundle
                // just because this launch could not parse them.
                rulesLoadFailed = true;
                rulesLoadNotice =
                    "保存済みコード規約を読み込めなかったため、規約の" +
                    "自動保存を停止しています（上書き防止）。" +
                    "規約JSON読込やMD/PDFの読み込みで置き換えると" +
                    "自動保存を再開します。" +
                    "詳細: " + e.Message;
                Debug.LogException(e);
            }
            string enumWarning = TakeEnumCorrectionWarning();
            if (enumWarning.Length > 0)
            {
                statusMessage = string.IsNullOrEmpty(statusMessage)
                    ? enumWarning
                    : statusMessage + " " + enumWarning;
            }
            CaptureBaselines();
        }

        // Remember the loaded state so SaveStateToEditorPrefs can
        // tell a real edit apart from an open/close cycle.
        private void CaptureBaselines()
        {
            try { baselineDiagramJson = DiagramSerializer.Serialize(diagram); }
            catch (Exception) { baselineDiagramJson = null; }
            try
            {
                baselineRulesJson = CodingRuleSerializer.Serialize(
                    ruleSets, ruleConflictResolutions);
            }
            catch (Exception) { baselineRulesJson = null; }
            baselineMode = (int)generationMode;
            baselineUnityVersion = unityVersion ?? "";
            baselineOutputFolder = outputFolder ?? "";
            baselinesCaptured = true;
        }

        private void SaveStateToEditorPrefs()
        {
            bool overflow = false;
            string saveError = "";
            bool diagramWritten = false;
            bool rulesWritten = false;
            bool settingsWritten = false;
            string diagramJson = null;
            string rulesJson = null;
            try
            {
                // Serialize everything before writing anything, so a
                // serialization failure cannot leave a partial save.
                bool writeDiagram =
                    !(diagramLoadFailed && diagram.Classes.Count == 0);
                diagramJson = writeDiagram
                    ? DiagramSerializer.Serialize(diagram) : null;
                bool writeRules = !rulesLoadFailed;
                rulesJson = writeRules
                    ? CodingRuleSerializer.Serialize(
                        ruleSets, ruleConflictResolutions)
                    : null;

                if (writeDiagram)
                {
                    if (diagramJson.Length < 500000)
                    {
                        EditorPrefs.SetString(
                            ProjectPrefsKey("DiagramJson"), diagramJson);
                    }
                    else
                    {
                        // Marker (not DeleteKey / empty) so a stale
                        // legacy diagram is never resurrected and the
                        // next launch can explain the empty state.
                        EditorPrefs.SetString(ProjectPrefsKey("DiagramJson"),
                            PrefsOverflowMarker);
                        overflow = true;
                    }
                    diagramWritten = true;
                    diagramLoadFailed = false;
                    diagramLoadNotice = "";
                }
                EditorPrefs.SetInt(ProjectPrefsKey("Mode"),
                    (int)NormalizedGenerationMode());
                EditorPrefs.SetString(ProjectPrefsKey("UnityVersion"),
                    unityVersion ?? "");
                EditorPrefs.SetString(ProjectPrefsKey("OutputFolder"),
                    outputFolder ?? "");
                settingsWritten = true;
                if (writeRules)
                {
                    if (rulesJson.Length < 500000)
                    {
                        EditorPrefs.SetString(
                            ProjectPrefsKey("RulesJson"), rulesJson);
                    }
                    else
                    {
                        EditorPrefs.SetString(ProjectPrefsKey("RulesJson"),
                            PrefsOverflowMarker);
                        overflow = true;
                    }
                    rulesWritten = true;
                    if (ruleSets.Count > 0) rulesLoadNotice = "";
                }
            }
            catch (Exception e)
            {
                saveError = e.Message;
                Debug.LogException(e);
            }
            // One-time legacy migration: remove the shared legacy
            // key only when this save actually changes the value
            // relative to what was loaded. Merely opening and
            // closing the window (OnDisable saves unconditionally)
            // must not claim the legacy data for this project and
            // delete it from under its real owner. Values that could
            // not be written (load failure / overflow marker) also
            // keep their legacy key for possible recovery.
            bool diagramChanged = baselinesCaptured &&
                baselineDiagramJson != null && diagramJson != null &&
                diagramJson != baselineDiagramJson;
            bool rulesChanged = baselinesCaptured &&
                baselineRulesJson != null && rulesJson != null &&
                rulesJson != baselineRulesJson;
            bool settingsChanged = baselinesCaptured &&
                ((int)generationMode != baselineMode ||
                 (unityVersion ?? "") != baselineUnityVersion ||
                 (outputFolder ?? "") != baselineOutputFolder);
            try
            {
                if (diagramWritten && diagramChanged)
                    EditorPrefs.DeleteKey(LegacyPrefsKey("DiagramJson"));
                if (settingsWritten && settingsChanged)
                {
                    EditorPrefs.DeleteKey(LegacyPrefsKey("Mode"));
                    EditorPrefs.DeleteKey(LegacyPrefsKey("UnityVersion"));
                    EditorPrefs.DeleteKey(LegacyPrefsKey("OutputFolder"));
                }
                if (rulesWritten && rulesChanged)
                    EditorPrefs.DeleteKey(LegacyPrefsKey("RulesJson"));
            }
            catch (Exception e)
            {
                if (saveError.Length == 0) saveError = e.Message;
            }
            if (overflow)
            {
                // Kept separately so a later statusMessage (or the one
                // already shown, e.g. JSON load warnings) is not erased.
                persistentNotice =
                    "データが大きいためEditorPrefsへ自動保存できませんでした。" +
                    "JSON保存でファイルへ保存してください。";
                prefsOverflowNotified = true;
            }
            else if (prefsOverflowNotified && saveError.Length == 0)
            {
                prefsOverflowNotified = false;
                persistentNotice = "";
            }
            saveErrorNotice = saveError.Length == 0
                ? ""
                : "EditorPrefsへの自動保存に失敗しました: " + saveError +
                  " JSON保存でファイルへ保存してください。";
            if (saveError.Length == 0 && baselinesCaptured)
            {
                // The just-saved state becomes the new baseline, so
                // the next open/close cycle is again change-free.
                if (diagramWritten) baselineDiagramJson = diagramJson;
                if (rulesWritten) baselineRulesJson = rulesJson;
                if (settingsWritten)
                {
                    baselineMode = (int)generationMode;
                    baselineUnityVersion = unityVersion ?? "";
                    baselineOutputFolder = outputFolder ?? "";
                }
            }
            // Most mutations funnel through here, so this keeps the
            // stale-preview indicator current without serializing on
            // every repaint. Copy/write still force a fresh check.
            RefreshPreviewStaleness(true);
        }

        private string CurrentStatusText()
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(statusMessage)) parts.Add(statusMessage);
            if (!string.IsNullOrEmpty(diagramLoadNotice))
                parts.Add(diagramLoadNotice);
            if (!string.IsNullOrEmpty(rulesLoadNotice))
                parts.Add(rulesLoadNotice);
            if (!string.IsNullOrEmpty(saveErrorNotice))
                parts.Add(saveErrorNotice);
            if (!string.IsNullOrEmpty(persistentNotice))
                parts.Add(persistentNotice);
            return string.Join("\n", parts.ToArray());
        }

        // ------------------------------------------------------------ undo

        private void RecordUndo()
        {
            PushUndoSnapshot(DiagramSerializer.Serialize(diagram));
        }

        private void PushUndoSnapshot(string snapshot)
        {
            if (undoStack.Count > 0 && undoStack[undoStack.Count - 1] == snapshot) return;
            undoStack.Add(snapshot);
            if (undoStack.Count > 100) undoStack.RemoveAt(0);
            redoStack.Clear();
        }

        private void Undo()
        {
            if (undoStack.Count == 0) return;
            string snapshot = undoStack[undoStack.Count - 1];
            string current = DiagramSerializer.Serialize(diagram);
            if (!RestoreSnapshot(snapshot)) return; // keep snapshot + redo
            undoStack.RemoveAt(undoStack.Count - 1);
            redoStack.Add(current);
        }

        private void Redo()
        {
            if (redoStack.Count == 0) return;
            string snapshot = redoStack[redoStack.Count - 1];
            string current = DiagramSerializer.Serialize(diagram);
            if (!RestoreSnapshot(snapshot)) return;
            redoStack.RemoveAt(redoStack.Count - 1);
            undoStack.Add(current);
        }

        private bool RestoreSnapshot(string snapshot)
        {
            ClassDiagram restored;
            try
            {
                restored = DiagramSerializer.Deserialize(snapshot);
            }
            catch (Exception e)
            {
                statusMessage = "履歴の復元に失敗しました: " + e.Message;
                return false;
            }
            NormalizeDiagramEnums(restored);
            diagram = restored;
            if (diagram.FindClass(selectedClassId) == null) selectedClassId = "";
            if (diagram.FindRelationship(selectedRelationshipId) == null)
            {
                selectedRelationshipId = "";
            }
            if (diagram.FindClass(connectSourceId) == null) connectSourceId = "";
            enumTextBufferClassId = "";
            ReportEnumCorrections();
            SaveStateToEditorPrefs();
            Repaint();
            return true;
        }

        private static string PopupDisplayName(string name)
        {
            // "/" in a Popup entry creates a submenu; show full-width.
            // Newlines would break the single-line Popup entry.
            return (name ?? "").Replace('/', '／')
                .Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        }

        // ------------------------------------------------------------ GUI

        private void OnGUI()
        {
            try { DrawToolbar(); }
            catch (Exception e)
            {
                ReportDrawError("ツールバー表示に失敗しました", e);
            }
            // GetLastRect is only valid during Repaint; keep the last
            // measured value for Layout and input events.
            if (Event.current.type == EventType.Repaint)
            {
                Rect toolbarRect = GUILayoutUtility.GetLastRect();
                if (toolbarRect.yMax > 10f) toolbarBottom = toolbarRect.yMax;
            }

            // Use explicit rectangles for the main area instead of
            // GUILayoutUtility.GetRect(..., 10000f, 10000f, ExpandWidth,
            // ExpandHeight). The flexible layout element could claim a
            // canvas far larger than the visible window, which placed
            // newly added / fitted nodes outside the visible area.
            string statusText = CurrentStatusText();
            float statusHeight = 0f;
            if (!string.IsNullOrEmpty(statusText))
            {
                GUIStyle statusStyle = new GUIStyle(EditorStyles.wordWrappedLabel);
                float needed = statusStyle.CalcHeight(
                    new GUIContent(statusText),
                    Mathf.Max(120f, position.width - 20f)) + 10f;
                // Quantized so the canvas does not jump every frame.
                statusHeight = needed <= 38f ? 38f
                    : needed <= 64f ? 64f
                    : needed <= 96f ? 96f : 120f;
                if (needed > 120f)
                {
                    statusText =
                        "（長文のため一部が表示されません。" +
                        "全文は選択してコピーできます）\n" + statusText;
                }
            }
            float availableHeight = Mathf.Max(0f,
                position.height - toolbarBottom - statusHeight);
            float previewHeight = showPreview
                ? Mathf.Min(300f, position.height * 0.35f)
                : 0f;
            // Keep the main area usable and never overflow the window,
            // even when docked very small.
            previewHeight = Mathf.Min(previewHeight,
                Mathf.Max(0f, availableHeight - 80f));
            float mainHeight = Mathf.Max(0f, availableHeight - previewHeight);
            float sideWidth = position.width < 560f
                ? position.width * 0.45f
                : Mathf.Clamp(position.width * 0.34f, 200f, 380f);
            float canvasWidth = Mathf.Max(0f, position.width - sideWidth);

            Rect canvasRect = new Rect(0f, toolbarBottom, canvasWidth, mainHeight);
            Rect sideRect = new Rect(canvasWidth, toolbarBottom, sideWidth, mainHeight);
            try { DrawCanvasArea(canvasRect); }
            catch (Exception e)
            {
                ReportDrawError("キャンバス表示に失敗しました", e);
            }

            Color sideBackground = EditorGUIUtility.isProSkin
                ? new Color(0.20f, 0.20f, 0.20f)
                : new Color(0.88f, 0.88f, 0.88f);
            EditorGUI.DrawRect(sideRect, sideBackground);
            lastSidePanelWidth = sideRect.width;
            GUILayout.BeginArea(sideRect);
            try { DrawSidePanel(sideRect); }
            catch (Exception e)
            {
                ReportDrawError("右パネル表示に失敗しました", e);
            }
            finally { GUILayout.EndArea(); }

            if (showPreview)
            {
                Rect previewRect = new Rect(
                    0f, toolbarBottom + mainHeight, position.width, previewHeight);
                GUILayout.BeginArea(previewRect);
                try { DrawPreviewPanel(); }
                catch (Exception e)
                {
                    ReportDrawError("プレビュー表示に失敗しました", e);
                }
                finally { GUILayout.EndArea(); }
            }

            if (!string.IsNullOrEmpty(statusText) && statusHeight > 0f)
            {
                Rect statusRect = new Rect(
                    0f, position.height - statusHeight, position.width, statusHeight);
                Color statusBg = EditorGUIUtility.isProSkin
                    ? new Color(0.24f, 0.24f, 0.24f)
                    : new Color(0.86f, 0.86f, 0.86f);
                EditorGUI.DrawRect(statusRect, statusBg);
                Rect textRect = new Rect(
                    statusRect.x + 8f, statusRect.y + 4f,
                    Mathf.Max(0f, statusRect.width - 16f),
                    Mathf.Max(0f, statusRect.height - 8f));
                EditorGUI.SelectableLabel(textRect, statusText,
                    EditorStyles.wordWrappedLabel);
            }
        }

        private void DrawToolbar()
        {
            GenerationMode previousMode = generationMode;
            string previousUnityVersion = unityVersion;
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            try
            {
            if (GUILayout.Button("新規", EditorStyles.toolbarButton, GUILayout.Width(44f)))
            {
                NewDiagram();
            }
            if (GUILayout.Button("JSONを開く", EditorStyles.toolbarButton, GUILayout.Width(76f)))
            {
                LoadDiagramJson();
            }
            if (GUILayout.Button("JSON保存", EditorStyles.toolbarButton, GUILayout.Width(68f)))
            {
                SaveDiagramJson();
            }
            GUILayout.Space(8f);
            using (new EditorGUI.DisabledScope(undoStack.Count == 0))
            {
                if (GUILayout.Button("Undo", EditorStyles.toolbarButton, GUILayout.Width(46f))) Undo();
            }
            using (new EditorGUI.DisabledScope(redoStack.Count == 0))
            {
                if (GUILayout.Button("Redo", EditorStyles.toolbarButton, GUILayout.Width(46f))) Redo();
            }
            GUILayout.Space(8f);
            if (GUILayout.Button("+ Class", EditorStyles.toolbarButton)) AddClass(ClassKind.Class);
            if (GUILayout.Button("+ Abstract", EditorStyles.toolbarButton)) AddClass(ClassKind.AbstractClass);
            if (GUILayout.Button("+ Interface", EditorStyles.toolbarButton)) AddClass(ClassKind.Interface);
            if (GUILayout.Button("+ Enum", EditorStyles.toolbarButton)) AddClass(ClassKind.Enum);
            if (GUILayout.Button("+ Struct", EditorStyles.toolbarButton)) AddClass(ClassKind.Struct);
            GUILayout.Space(8f);
            bool newConnectMode = GUILayout.Toggle(connectMode, "接続モード",
                EditorStyles.toolbarButton, GUILayout.Width(76f));
            if (newConnectMode != connectMode)
            {
                connectMode = newConnectMode;
                connectSourceId = "";
                statusMessage = connectMode
                    ? "接続元クラスをクリックし、次に接続先クラスをクリックしてください。Escで終了します。"
                    : "";
            }
            pendingRelationshipKind = (RelationshipKind)NormalizeEnumIndex(
                (int)pendingRelationshipKind, RelationshipOptions.Length,
                (int)RelationshipKind.Association);
            ReportEnumCorrections();
            pendingRelationshipKind = (RelationshipKind)EditorGUILayout.Popup(
                (int)pendingRelationshipKind, RelationshipOptions,
                GUILayout.Width(190f));
            using (new EditorGUI.DisabledScope(
                string.IsNullOrEmpty(selectedClassId) &&
                string.IsNullOrEmpty(selectedRelationshipId)))
            {
                if (GUILayout.Button("選択を削除", EditorStyles.toolbarButton, GUILayout.Width(76f)))
                {
                    DeleteSelected();
                }
            }
            GUILayout.FlexibleSpace();
            }
            finally { EditorGUILayout.EndHorizontal(); }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            try
            {
            EditorGUILayout.LabelField("生成モード", GUILayout.Width(62f));
            NormalizedGenerationMode();
            generationMode = (GenerationMode)EditorGUILayout.Popup(
                (int)generationMode,
                new string[] { "通常のC#", "Unity向けC#" },
                GUILayout.Width(120f));
            EditorGUILayout.LabelField("対象Unity", GUILayout.Width(62f));
            unityVersion = EditorGUILayout.TextField(unityVersion, GUILayout.Width(70f));
            bool newShowRules = GUILayout.Toggle(showRules, "コード規約",
                EditorStyles.toolbarButton, GUILayout.Width(76f));
            if (newShowRules != showRules) showRules = newShowRules;
            if (GUILayout.Button("C#コード生成", EditorStyles.toolbarButton, GUILayout.Width(96f)))
            {
                GeneratePreview();
            }
            GUILayout.Space(12f);
            if (GUILayout.Button("-", EditorStyles.toolbarButton, GUILayout.Width(24f)))
            {
                SetZoom(zoom * 0.85f);
            }
            EditorGUILayout.LabelField(Mathf.RoundToInt(zoom * 100f) + "%", GUILayout.Width(42f));
            if (GUILayout.Button("+", EditorStyles.toolbarButton, GUILayout.Width(24f)))
            {
                SetZoom(zoom * 1.18f);
            }
            if (GUILayout.Button("全体表示", EditorStyles.toolbarButton, GUILayout.Width(64f)))
            {
                FitView();
            }
            if (GUILayout.Button("表示リセット", EditorStyles.toolbarButton, GUILayout.Width(84f)))
            {
                zoom = 1f;
                pan = new Vector2(24f, 24f);
                Repaint();
            }
            GUILayout.FlexibleSpace();
            if (position.width >= 900f)
            {
                EditorGUILayout.LabelField(
                    "ドラッグ: 移動 / 空白ドラッグ: パン / ホイール: ズーム / Delete: 削除",
                    EditorStyles.miniLabel);
            }
            }
            finally { EditorGUILayout.EndHorizontal(); }
            if ((generationMode != previousMode ||
                 unityVersion != previousUnityVersion) &&
                Event.current.type != EventType.Layout)
            {
                SaveStateToEditorPrefs();
            }
        }

        private void SetZoom(float value)
        {
            float newZoom = Mathf.Clamp(value, 0.1f, 2.5f);
            if (lastCanvasRect.width > 10f && lastCanvasRect.height > 10f &&
                zoom > 0f)
            {
                Vector2 center = new Vector2(
                    lastCanvasRect.width * 0.5f, lastCanvasRect.height * 0.5f);
                Vector2 canvasPoint = (center - pan) / zoom;
                pan = center - canvasPoint * newZoom;
            }
            zoom = newZoom;
            Repaint();
        }

        private void FitView()
        {
            if (diagram.Classes.Count == 0)
            {
                zoom = 1f;
                pan = new Vector2(24f, 24f);
                Repaint();
                return;
            }
            if (lastCanvasRect.width < 10f || lastCanvasRect.height < 10f)
            {
                // Too small to fit; keep current pan/zoom untouched.
                Repaint();
                return;
            }
            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition cls = diagram.Classes[i];
                minX = Mathf.Min(minX, cls.X);
                minY = Mathf.Min(minY, cls.Y);
                maxX = Mathf.Max(maxX, cls.X + cls.Width);
                maxY = Mathf.Max(maxY, cls.Y + NodeHeight(cls));
            }
            float width = Mathf.Max(1f, maxX - minX);
            float height = Mathf.Max(1f, maxY - minY);
            zoom = Mathf.Clamp(
                Mathf.Min(Mathf.Max(10f, lastCanvasRect.width - 48f) / width,
                          Mathf.Max(10f, lastCanvasRect.height - 48f) / height),
                0.1f, 1.5f);
            pan = new Vector2(
                (lastCanvasRect.width - width * zoom) * 0.5f - minX * zoom,
                (lastCanvasRect.height - height * zoom) * 0.5f - minY * zoom);
            Repaint();
        }

        // ------------------------------------------------------------ canvas

        private void DrawCanvasArea(Rect rect)
        {
            lastCanvasRect = rect;
            if (pendingFitView && rect.width > 10f && rect.height > 10f)
            {
                pendingFitView = false;
                try { FitView(); }
                catch (Exception e)
                {
                    ReportDrawError("全体表示に失敗しました", e);
                }
            }

            try { HandleCanvasEvents(rect); }
            catch (Exception e)
            {
                ReportDrawError("キャンバス操作に失敗しました", e);
            }

            Color background = EditorGUIUtility.isProSkin
                ? new Color(0.16f, 0.16f, 0.16f)
                : new Color(0.92f, 0.92f, 0.92f);
            EditorGUI.DrawRect(rect, background);
            DrawGrid(rect);

            // BeginGroup (not BeginClip) so IMGUI controls drawn in
            // canvas-local coordinates (empty panel buttons, quick
            // bar, inline name field) receive mouse events correctly.
            GUI.BeginGroup(rect);
            try
            {
                for (int i = 0; i < diagram.Relationships.Count; i++)
                {
                    // A broken relationship must never stop nodes drawing.
                    try { DrawRelationship(diagram.Relationships[i]); }
                    catch (Exception e) { LogDrawErrorOnce(e); }
                }
                // Draw the selected node last so its card, ports and
                // quick actions stay in front of overlapping nodes.
                for (int i = 0; i < diagram.Classes.Count; i++)
                {
                    if (diagram.Classes[i].Id == selectedClassId) continue;
                    try { DrawNode(diagram.Classes[i]); }
                    catch (Exception e) { LogDrawErrorOnce(e); }
                }
                ClassDefinition selectedNode =
                    diagram.FindClass(selectedClassId);
                if (selectedNode != null)
                {
                    try { DrawNode(selectedNode); }
                    catch (Exception e) { LogDrawErrorOnce(e); }
                }
                if (diagram.Classes.Count == 0)
                {
                    try { DrawEmptyCanvasPanel(rect); }
                    catch (Exception e) { LogDrawErrorOnce(e); }
                }
                try { DrawGuiCanvasOverlay(rect); }
                catch (Exception e) { LogDrawErrorOnce(e); }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        // Report a draw-time exception on the status line and in the
        // Console, but only the first time each distinct error
        // occurs. A persistent exception must not overwrite the
        // status line every frame (hiding load warnings etc.), while
        // a different exception later must still be recorded.
        private void ReportDrawError(string context, Exception e)
        {
            if (!MarkDrawErrorReported(context, e)) return;
            statusMessage = context + ": " + e.Message;
            Debug.LogException(e);
        }

        private void LogDrawErrorOnce(Exception e)
        {
            if (!MarkDrawErrorReported("", e)) return;
            Debug.LogException(e);
        }

        private bool MarkDrawErrorReported(string context, Exception e)
        {
            string key = context + "|" + e.GetType().FullName + "|" +
                e.Message;
            if (reportedDrawErrors.Contains(key)) return false;
            // Cap the set so varying messages cannot flood the log.
            if (reportedDrawErrors.Count >= 100) return false;
            reportedDrawErrors.Add(key);
            return true;
        }

        private void DrawGrid(Rect rect)
        {
            float step = 24f * zoom;
            if (step < 8f) return;
            Color line = EditorGUIUtility.isProSkin
                ? new Color(1f, 1f, 1f, 0.05f)
                : new Color(0f, 0f, 0f, 0.06f);
            float offsetX = Mathf.Repeat(pan.x, step);
            float offsetY = Mathf.Repeat(pan.y, step);
            for (float x = rect.x + offsetX; x < rect.xMax; x += step)
            {
                EditorGUI.DrawRect(new Rect(x, rect.y, 1f, rect.height), line);
            }
            for (float y = rect.y + offsetY; y < rect.yMax; y += step)
            {
                EditorGUI.DrawRect(new Rect(rect.x, y, rect.width, 1f), line);
            }
        }

        private Vector2 ToScreen(Vector2 canvasPoint)
        {
            return pan + canvasPoint * zoom;
        }

        private Vector2 ToCanvas(Vector2 screenPoint, Rect rect)
        {
            return (screenPoint - rect.position - pan) / zoom;
        }

        private float NodeHeight(ClassDefinition cls)
        {
            int lines = MemberSummaryLines(cls).Count;
            return 52f + Mathf.Max(1, lines) * 17f + 10f;
        }

        private Rect NodeScreenRect(ClassDefinition cls)
        {
            Vector2 topLeft = ToScreen(new Vector2(cls.X, cls.Y));
            return new Rect(topLeft.x, topLeft.y, cls.Width * zoom, NodeHeight(cls) * zoom);
        }

        private List<string> MemberSummaryLines(ClassDefinition cls)
        {
            List<string> lines = new List<string>();
            if (cls.Kind == ClassKind.Enum)
            {
                for (int i = 0; i < cls.EnumValues.Count && lines.Count < 9; i++)
                {
                    lines.Add(cls.EnumValues[i]);
                }
                if (cls.EnumValues.Count > lines.Count)
                {
                    lines.Add("… 他 " +
                        (cls.EnumValues.Count - lines.Count) + " 件");
                }
                return lines;
            }
            for (int i = 0; i < cls.Fields.Count && lines.Count < 9; i++)
            {
                FieldDefinition f = cls.Fields[i];
                lines.Add(AccessSymbol(f.Access) + " " + f.Name + ": " + f.Type);
            }
            for (int i = 0; i < cls.Properties.Count && lines.Count < 9; i++)
            {
                PropertyDefinition p = cls.Properties[i];
                lines.Add(AccessSymbol(p.Access) + " " + p.Name + ": " + p.Type + " { }");
            }
            for (int i = 0; i < cls.Methods.Count && lines.Count < 9; i++)
            {
                MethodDefinition m = cls.Methods[i];
                lines.Add(AccessSymbol(m.Access) + " " + m.Name + "(): " + m.ReturnType);
            }
            int total = cls.Fields.Count + cls.Properties.Count + cls.Methods.Count;
            if (total > lines.Count)
            {
                lines.Add("… 他 " + (total - lines.Count) + " 件");
            }
            return lines;
        }

        private static string AccessSymbol(string access)
        {
            switch (DiagramSerializer.NormalizeAccess(access))
            {
                case "public": return "+";
                case "private": return "-";
                case "protected": return "#";
                default: return "~";
            }
        }

        private static Color HeaderColor(ClassKind kind)
        {
            switch (kind)
            {
                case ClassKind.AbstractClass: return new Color(0.42f, 0.32f, 0.62f);
                case ClassKind.Interface: return new Color(0.16f, 0.48f, 0.48f);
                case ClassKind.Enum: return new Color(0.68f, 0.42f, 0.16f);
                case ClassKind.Struct: return new Color(0.28f, 0.52f, 0.30f);
                default: return new Color(0.24f, 0.38f, 0.58f);
            }
        }

        private void DrawNode(ClassDefinition cls)
        {
            Rect rect = NodeScreenRect(cls);
            bool selected = cls.Id == selectedClassId;
            bool connectSource = cls.Id == connectSourceId;

            Color body = EditorGUIUtility.isProSkin
                ? new Color(0.22f, 0.22f, 0.22f)
                : Color.white;
            EditorGUI.DrawRect(rect, body);
            Rect header = new Rect(rect.x, rect.y, rect.width, 30f * zoom);
            EditorGUI.DrawRect(header, HeaderColor(cls.Kind));
            DrawRectOutline(rect, selected || connectSource
                ? new Color(1f, 0.62f, 0.15f)
                : new Color(0f, 0f, 0f, 0.55f), selected ? 2f : 1f);

            GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel);
            titleStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(13f * zoom), 9, 18);
            titleStyle.normal.textColor = Color.white;
            titleStyle.alignment = TextAnchor.MiddleLeft;
            GUI.Label(new Rect(rect.x + 8f, rect.y + 2f, rect.width - 16f, 20f * zoom),
                cls.Name, titleStyle);

            GUIStyle subStyle = new GUIStyle(EditorStyles.miniLabel);
            subStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(10f * zoom), 8, 14);
            subStyle.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            string stereotype = StereotypeText(cls);
            GUI.Label(new Rect(rect.x + 8f, rect.y + 18f * zoom, rect.width - 16f, 14f * zoom),
                stereotype, subStyle);

            GUIStyle memberStyle = new GUIStyle(EditorStyles.label);
            memberStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(11f * zoom), 8, 15);
            List<string> lines = MemberSummaryLines(cls);
            float y = rect.y + 38f * zoom;
            for (int i = 0; i < lines.Count; i++)
            {
                GUI.Label(new Rect(rect.x + 8f, y, rect.width - 16f, 17f * zoom),
                    lines[i], memberStyle);
                y += 17f * zoom;
            }
        }

        private static string StereotypeText(ClassDefinition cls)
        {
            string text;
            switch (cls.Kind)
            {
                case ClassKind.AbstractClass: text = "<<abstract>>"; break;
                case ClassKind.Interface: text = "<<interface>>"; break;
                case ClassKind.Enum: text = "<<enum>>"; break;
                case ClassKind.Struct: text = "<<struct>>"; break;
                default: text = "<<class>>"; break;
            }
            if (cls.UnityBase != UnityBaseKind.None)
            {
                text += "  " + cls.UnityBase;
            }
            if (!string.IsNullOrEmpty(cls.Namespace))
            {
                text += "  " + cls.Namespace;
            }
            return text;
        }

        private static void DrawRectOutline(Rect rect, Color color, float thickness)
        {
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        private void DrawRelationship(RelationshipDefinition rel)
        {
            ClassDefinition source = diagram.FindClass(rel.SourceId);
            ClassDefinition target = diagram.FindClass(rel.TargetId);
            if (source == null || target == null) return;

            Rect sourceRect = NodeScreenRect(source);
            Rect targetRect = NodeScreenRect(target);
            Vector2 from = sourceRect.center;
            Vector2 to = targetRect.center;
            Vector2 edgeFrom = RectEdgePoint(sourceRect, to);
            Vector2 edgeTo = RectEdgePoint(targetRect, from);
            bool selected = rel.Id == selectedRelationshipId;
            Color color = selected
                ? new Color(1f, 0.62f, 0.15f)
                : (EditorGUIUtility.isProSkin ? new Color(0.85f, 0.85f, 0.85f) : Color.black);

            Color previousHandlesColor = Handles.color;
            try
            {
            Handles.color = color;
            if (rel.Kind == RelationshipKind.Dependency ||
                rel.Kind == RelationshipKind.Realization)
            {
                Handles.DrawDottedLine(edgeFrom, edgeTo, 4f);
            }
            else
            {
                Handles.DrawAAPolyLine(selected ? 3f : 2f,
                    new Vector3[] { edgeFrom, edgeTo });
            }

            Vector2 direction = (edgeTo - edgeFrom).normalized;
            if (direction == Vector2.zero) direction = Vector2.right;
            Vector2 perpendicular = new Vector2(-direction.y, direction.x);

            if (rel.Kind == RelationshipKind.Inheritance ||
                rel.Kind == RelationshipKind.Realization)
            {
                // Hollow triangle at the target.
                Vector2 tip = edgeTo;
                Vector2 baseCenter = edgeTo - direction * 16f;
                Vector3[] triangle = new Vector3[]
                {
                    tip,
                    baseCenter + perpendicular * 8f,
                    baseCenter - perpendicular * 8f
                };
                Color fill = EditorGUIUtility.isProSkin
                    ? new Color(0.16f, 0.16f, 0.16f)
                    : new Color(0.92f, 0.92f, 0.92f);
                Handles.color = fill;
                Handles.DrawAAConvexPolygon(triangle);
                Handles.color = color;
                Handles.DrawAAPolyLine(2f, new Vector3[]
                {
                    triangle[0], triangle[1], triangle[2], triangle[0]
                });
            }
            else if (rel.Kind == RelationshipKind.Association ||
                     rel.Kind == RelationshipKind.Dependency)
            {
                Vector2 tip = edgeTo;
                Vector2 back = edgeTo - direction * 13f;
                Handles.DrawAAPolyLine(2f, new Vector3[]
                {
                    back + perpendicular * 6f, tip, back - perpendicular * 6f
                });
            }

            if (rel.Kind == RelationshipKind.Aggregation ||
                rel.Kind == RelationshipKind.Composition)
            {
                Vector2 tip = edgeFrom;
                Vector2 center = edgeFrom + direction * 10f;
                Vector2 back = edgeFrom + direction * 20f;
                Vector3[] diamond = new Vector3[]
                {
                    tip,
                    center + perpendicular * 7f,
                    back,
                    center - perpendicular * 7f
                };
                if (rel.Kind == RelationshipKind.Composition)
                {
                    Handles.color = color;
                    Handles.DrawAAConvexPolygon(diamond);
                }
                else
                {
                    Color fill = EditorGUIUtility.isProSkin
                        ? new Color(0.16f, 0.16f, 0.16f)
                        : new Color(0.92f, 0.92f, 0.92f);
                    Handles.color = fill;
                    Handles.DrawAAConvexPolygon(diamond);
                    Handles.color = color;
                    Handles.DrawAAPolyLine(2f, new Vector3[]
                    {
                        diamond[0], diamond[1], diamond[2], diamond[3], diamond[0]
                    });
                }
            }
            }
            finally
            {
                Handles.color = previousHandlesColor;
            }

            if (!string.IsNullOrEmpty(rel.Label))
            {
                Vector2 mid = (edgeFrom + edgeTo) * 0.5f;
                GUI.Label(new Rect(mid.x - 60f, mid.y - 18f, 120f, 16f),
                    rel.Label, EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static Vector2 RectEdgePoint(Rect rect, Vector2 toward)
        {
            Vector2 center = rect.center;
            Vector2 delta = toward - center;
            if (delta == Vector2.zero) return center;
            float scaleX = delta.x != 0f ? (rect.width * 0.5f) / Mathf.Abs(delta.x) : float.MaxValue;
            float scaleY = delta.y != 0f ? (rect.height * 0.5f) / Mathf.Abs(delta.y) : float.MaxValue;
            float scale = Mathf.Min(scaleX, scaleY);
            return center + delta * scale;
        }

        private void HandleCanvasEvents(Rect rect)
        {
            Event current = Event.current;
            if (current == null) return;

            // Direct canvas GUI (context menus, port drags, inline
            // editing, overlay controls) gets first chance at input.
            if (HandleGuiCanvasEvents(rect)) return;

            if (current.type == EventType.KeyDown &&
                GUIUtility.keyboardControl == 0)
            {
                if ((current.keyCode == KeyCode.Delete ||
                     current.keyCode == KeyCode.Backspace) &&
                    rect.Contains(current.mousePosition))
                {
                    DeleteSelected();
                    current.Use();
                    return;
                }
                if (current.keyCode == KeyCode.Escape && connectMode)
                {
                    connectMode = false;
                    connectSourceId = "";
                    statusMessage = "";
                    current.Use();
                    Repaint();
                    return;
                }
                bool command = current.control || current.command;
                if (command && current.keyCode == KeyCode.Z)
                {
                    if (current.shift) Redo();
                    else Undo();
                    current.Use();
                    return;
                }
                if (command && current.keyCode == KeyCode.Y)
                {
                    Redo();
                    current.Use();
                    return;
                }
            }

            if (!rect.Contains(current.mousePosition) &&
                current.type != EventType.MouseDrag &&
                current.type != EventType.MouseUp)
            {
                return;
            }

            Vector2 localMouse = current.mousePosition - rect.position;

            if (current.type == EventType.ScrollWheel && rect.Contains(current.mousePosition))
            {
                float oldZoom = zoom;
                float newZoom = Mathf.Clamp(
                    zoom * Mathf.Exp(-current.delta.y * 0.01f), 0.1f, 2.5f);
                Vector2 canvasPoint = (localMouse - pan) / oldZoom;
                zoom = newZoom;
                pan = localMouse - canvasPoint * newZoom;
                current.Use();
                Repaint();
                return;
            }

            if (current.type == EventType.MouseDown && rect.Contains(current.mousePosition))
            {
                GUI.FocusControl(null);
                if (current.button == 1 || current.button == 2)
                {
                    panning = true;
                    panStartMouse = current.mousePosition;
                    panStartValue = pan;
                    current.Use();
                    return;
                }
                if (current.button != 0) return;

                ClassDefinition hit = HitTestNode(localMouse);
                if (hit != null)
                {
                    selectedClassId = hit.Id;
                    selectedRelationshipId = "";
                    if (connectMode)
                    {
                        HandleConnectClick(hit);
                    }
                    else
                    {
                        draggingClassId = hit.Id;
                        dragOffset = ToCanvas(current.mousePosition, rect) -
                                     new Vector2(hit.X, hit.Y);
                        preDragSnapshot = DiagramSerializer.Serialize(diagram);
                        dragRecorded = false;
                    }
                    current.Use();
                    Repaint();
                    return;
                }

                RelationshipDefinition hitRel = HitTestRelationship(localMouse);
                if (hitRel != null && !connectMode)
                {
                    selectedRelationshipId = hitRel.Id;
                    selectedClassId = "";
                    current.Use();
                    Repaint();
                    return;
                }

                selectedClassId = "";
                selectedRelationshipId = "";
                panning = true;
                panStartMouse = current.mousePosition;
                panStartValue = pan;
                current.Use();
                Repaint();
                return;
            }

            if (current.type == EventType.MouseDrag)
            {
                if (!string.IsNullOrEmpty(draggingClassId))
                {
                    ClassDefinition cls = diagram.FindClass(draggingClassId);
                    if (cls != null)
                    {
                        if (!dragRecorded)
                        {
                            PushUndoSnapshot(preDragSnapshot);
                            dragRecorded = true;
                        }
                        Vector2 canvasPoint = ToCanvas(current.mousePosition, rect);
                        cls.X = canvasPoint.x - dragOffset.x;
                        cls.Y = canvasPoint.y - dragOffset.y;
                    }
                    current.Use();
                    Repaint();
                    return;
                }
                if (panning)
                {
                    pan = panStartValue + (current.mousePosition - panStartMouse);
                    current.Use();
                    Repaint();
                    return;
                }
            }

            if (current.type == EventType.MouseUp)
            {
                if (dragRecorded) SaveStateToEditorPrefs();
                draggingClassId = "";
                panning = false;
                dragRecorded = false;
            }
        }

        private ClassDefinition HitTestNode(Vector2 localMouse)
        {
            for (int i = diagram.Classes.Count - 1; i >= 0; i--)
            {
                if (NodeScreenRect(diagram.Classes[i]).Contains(localMouse))
                {
                    return diagram.Classes[i];
                }
            }
            return null;
        }

        private RelationshipDefinition HitTestRelationship(Vector2 localMouse)
        {
            for (int i = diagram.Relationships.Count - 1; i >= 0; i--)
            {
                RelationshipDefinition rel = diagram.Relationships[i];
                ClassDefinition source = diagram.FindClass(rel.SourceId);
                ClassDefinition target = diagram.FindClass(rel.TargetId);
                if (source == null || target == null) continue;
                Vector2 from = NodeScreenRect(source).center;
                Vector2 to = NodeScreenRect(target).center;
                if (DistanceToSegment(localMouse, from, to) < 7f) return rel;
            }
            return null;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared <= 0f) return Vector2.Distance(point, a);
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
            return Vector2.Distance(point, a + ab * t);
        }

        private void HandleConnectClick(ClassDefinition hit)
        {
            if (!string.IsNullOrEmpty(connectSourceId) &&
                diagram.FindClass(connectSourceId) == null)
            {
                connectSourceId = "";
            }
            if (string.IsNullOrEmpty(connectSourceId))
            {
                connectSourceId = hit.Id;
                statusMessage = "接続元: " + hit.Name + " — 接続先クラスをクリックしてください。";
                return;
            }
            if (connectSourceId == hit.Id)
            {
                connectSourceId = "";
                statusMessage = "接続元クラスをクリックし、次に接続先クラスをクリックしてください。";
                return;
            }
            RecordUndo();
            RelationshipDefinition rel = new RelationshipDefinition();
            rel.SourceId = connectSourceId;
            rel.TargetId = hit.Id;
            rel.Kind = pendingRelationshipKind;
            diagram.Relationships.Add(rel);
            selectedRelationshipId = rel.Id;
            selectedClassId = "";
            connectSourceId = "";
            statusMessage = "関係を作成しました。続けて作成できます（Escで終了）。";
            SaveStateToEditorPrefs();
        }

        // ------------------------------------------------------------ actions

        private void AddClass(ClassKind kind)
        {
            RecordUndo();
            ClassDefinition cls = new ClassDefinition();
            cls.Kind = kind;
            string baseName;
            switch (kind)
            {
                case ClassKind.Interface: baseName = "INewInterface"; break;
                case ClassKind.Enum: baseName = "NewEnum"; break;
                case ClassKind.Struct: baseName = "NewStruct"; break;
                case ClassKind.AbstractClass: baseName = "NewAbstractClass"; break;
                default: baseName = "NewClass"; break;
            }
            cls.Name = UniqueClassName(baseName);
            if (kind == ClassKind.Enum)
            {
                cls.EnumValues.Add("None");
            }
            bool canvasUsable = lastCanvasRect.width > 10f &&
                lastCanvasRect.height > 10f &&
                zoom > 0f && !float.IsNaN(zoom) && !float.IsInfinity(zoom);
            Vector2 center = canvasUsable
                ? (new Vector2(lastCanvasRect.width, lastCanvasRect.height) * 0.5f - pan) / zoom
                : new Vector2(200f, 160f);
            float cascade = (diagram.Classes.Count % 5) * 28f;
            cls.X = center.x - cls.Width * 0.5f + cascade;
            cls.Y = center.y - 60f + cascade;
            diagram.Classes.Add(cls);
            selectedClassId = cls.Id;
            selectedRelationshipId = "";
            showRules = false;
            EnsureNodeVisible(cls);
            statusMessage = cls.Name + " を追加しました。右パネルで編集できます。";
            SaveStateToEditorPrefs();
            Repaint();
        }

        private void EnsureNodeVisible(ClassDefinition cls)
        {
            // Sanitize only invalid values; a small canvas must not
            // reset the user's pan/zoom or move the new node.
            if (float.IsNaN(zoom) || float.IsInfinity(zoom) || zoom <= 0f) zoom = 1f;
            if (float.IsNaN(pan.x) || float.IsInfinity(pan.x)) pan.x = 24f;
            if (float.IsNaN(pan.y) || float.IsInfinity(pan.y)) pan.y = 24f;
            if (lastCanvasRect.width < 10f || lastCanvasRect.height < 10f)
            {
                return;
            }
            Rect node = NodeScreenRect(cls);
            bool visible = node.xMax > 0f && node.yMax > 0f &&
                           node.x < lastCanvasRect.width &&
                           node.y < lastCanvasRect.height;
            if (!visible)
            {
                pan = new Vector2(
                    lastCanvasRect.width * 0.5f - (cls.X + cls.Width * 0.5f) * zoom,
                    lastCanvasRect.height * 0.5f - (cls.Y + NodeHeight(cls) * 0.5f) * zoom);
            }
        }

        private string UniqueClassName(string baseName)
        {
            if (diagram.FindClassByName(baseName) == null) return baseName;
            int suffix = 2;
            while (diagram.FindClassByName(baseName + suffix) != null) suffix++;
            return baseName + suffix;
        }

        private void DeleteSelected()
        {
            if (!string.IsNullOrEmpty(selectedRelationshipId))
            {
                if (diagram.FindRelationship(selectedRelationshipId) == null)
                {
                    selectedRelationshipId = "";
                    statusMessage = "削除対象の関係が見つかりませんでした。";
                    Repaint();
                    return;
                }
                RecordUndo();
                diagram.Relationships.RemoveAll(
                    delegate (RelationshipDefinition rel) { return rel.Id == selectedRelationshipId; });
                selectedRelationshipId = "";
                statusMessage = "関係を削除しました。";
                SaveStateToEditorPrefs();
                Repaint();
                return;
            }
            if (!string.IsNullOrEmpty(selectedClassId))
            {
                if (diagram.FindClass(selectedClassId) == null)
                {
                    selectedClassId = "";
                    statusMessage = "削除対象のクラスが見つかりませんでした。";
                    Repaint();
                    return;
                }
                RecordUndo();
                string id = selectedClassId;
                diagram.Classes.RemoveAll(
                    delegate (ClassDefinition cls) { return cls.Id == id; });
                diagram.Relationships.RemoveAll(
                    delegate (RelationshipDefinition rel)
                    {
                        return rel.SourceId == id || rel.TargetId == id;
                    });
                if (connectSourceId == id) connectSourceId = "";
                selectedClassId = "";
                statusMessage = "クラスを削除しました。";
                SaveStateToEditorPrefs();
                Repaint();
            }
        }

        private void NewDiagram()
        {
            if (diagram.Classes.Count > 0 &&
                !EditorUtility.DisplayDialog("新規作成",
                    "現在のクラス図を破棄して新規作成しますか？（Undoで戻せます）",
                    "新規作成", "キャンセル"))
            {
                return;
            }
            RecordUndo();
            diagram = new ClassDiagram();
            diagramLoadFailed = false;
            diagramLoadNotice = "";
            selectedClassId = "";
            selectedRelationshipId = "";
            connectSourceId = "";
            enumTextBufferClassId = "";
            zoom = 1f;
            pan = new Vector2(24f, 24f);
            statusMessage = "新規クラス図を作成しました。";
            SaveStateToEditorPrefs();
            Repaint();
        }

        private void SaveDiagramJson()
        {
            string path = EditorUtility.SaveFilePanel(
                "クラス図を保存", Application.dataPath,
                SafeFileName(diagram.Name) + ".json",
                "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, DiagramSerializer.Serialize(diagram),
                    new UTF8Encoding(false));
                statusMessage = "JSONを保存しました: " + path;
                if (path.Replace('\\', '/').Contains("/Assets/"))
                {
                    AssetDatabase.Refresh();
                }
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("保存エラー", e.Message, "OK");
            }
        }

        private static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "ClassDiagram";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool bad = c < 32 || c == 127 ||
                           c == '/' || c == '\\' || c == ':' ||
                           c == '*' || c == '?' || c == '"' ||
                           c == '<' || c == '>' || c == '|';
                if (!bad)
                {
                    for (int j = 0; j < invalid.Length; j++)
                    {
                        if (c == invalid[j]) { bad = true; break; }
                    }
                }
                builder.Append(bad ? '_' : c);
            }
            string result = builder.ToString().Trim().Trim('.', ' ');
            if (result.Length > 100)
            {
                int cut = 100;
                // Never split a surrogate pair at the cut point.
                if (char.IsHighSurrogate(result[cut - 1])) cut--;
                result = result.Substring(0, cut).Trim('.', ' ');
            }
            if (result.Length == 0) return "ClassDiagram";
            string baseName = result;
            int dot = baseName.IndexOf('.');
            if (dot >= 0) baseName = baseName.Substring(0, dot);
            // "CON .txt" is still the reserved device name on Windows.
            string upper = baseName.TrimEnd('.', ' ').ToUpperInvariant();
            string[] reserved = new string[]
            {
                "CON", "PRN", "AUX", "NUL",
                "COM1", "COM2", "COM3", "COM4", "COM5",
                "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5",
                "LPT6", "LPT7", "LPT8", "LPT9"
            };
            for (int i = 0; i < reserved.Length; i++)
            {
                if (upper == reserved[i]) { result = "_" + result; break; }
            }
            return result;
        }

        private void LoadDiagramJson()
        {
            string path = EditorUtility.OpenFilePanel(
                "クラス図JSONを開く", Application.dataPath, "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                ClassDiagram loaded = DiagramSerializer.Deserialize(json);
                if (loaded.Classes.Count == 0 && diagram.Classes.Count > 0 &&
                    !EditorUtility.DisplayDialog("クラス0件のJSON",
                        "読み込むJSONにはクラスが含まれていません。" +
                        "現在のクラス図（クラス " + diagram.Classes.Count +
                        " 件）を置き換えますか？（Undoで戻せます）",
                        "置き換える", "キャンセル"))
                {
                    return;
                }
                RecordUndo();
                NormalizeDiagramEnums(loaded);
                diagram = loaded;
                diagramLoadFailed = false;
                diagramLoadNotice = "";
                selectedClassId = "";
                selectedRelationshipId = "";
                connectSourceId = "";
                enumTextBufferClassId = "";
                statusMessage = "JSONを読み込みました: " + Path.GetFileName(path) +
                    "（クラス " + diagram.Classes.Count + " 件、関係 " +
                    diagram.Relationships.Count + " 件）";
                if (diagram.LoadWarnings != null && diagram.LoadWarnings.Count > 0)
                {
                    statusMessage += " 警告: " +
                        string.Join(" / ", diagram.LoadWarnings.ToArray());
                }
                string enumWarning = TakeEnumCorrectionWarning();
                if (enumWarning.Length > 0)
                    statusMessage += " 警告: " + enumWarning;
                pendingFitView = diagram.Classes.Count > 0;
                SaveStateToEditorPrefs();
                try { FitView(); }
                catch (Exception e) { LogDrawErrorOnce(e); }
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("読み込みエラー",
                    "JSONを読み込めませんでした。\n" + e.Message, "OK");
            }
            Repaint();
        }

        // ------------------------------------------------------------ side panel

        private void DrawSidePanel(Rect rect)
        {
            EditorGUILayout.BeginVertical(
                GUILayout.Width(rect.width), GUILayout.Height(rect.height));
            try
            {
                if (showRules)
                {
                    string rulesBefore = null;
                    try
                    {
                        rulesBefore = CodingRuleSerializer.Serialize(
                            ruleSets, ruleConflictResolutions);
                    }
                    catch (Exception e)
                    {
                        ReportDrawError("規約の保存確認に失敗しました", e);
                    }
                    try { DrawRulesPanel(); }
                    catch { rulesBackupJustSet = false; throw; }
                    if (rulesBefore != null)
                    {
                        try
                        {
                            string rulesAfter = CodingRuleSerializer.Serialize(
                                ruleSets, ruleConflictResolutions);
                            if (rulesBefore != rulesAfter &&
                                Event.current.type != EventType.Layout)
                            {
                                // Any edit / import / delete makes the
                                // pre-load backup stale; only the load
                                // and restore actions themselves may
                                // (re)set it.
                                if (!rulesBackupJustSet)
                                    rulesBackupJson = "";
                                SaveStateToEditorPrefs();
                            }
                        }
                        catch (Exception e)
                        {
                            ReportDrawError("規約の保存確認に失敗しました", e);
                        }
                    }
                    rulesBackupJustSet = false;
                }
                else
                {
                    string before = null;
                    try { before = DiagramSerializer.Serialize(diagram); }
                    catch (Exception e)
                    {
                        ReportDrawError("クラス図の保存確認に失敗しました", e);
                    }
                    inspectorScroll = EditorGUILayout.BeginScrollView(
                        inspectorScroll, GUILayout.ExpandHeight(true));
                    try { DrawInspector(); }
                    finally { EditorGUILayout.EndScrollView(); }
                    if (before != null)
                    {
                        try
                        {
                            string after = DiagramSerializer.Serialize(diagram);
                            if (before != after &&
                                Event.current.type != EventType.Layout)
                            {
                                PushUndoSnapshot(before);
                                SaveStateToEditorPrefs();
                            }
                        }
                        catch (Exception e)
                        {
                            ReportDrawError("クラス図の保存確認に失敗しました", e);
                        }
                    }
                }
            }
            finally
            {
                EditorGUILayout.EndVertical();
            }
        }

        private void DrawInspector()
        {
            RelationshipDefinition rel = diagram.FindRelationship(selectedRelationshipId);
            if (rel != null)
            {
                DrawRelationshipInspector(rel);
                return;
            }
            ClassDefinition cls = diagram.FindClass(selectedClassId);
            if (cls == null)
            {
                EditorGUILayout.LabelField("クラス図", EditorStyles.boldLabel);
                diagram.Name = EditorGUILayout.TextField("図の名前", diagram.Name);
                EditorGUILayout.LabelField("クラス数", diagram.Classes.Count.ToString());
                EditorGUILayout.LabelField("関係数", diagram.Relationships.Count.ToString());
                EditorGUILayout.Space();
                EditorGUILayout.HelpBox(
                    "クラスを選択すると、ここでクラス情報・メンバー・Unity設定を編集できます。" +
                    "関係線を選択すると、接続元・接続先・種類を変更できます。",
                    MessageType.Info);
                return;
            }
            DrawClassInspector(cls);
        }

        private void DrawRelationshipInspector(RelationshipDefinition rel)
        {
            EditorGUILayout.LabelField("関係", EditorStyles.boldLabel);
            rel.Kind = (RelationshipKind)NormalizeEnumIndex(
                (int)rel.Kind, RelationshipOptions.Length,
                (int)RelationshipKind.Association);
            ReportEnumCorrections();
            rel.Kind = (RelationshipKind)EditorGUILayout.Popup(
                "種類", (int)rel.Kind, RelationshipOptions);

            int sourceIndex = -1;
            int targetIndex = -1;
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                if (diagram.Classes[i].Id == rel.SourceId) sourceIndex = i;
                if (diagram.Classes[i].Id == rel.TargetId) targetIndex = i;
            }
            if (sourceIndex < 0 || targetIndex < 0)
            {
                EditorGUILayout.HelpBox(
                    "接続元または接続先のクラスが見つかりません。" +
                    "表示だけでは結び直しません。必要な場合は下で選び直してください。",
                    MessageType.Warning);
            }
            int newSource = DrawEndpointPopup("接続元", sourceIndex, rel.SourceId);
            int newTarget = DrawEndpointPopup("接続先", targetIndex, rel.TargetId);
            bool sourceChanged = newSource >= 0 && newSource != sourceIndex;
            bool targetChanged = newTarget >= 0 && newTarget != targetIndex;
            if (sourceChanged || targetChanged)
            {
                int effectiveSource = sourceChanged ? newSource : sourceIndex;
                int effectiveTarget = targetChanged ? newTarget : targetIndex;
                if (effectiveSource >= 0 && effectiveTarget >= 0 &&
                    effectiveSource == effectiveTarget)
                {
                    EditorGUILayout.HelpBox(
                        "接続元と接続先に同じクラスは指定できません。",
                        MessageType.Warning);
                }
                else
                {
                    if (sourceChanged) rel.SourceId = diagram.Classes[newSource].Id;
                    if (targetChanged) rel.TargetId = diagram.Classes[newTarget].Id;
                }
            }
            rel.Label = EditorGUILayout.TextField("ラベル", rel.Label);
            EditorGUILayout.Space();
            if (GUILayout.Button("この関係を削除"))
            {
                DeleteSelected();
            }
        }

        // Returns class index, or -1 when the (missing) placeholder
        // stays selected. Never rebinds on display alone.
        private int DrawEndpointPopup(string label, int currentIndex, string currentId)
        {
            bool missing = currentIndex < 0;
            int offset = missing ? 1 : 0;
            string[] names = new string[diagram.Classes.Count + offset];
            if (missing)
            {
                names[0] = "(見つかりません: " +
                    PopupDisplayName(currentId ?? "") + ")";
            }
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                names[i + offset] = PopupDisplayName(diagram.Classes[i].Name);
            }
            int selected = EditorGUILayout.Popup(
                label, missing ? 0 : currentIndex, names);
            if (missing && selected == 0) return -1;
            return selected - offset;
        }

        // Access popup that preserves unknown current values instead
        // of overwriting them with "public" on display.
        private static string DrawAccessPopup(string label, string current)
        {
            string value = current ?? "";
            List<string> options = new List<string>(AccessOptions);
            int index = options.IndexOf(value);
            if (index < 0)
            {
                options.Add(value);
                index = options.Count - 1;
            }
            string[] display = new string[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                display[i] = options[i].Length == 0
                    ? "(未設定)" : PopupDisplayName(options[i]);
            }
            int selected = EditorGUILayout.Popup(label, index, display);
            if (selected < 0 || selected >= options.Count) return value;
            return options[selected];
        }

        private static string DrawSetterPopup(string current)
        {
            string value = current ?? "";
            List<string> options = new List<string>
            {
                "", "set", "private set", "protected set",
                "internal set", "protected internal set",
                "private protected set"
            };
            int index = options.IndexOf(value);
            if (index < 0)
            {
                options.Add(value);
                index = options.Count - 1;
            }
            string[] display = new string[options.Count];
            for (int i = 0; i < options.Count; i++)
            {
                display[i] = options[i].Length == 0
                    ? "なし" : PopupDisplayName(options[i]);
            }
            int selected = EditorGUILayout.Popup("set", index, display);
            if (selected < 0 || selected >= options.Count) return value;
            return options[selected];
        }

        private void DrawClassInspector(ClassDefinition cls)
        {
            EditorGUILayout.LabelField("クラス情報", EditorStyles.boldLabel);
            cls.Name = EditorGUILayout.TextField("クラス名", cls.Name);
            cls.Namespace = EditorGUILayout.TextField("名前空間", cls.Namespace);
            cls.Access = DrawAccessPopup("アクセス修飾子", cls.Access);
            cls.Kind = (ClassKind)NormalizeEnumIndex(
                (int)cls.Kind, KindOptions.Length, (int)ClassKind.Class);
            ReportEnumCorrections();
            cls.Kind = (ClassKind)EditorGUILayout.Popup(
                "種類", (int)cls.Kind, KindOptions);
            bool canHaveClassModifiers = cls.Kind == ClassKind.Class;
            using (new EditorGUI.DisabledScope(!canHaveClassModifiers))
            {
                EditorGUILayout.BeginHorizontal();
                try
                {
                    cls.IsSealed = EditorGUILayout.ToggleLeft(
                        "sealed", cls.IsSealed);
                    cls.IsStatic = EditorGUILayout.ToggleLeft(
                        "static", cls.IsStatic);
                }
                finally { EditorGUILayout.EndHorizontal(); }
            }
            if (!canHaveClassModifiers && (cls.IsSealed || cls.IsStatic))
            {
                EditorGUILayout.HelpBox(
                    "sealed / static は通常のクラスでのみ使用できます。" +
                    "生成時に無視されます。",
                    MessageType.Warning);
            }
            else if (cls.IsSealed && cls.IsStatic)
            {
                EditorGUILayout.HelpBox(
                    "sealedとstaticは併記できないため、生成時はstaticを優先し" +
                    "sealedを省略します（staticクラスは暗黙にsealedです）。",
                    MessageType.Warning);
            }
            else if (cls.IsStatic &&
                     (!string.IsNullOrEmpty(cls.BaseClass) ||
                      !string.IsNullOrEmpty(cls.Interfaces) ||
                      cls.UnityBase != UnityBaseKind.None))
            {
                EditorGUILayout.HelpBox(
                    "staticクラスは継承元・実装インターフェース・Unity基底クラスを" +
                    "持てないため、生成時にそれらを省略します。",
                    MessageType.Warning);
            }
            cls.BaseClass = EditorGUILayout.TextField("継承元", cls.BaseClass);
            cls.Interfaces = EditorGUILayout.TextField("実装インターフェース", cls.Interfaces);
            EditorGUILayout.LabelField("※インターフェースはカンマ区切り", EditorStyles.miniLabel);

            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                if (diagram.Classes[i].Id != cls.Id && diagram.Classes[i].Name == cls.Name)
                {
                    EditorGUILayout.HelpBox(
                        "同名のクラスが存在します。生成時に警告とファイル名の重複回避が行われますが、" +
                        "型名の重複自体はコンパイルエラーになります。",
                        MessageType.Warning);
                    break;
                }
            }

            EditorGUILayout.Space();
            DrawUnityClassSettings(cls);

            EditorGUILayout.Space();
            if (cls.Kind == ClassKind.Enum)
            {
                DrawEnumValuesEditor(cls);
            }
            else
            {
                DrawMembersEditor(cls);
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("このクラスを削除"))
            {
                DeleteSelected();
            }
        }

        private void DrawUnityClassSettings(ClassDefinition cls)
        {
            EditorGUILayout.LabelField("Unity設定", EditorStyles.boldLabel);
            bool canHaveUnityBase = cls.Kind == ClassKind.Class ||
                                    cls.Kind == ClassKind.AbstractClass;
            using (new EditorGUI.DisabledScope(!canHaveUnityBase))
            {
                cls.UnityBase = (UnityBaseKind)NormalizeEnumIndex(
                    (int)cls.UnityBase, UnityBaseOptions.Length,
                    (int)UnityBaseKind.None);
                ReportEnumCorrections();
                cls.UnityBase = (UnityBaseKind)EditorGUILayout.Popup(
                    "Unity基底クラス", (int)cls.UnityBase, UnityBaseOptions);
            }
            if (!canHaveUnityBase && cls.UnityBase != UnityBaseKind.None)
            {
                EditorGUILayout.HelpBox(
                    "この種類にはUnity基底クラスを設定できません。生成時に無視されます。",
                    MessageType.Warning);
            }

            showUnityAttributes = EditorGUILayout.Foldout(
                showUnityAttributes, "クラス属性", true);
            if (showUnityAttributes)
            {
                EditorGUI.indentLevel++;
                try
                {
                    using (new EditorGUI.DisabledScope(cls.UnityBase != UnityBaseKind.MonoBehaviour))
                    {
                        cls.RequireComponent = EditorGUILayout.TextField(
                            "RequireComponent (型名)", cls.RequireComponent);
                        cls.DisallowMultipleComponent = EditorGUILayout.Toggle(
                            "DisallowMultipleComponent", cls.DisallowMultipleComponent);
                        cls.AddComponentMenu = EditorGUILayout.TextField(
                            "AddComponentMenu", cls.AddComponentMenu);
                    }
                    using (new EditorGUI.DisabledScope(cls.UnityBase != UnityBaseKind.ScriptableObject))
                    {
                        cls.CreateAssetMenu = EditorGUILayout.Toggle(
                            "CreateAssetMenu", cls.CreateAssetMenu);
                        if (cls.CreateAssetMenu)
                        {
                            cls.CreateAssetMenuName = EditorGUILayout.TextField(
                                "  menuName", cls.CreateAssetMenuName);
                            cls.CreateAssetMenuFileName = EditorGUILayout.TextField(
                                "  fileName", cls.CreateAssetMenuFileName);
                        }
                    }
                }
                finally { EditorGUI.indentLevel--; }
            }

            showLifecycle = EditorGUILayout.Foldout(
                showLifecycle, "ライフサイクル関数", true);
            if (showLifecycle)
            {
                EditorGUI.indentLevel++;
                try
                {
                    if (cls.UnityBase == UnityBaseKind.None)
                    {
                        EditorGUILayout.HelpBox(
                            "MonoBehaviour / ScriptableObject を選択すると、" +
                            "使用可能なライフサイクル関数を選択できます。",
                            MessageType.Info);
                    }
                    else
                    {
                        if (cls.UnityBase == UnityBaseKind.MonoBehaviour &&
                            GUILayout.Button("推奨セット (Awake / Start / Update) を追加"))
                        {
                            AddLifecycle(cls, "Awake");
                            AddLifecycle(cls, "Start");
                            AddLifecycle(cls, "Update");
                        }
                        for (int i = 0; i < UnityLifecycle.All.Length; i++)
                        {
                            LifecycleDefinition lifecycle = UnityLifecycle.All[i];
                            if (!lifecycle.AllowedFor(cls.UnityBase)) continue;
                            bool selected = cls.LifecycleMethods.Contains(lifecycle.Name);
                            string label = lifecycle.Name + "(" + lifecycle.Parameters + ")";
                            bool newSelected = EditorGUILayout.ToggleLeft(label, selected);
                            if (newSelected && !selected) AddLifecycle(cls, lifecycle.Name);
                            if (!newSelected && selected) cls.LifecycleMethods.Remove(lifecycle.Name);
                        }
                    }
                }
                finally { EditorGUI.indentLevel--; }
            }
        }

        private static void AddLifecycle(ClassDefinition cls, string name)
        {
            if (!cls.LifecycleMethods.Contains(name)) cls.LifecycleMethods.Add(name);
        }

        private void DrawEnumValuesEditor(ClassDefinition cls)
        {
            EditorGUILayout.LabelField("列挙値（1行に1つ、値指定は Name = 1 形式）",
                EditorStyles.boldLabel);
            if (enumTextBufferClassId != cls.Id)
            {
                enumTextBufferClassId = cls.Id;
                enumTextBuffer = string.Join("\n", cls.EnumValues.ToArray());
            }
            string newText = EditorGUILayout.TextArea(
                enumTextBuffer, GUILayout.Height(140f));
            if (newText != enumTextBuffer)
            {
                // Apply immediately so switching classes never loses edits.
                enumTextBuffer = newText;
                List<string> values = new List<string>();
                string[] lines = enumTextBuffer.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim().TrimEnd(',');
                    if (line.Length > 0) values.Add(line);
                }
                cls.EnumValues = values;
            }
            EditorGUILayout.LabelField("入力は即時反映されます。",
                EditorStyles.miniLabel);
        }

        private void DrawMembersEditor(ClassDefinition cls)
        {
            EditorGUILayout.LabelField("メンバー", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            try
            {
            if (cls.Kind != ClassKind.Interface && GUILayout.Button("+ フィールド"))
            {
                FieldDefinition field = new FieldDefinition();
                field.Name = UniqueMemberName(cls, "field");
                cls.Fields.Add(field);
                expandedMembers.Add(MemberKey(cls, field.Id));
            }
            if (GUILayout.Button("+ プロパティ"))
            {
                PropertyDefinition property = new PropertyDefinition();
                property.Name = UniqueMemberName(cls, "Property");
                cls.Properties.Add(property);
                expandedMembers.Add(MemberKey(cls, property.Id));
            }
            if (GUILayout.Button("+ メソッド"))
            {
                MethodDefinition method = new MethodDefinition();
                method.Name = UniqueMemberName(cls, "Method");
                cls.Methods.Add(method);
                expandedMembers.Add(MemberKey(cls, method.Id));
            }
            }
            finally { EditorGUILayout.EndHorizontal(); }

            for (int i = 0; i < cls.Fields.Count; i++)
            {
                if (DrawFieldEditor(cls, cls.Fields[i]))
                {
                    cls.Fields.RemoveAt(i);
                    break;
                }
            }
            for (int i = 0; i < cls.Properties.Count; i++)
            {
                if (DrawPropertyEditor(cls, cls.Properties[i]))
                {
                    cls.Properties.RemoveAt(i);
                    break;
                }
            }
            for (int i = 0; i < cls.Methods.Count; i++)
            {
                if (DrawMethodEditor(cls, cls.Methods[i]))
                {
                    cls.Methods.RemoveAt(i);
                    break;
                }
            }
        }

        private static string UniqueMemberName(ClassDefinition cls, string baseName)
        {
            HashSet<string> used = new HashSet<string>();
            for (int i = 0; i < cls.Fields.Count; i++) used.Add(cls.Fields[i].Name);
            for (int i = 0; i < cls.Properties.Count; i++) used.Add(cls.Properties[i].Name);
            for (int i = 0; i < cls.Methods.Count; i++) used.Add(cls.Methods[i].Name);
            if (!used.Contains(baseName)) return baseName;
            int suffix = 2;
            while (used.Contains(baseName + suffix)) suffix++;
            return baseName + suffix;
        }

        // Member ids are only unique within a class, so the expanded
        // state is keyed by class id + member id.
        private static string MemberKey(ClassDefinition cls, string memberId)
        {
            return (cls != null ? cls.Id : "") + "\n" + (memberId ?? "");
        }

        private bool MemberHeader(string key, string title)
        {
            bool expanded = expandedMembers.Contains(key);
            bool delete;
            EditorGUILayout.BeginHorizontal();
            try
            {
                bool newExpanded = EditorGUILayout.Foldout(expanded, title, true);
                if (newExpanded && !expanded) expandedMembers.Add(key);
                if (!newExpanded && expanded) expandedMembers.Remove(key);
                delete = GUILayout.Button("削除", GUILayout.Width(44f));
            }
            finally { EditorGUILayout.EndHorizontal(); }
            return delete;
        }

        private bool DrawFieldEditor(ClassDefinition cls, FieldDefinition field)
        {
            bool delete;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            try
            {
            delete = MemberHeader(MemberKey(cls, field.Id),
                "フィールド: " + field.Name);
            if (expandedMembers.Contains(MemberKey(cls, field.Id)))
            {
                field.Name = EditorGUILayout.TextField("名前", field.Name);
                field.Type = EditorGUILayout.TextField("型", field.Type);
                field.Access = DrawAccessPopup("アクセス修飾子", field.Access);
                EditorGUILayout.BeginHorizontal();
                try
                {
                field.IsStatic = EditorGUILayout.ToggleLeft("static", field.IsStatic);
                field.IsReadonly = EditorGUILayout.ToggleLeft("readonly", field.IsReadonly);
                field.IsConst = EditorGUILayout.ToggleLeft("const", field.IsConst);
                }
                finally { EditorGUILayout.EndHorizontal(); }
                field.DefaultValue = EditorGUILayout.TextField("初期値", field.DefaultValue);

                EditorGUILayout.LabelField("Unity属性", EditorStyles.miniBoldLabel);
                field.SerializeField = EditorGUILayout.Toggle(
                    "SerializeField", field.SerializeField);
                field.SerializeReference = EditorGUILayout.Toggle(
                    "SerializeReference", field.SerializeReference);
                field.Header = EditorGUILayout.TextField("Header", field.Header);
                field.Tooltip = EditorGUILayout.TextField("Tooltip", field.Tooltip);
                field.RangeEnabled = EditorGUILayout.Toggle("Range", field.RangeEnabled);
                if (field.RangeEnabled)
                {
                    EditorGUILayout.BeginHorizontal();
                    try
                    {
                    field.RangeMin = EditorGUILayout.TextField("  min", field.RangeMin);
                    field.RangeMax = EditorGUILayout.TextField("max", field.RangeMax);
                    }
                    finally { EditorGUILayout.EndHorizontal(); }
                }
                field.MinEnabled = EditorGUILayout.Toggle("Min", field.MinEnabled);
                if (field.MinEnabled)
                {
                    field.MinValue = EditorGUILayout.TextField("  min値", field.MinValue);
                }
                field.HideInInspector = EditorGUILayout.Toggle(
                    "HideInInspector", field.HideInInspector);
            }
            }
            finally { EditorGUILayout.EndVertical(); }
            return delete;
        }

        private bool DrawPropertyEditor(ClassDefinition cls, PropertyDefinition property)
        {
            bool delete;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            try
            {
            delete = MemberHeader(MemberKey(cls, property.Id),
                "プロパティ: " + property.Name);
            if (expandedMembers.Contains(MemberKey(cls, property.Id)))
            {
                property.Name = EditorGUILayout.TextField("名前", property.Name);
                property.Type = EditorGUILayout.TextField("型", property.Type);
                property.Access = DrawAccessPopup("アクセス修飾子", property.Access);
                EditorGUILayout.BeginHorizontal();
                try
                {
                property.IsStatic = EditorGUILayout.ToggleLeft("static", property.IsStatic);
                property.IsVirtual = EditorGUILayout.ToggleLeft("virtual", property.IsVirtual);
                property.IsOverride = EditorGUILayout.ToggleLeft("override", property.IsOverride);
                property.IsAbstract = EditorGUILayout.ToggleLeft("abstract", property.IsAbstract);
                }
                finally { EditorGUILayout.EndHorizontal(); }
                property.HasGetter = EditorGUILayout.Toggle("get", property.HasGetter);
                property.Setter = DrawSetterPopup(property.Setter);
            }
            }
            finally { EditorGUILayout.EndVertical(); }
            return delete;
        }

        private bool DrawMethodEditor(ClassDefinition cls, MethodDefinition method)
        {
            bool delete;
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            try
            {
            delete = MemberHeader(MemberKey(cls, method.Id),
                "メソッド: " + method.Name);
            if (expandedMembers.Contains(MemberKey(cls, method.Id)))
            {
                method.Name = EditorGUILayout.TextField("名前", method.Name);
                method.ReturnType = EditorGUILayout.TextField("戻り値の型", method.ReturnType);
                method.Access = DrawAccessPopup("アクセス修飾子", method.Access);
                EditorGUILayout.BeginHorizontal();
                try
                {
                method.IsStatic = EditorGUILayout.ToggleLeft("static", method.IsStatic);
                method.IsVirtual = EditorGUILayout.ToggleLeft("virtual", method.IsVirtual);
                method.IsOverride = EditorGUILayout.ToggleLeft("override", method.IsOverride);
                method.IsAbstract = EditorGUILayout.ToggleLeft("abstract", method.IsAbstract);
                }
                finally { EditorGUILayout.EndHorizontal(); }
                string parameterText = DiagramSerializer.ParameterText(method.Parameters);
                string newParameterText = EditorGUILayout.DelayedTextField(
                    "引数 (例: int count, string name)", parameterText);
                if (newParameterText != parameterText)
                {
                    method.Parameters = DiagramSerializer.ParseParameterText(newParameterText);
                }
                method.IsCoroutine = EditorGUILayout.Toggle(
                    "Coroutine (IEnumerator)", method.IsCoroutine);
                method.ContextMenu = EditorGUILayout.TextField(
                    "ContextMenu (空で無効)", method.ContextMenu);
            }
            }
            finally { EditorGUILayout.EndVertical(); }
            return delete;
        }
    }
}
