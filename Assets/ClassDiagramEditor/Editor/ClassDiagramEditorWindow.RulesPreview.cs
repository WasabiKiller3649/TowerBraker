using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ClassDiagramEditor.Core;
using UnityEditor;
using UnityEngine;

namespace ClassDiagramEditor.Editor
{
    /// <summary>Coding-rule management panel and code generation preview.</summary>
    public sealed partial class ClassDiagramEditorWindow
    {
        private bool showRules;
        private List<CodingRuleSet> ruleSets = new List<CodingRuleSet>();
        // Per-item conflict choices (rule key -> chosen set id), shared
        // with the HTML tool through the coding-rules JSON.
        private Dictionary<string, string> ruleConflictResolutions =
            new Dictionary<string, string>();
        private int selectedRuleSetIndex = -1;
        private Vector2 rulesScroll;
        private bool showOriginalText;

        private bool showPreview;
        private GenerationResult lastResult;
        private int selectedFileIndex;
        private Vector2 fileListScroll;
        private Vector2 codeScroll;
        private Vector2 warningsScroll;
        // Serialized rules from before the last rules-JSON load,
        // so a mistaken load can be undone from the rules panel.
        private string rulesBackupJson = "";
        // Set by the load/restore actions so the generic rules-change
        // detection in the side panel does not immediately invalidate
        // the backup those actions just created.
        private bool rulesBackupJustSet;
        // Signature of the inputs (diagram + rules + mode + Unity
        // version) that produced lastResult; used to detect a stale
        // preview after edits.
        private string lastResultSignature = "";
        private bool previewStale;

        // ------------------------------------------------------------ rules

        private void DrawRulesPanel()
        {
            EditorGUILayout.LabelField("コード規約", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            try
            {
                if (GUILayout.Button("MD/PDFを読み込む"))
                {
                    ImportCodingRuleFile();
                }
                if (GUILayout.Button("規約JSON保存"))
                {
                    SaveRuleSets();
                }
                if (GUILayout.Button("規約JSON読込"))
                {
                    LoadRuleSets();
                }
            }
            finally { EditorGUILayout.EndHorizontal(); }
            if (!string.IsNullOrEmpty(rulesBackupJson) &&
                GUILayout.Button("直前の規約に戻す"))
            {
                RestoreRulesBackup();
            }
            EditorGUILayout.HelpBox(
                "解析はすべてローカルで完結します。外部サーバーや外部AIへ送信しません。" +
                "構造化できなかった項目は「未構造化」として無効状態で保持され、推測では適用されません。",
                MessageType.Info);

            List<string> conflicts = new List<string>();
            try
            {
                ResolvedRules resolved = ResolvedRules.Build(
                    ruleSets, ruleConflictResolutions);
                if (resolved != null && resolved.Conflicts != null)
                {
                    conflicts = resolved.Conflicts;
                }
            }
            catch (Exception e)
            {
                ReportDrawError("規約の競合確認に失敗しました", e);
            }

            if (ruleSets.Count == 0)
            {
                rulesScroll = EditorGUILayout.BeginScrollView(
                    rulesScroll, GUILayout.ExpandHeight(true));
                try
                {
                    for (int i = 0; i < conflicts.Count; i++)
                    {
                        EditorGUILayout.HelpBox(conflicts[i], MessageType.Warning);
                    }
                    EditorGUILayout.LabelField("規約はまだ読み込まれていません。");
                }
                finally { EditorGUILayout.EndScrollView(); }
                return;
            }

            string[] names = new string[ruleSets.Count];
            for (int i = 0; i < ruleSets.Count; i++)
            {
                names[i] = PopupDisplayName(
                    (ruleSets[i].Enabled ? "" : "(無効) ") + ruleSets[i].Name);
            }
            if (selectedRuleSetIndex < 0 || selectedRuleSetIndex >= ruleSets.Count)
            {
                selectedRuleSetIndex = 0;
            }
            selectedRuleSetIndex = EditorGUILayout.Popup(
                "規約セット", selectedRuleSetIndex, names);
            CodingRuleSet set = ruleSets[selectedRuleSetIndex];

            rulesScroll = EditorGUILayout.BeginScrollView(
                rulesScroll, GUILayout.ExpandHeight(true));
            try
            {
                // Conflict warnings live inside the scroll view so the
                // priority field below stays reachable.
                for (int i = 0; i < conflicts.Count; i++)
                {
                    EditorGUILayout.HelpBox(conflicts[i], MessageType.Warning);
                }
                set.Name = EditorGUILayout.TextField("名前", set.Name);
                EditorGUILayout.LabelField("元ファイル",
                    string.IsNullOrEmpty(set.SourceFile) ? "-" : set.SourceFile);
                set.Enabled = EditorGUILayout.Toggle("この規約を適用する", set.Enabled);
                set.Priority = Mathf.Max(0, EditorGUILayout.IntField(
                    "優先順位 (0=未設定、小さいほど優先)", set.Priority));
                if (GUILayout.Button("この規約セットを削除"))
                {
                    string removedId = set.Id;
                    ruleSets.RemoveAt(selectedRuleSetIndex);
                    List<string> staleKeys = new List<string>();
                    foreach (KeyValuePair<string, string> pair in
                        ruleConflictResolutions)
                    {
                        if (pair.Value == removedId) staleKeys.Add(pair.Key);
                    }
                    for (int i = 0; i < staleKeys.Count; i++)
                        ruleConflictResolutions.Remove(staleKeys[i]);
                    selectedRuleSetIndex = ruleSets.Count > 0 ? 0 : -1;
                    return;
                }

                showOriginalText = EditorGUILayout.Foldout(
                    showOriginalText, "規約の原文（読み取り専用）", true);
                if (showOriginalText)
                {
                    string original = set.OriginalText ?? "";
                    GUIStyle originalStyle = new GUIStyle(EditorStyles.textArea);
                    originalStyle.wordWrap = true;
                    float originalWidth = Mathf.Max(160f, lastSidePanelWidth - 40f);
                    float originalHeight = Mathf.Max(60f,
                        originalStyle.CalcHeight(
                            new GUIContent(original), originalWidth) + 8f);
                    EditorGUILayout.SelectableLabel(original,
                        originalStyle, GUILayout.Height(originalHeight));
                }

                EditorGUILayout.Space();
                EditorGUILayout.LabelField("抽出した規約 (" + set.Items.Count + " 件)",
                    EditorStyles.boldLabel);
                EditorGUILayout.LabelField(
                    "キー例: naming.class / naming.field / naming.privateField / " +
                    "naming.method / naming.property / naming.parameter / naming.constant / " +
                    "naming.interface / naming.enum / indent / memberOrder / xmlDoc / " +
                    "usingOrder / namespaceStyle / braceStyle / fieldAccess / note(未構造化)",
                    EditorStyles.wordWrappedMiniLabel);

                for (int i = 0; i < set.Items.Count; i++)
                {
                    CodingRuleItem item = set.Items[i];
                    bool removeItem = false;
                    EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                    try
                    {
                        EditorGUILayout.BeginHorizontal();
                        try
                        {
                            item.Enabled = EditorGUILayout.Toggle(
                                item.Enabled, GUILayout.Width(18f));
                            EditorGUILayout.LabelField(
                                item.Category, EditorStyles.miniBoldLabel);
                            removeItem = GUILayout.Button("削除", GUILayout.Width(44f));
                        }
                        finally { EditorGUILayout.EndHorizontal(); }
                        if (!removeItem)
                        {
                            item.Key = EditorGUILayout.TextField("キー", item.Key);
                            item.Value = EditorGUILayout.TextField("値", item.Value);
                            EditorGUILayout.LabelField("内容", EditorStyles.miniLabel);
                            item.Description = EditorGUILayout.TextArea(
                                item.Description ?? "", GUILayout.Height(36f));
                            if (!string.IsNullOrEmpty(item.OriginalText) &&
                                item.OriginalText != item.Description)
                            {
                                EditorGUILayout.LabelField("原文: " + item.OriginalText,
                                    EditorStyles.wordWrappedMiniLabel);
                            }
                        }
                    }
                    finally { EditorGUILayout.EndVertical(); }
                    if (removeItem)
                    {
                        set.Items.RemoveAt(i);
                        break;
                    }
                }

                if (GUILayout.Button("+ 規約項目を追加"))
                {
                    CodingRuleItem item = new CodingRuleItem();
                    item.Category = "手動追加";
                    item.Key = "note";
                    item.Enabled = false;
                    set.Items.Add(item);
                }
            }
            finally
            {
                EditorGUILayout.EndScrollView();
            }
        }

        private void RestoreRulesBackup()
        {
            if (string.IsNullOrEmpty(rulesBackupJson)) return;
            if (!EditorUtility.DisplayDialog("直前の規約に戻す",
                    "現在の規約（" + ruleSets.Count + " セット）を、" +
                    "退避した直前の規約に置き換えますか？" +
                    "（現在の規約も退避されるため、もう一度押すと戻せます）",
                    "置き換える", "キャンセル"))
            {
                return;
            }
            try
            {
                // Serialize the current state first; if that fails,
                // abort so the restore stays reversible.
                string currentJson = CodingRuleSerializer.Serialize(
                    ruleSets, ruleConflictResolutions);
                CodingRuleBundle bundle =
                    CodingRuleSerializer.DeserializeBundle(rulesBackupJson);
                ruleSets = bundle != null && bundle.Sets != null
                    ? bundle.Sets : new List<CodingRuleSet>();
                ruleConflictResolutions =
                    bundle != null && bundle.ConflictResolutions != null
                        ? bundle.ConflictResolutions
                        : new Dictionary<string, string>();
                selectedRuleSetIndex = ruleSets.Count > 0 ? 0 : -1;
                // Swap: the state we just replaced becomes the backup.
                rulesBackupJson = currentJson;
                rulesBackupJustSet = true;
                rulesLoadFailed = false;
                rulesLoadNotice = "";
                statusMessage = "直前の規約に戻しました（" +
                    ruleSets.Count + " セット）。" +
                    "もう一度「直前の規約に戻す」で元に戻せます。";
                SaveStateToEditorPrefs();
            }
            catch (Exception e)
            {
                statusMessage = "規約の復元に失敗しました: " + e.Message;
                Debug.LogException(e);
            }
            Repaint();
        }

        private void ImportCodingRuleFile()
        {
            string path = EditorUtility.OpenFilePanelWithFilters(
                "コード規約ファイルを開く", "",
                new string[] { "Code rules (Markdown / PDF / Text)", "md,pdf,txt",
                               "All files", "*" });
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string extension = Path.GetExtension(path).ToLowerInvariant();
                string text;
                if (extension == ".pdf")
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    text = PdfTextExtractor.ExtractText(bytes);
                    if (string.IsNullOrEmpty(text))
                    {
                        EditorUtility.DisplayDialog("PDFからテキストを抽出できませんでした",
                            "このPDFはスキャン形式か、特殊なフォントエンコーディングのため" +
                            "テキストを抽出できませんでした。OCRでテキスト化してから、" +
                            "Markdown (.md) またはテキストとして読み込んでください。" +
                            "外部サービスへのアップロードは行っていません。",
                            "OK");
                        return;
                    }
                }
                else
                {
                    text = File.ReadAllText(path, Encoding.UTF8);
                }
                CodingRuleSet set = CodingRuleParser.ParseText(text, path);
                ruleSets.Add(set);
                selectedRuleSetIndex = ruleSets.Count - 1;
                showRules = true;
                // Importing is a deliberate replacement/addition, so
                // it resumes auto-save even when the stored rules
                // could not be loaded (or overflowed) earlier;
                // otherwise the imported rules would vanish on the
                // next launch despite the success message.
                rulesLoadFailed = false;
                rulesLoadNotice = "";
                int structured = 0;
                for (int i = 0; i < set.Items.Count; i++)
                {
                    if (set.Items[i].Key != "note") structured++;
                }
                SaveStateToEditorPrefs();
                statusMessage = "規約を読み込みました: " + Path.GetFileName(path) +
                    "（構造化 " + structured + " 件、未構造化 " +
                    (set.Items.Count - structured) + " 件）。内容を確認してから生成してください。";
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("読み込みエラー",
                    "規約ファイルを読み込めませんでした。\n" + e.Message, "OK");
            }
            Repaint();
        }

        private void SaveRuleSets()
        {
            string path = EditorUtility.SaveFilePanel(
                "コード規約を保存", Application.dataPath, "coding-rules.json", "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                File.WriteAllText(path, CodingRuleSerializer.Serialize(ruleSets, ruleConflictResolutions),
                    new UTF8Encoding(false));
                statusMessage = "規約を保存しました: " + path;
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

        private void LoadRuleSets()
        {
            string path = EditorUtility.OpenFilePanel(
                "コード規約JSONを開く", Application.dataPath, "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                CodingRuleBundle bundle =
                    CodingRuleSerializer.DeserializeBundle(json);
                List<CodingRuleSet> loadedSets =
                    bundle != null && bundle.Sets != null
                        ? bundle.Sets : new List<CodingRuleSet>();
                if (loadedSets.Count == 0 && ruleSets.Count > 0 &&
                    !EditorUtility.DisplayDialog("規約0セットのJSON",
                        "読み込むJSONには規約セットが含まれていません。" +
                        "現在の規約（" + ruleSets.Count +
                        " セット）を置き換えますか？" +
                        "（直前の規約は退避され、規約パネルから戻せます）",
                        "置き換える", "キャンセル"))
                {
                    return;
                }
                string backupJson = "";
                if (ruleSets.Count > 0)
                {
                    try
                    {
                        backupJson = CodingRuleSerializer.Serialize(
                            ruleSets, ruleConflictResolutions);
                    }
                    catch (Exception e)
                    {
                        // Without a backup the replacement would be
                        // irreversible; abort instead of proceeding.
                        EditorUtility.DisplayDialog("読み込みエラー",
                            "現在の規約を退避できなかったため、" +
                            "読み込みを中止しました。\n" + e.Message, "OK");
                        return;
                    }
                }
                rulesBackupJson = backupJson;
                rulesBackupJustSet = true;
                ruleSets = loadedSets;
                ruleConflictResolutions =
                    bundle != null && bundle.ConflictResolutions != null
                        ? bundle.ConflictResolutions
                        : new Dictionary<string, string>();
                selectedRuleSetIndex = ruleSets.Count > 0 ? 0 : -1;
                rulesLoadFailed = false;
                rulesLoadNotice = "";
                statusMessage = "規約を読み込みました（" + ruleSets.Count + " セット）。" +
                    (string.IsNullOrEmpty(rulesBackupJson)
                        ? ""
                        : "直前の規約は退避しました。規約パネルの" +
                          "「直前の規約に戻す」で戻せます。");
                SaveStateToEditorPrefs();
            }
            catch (Exception e)
            {
                EditorUtility.DisplayDialog("読み込みエラー",
                    "規約JSONを読み込めませんでした。\n" + e.Message, "OK");
            }
            Repaint();
        }

        // ------------------------------------------------------------ preview

        private string ComputePreviewSignature()
        {
            try
            {
                return DiagramSerializer.Serialize(diagram) + "\n" +
                    CodingRuleSerializer.Serialize(
                        ruleSets, ruleConflictResolutions) + "\n" +
                    (int)NormalizedGenerationMode() + "\n" +
                    (unityVersion ?? "");
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void RefreshPreviewStaleness(bool force)
        {
            if (lastResult == null)
            {
                previewStale = false;
                return;
            }
            if (!force && Event.current != null &&
                Event.current.type != EventType.Repaint)
            {
                return;
            }
            string signature = ComputePreviewSignature();
            previewStale = signature == null ||
                signature != lastResultSignature;
        }

        // Returns false when the pending copy/write must not proceed.
        private bool ConfirmPreviewFreshForAction(bool requireSelectedFile)
        {
            RefreshPreviewStaleness(true);
            if (!previewStale) return true;
            int choice = EditorUtility.DisplayDialogComplex(
                "プレビューが古くなっています",
                "生成後にクラス図・規約・生成モードが変更されています。" +
                "表示中のコードは現在の内容と異なる可能性があります。",
                "再生成して続行", "キャンセル", "古いまま続行");
            if (choice == 1) return false;
            if (choice == 2) return true;
            string selectedName = requireSelectedFile && lastResult != null &&
                selectedFileIndex >= 0 &&
                selectedFileIndex < lastResult.Files.Count
                ? lastResult.Files[selectedFileIndex].FileName : null;
            GeneratePreview();
            if (previewStale || lastResult == null ||
                lastResult.Files.Count == 0)
            {
                // Regeneration failed; do not fall through to the
                // old result.
                return false;
            }
            if (selectedName != null)
            {
                for (int i = 0; i < lastResult.Files.Count; i++)
                {
                    if (lastResult.Files[i].FileName == selectedName)
                    {
                        selectedFileIndex = i;
                        return true;
                    }
                }
                statusMessage = "再生成した結果、" + selectedName +
                    " は生成対象ではなくなりました。プレビューを確認してください。";
                return false;
            }
            return true;
        }

        private void GeneratePreview()
        {
            try
            {
                GenerationOptions options = new GenerationOptions();
                options.Mode = NormalizedGenerationMode();
                options.UnityVersion = unityVersion;
                options.Rules = ResolvedRules.Build(ruleSets, ruleConflictResolutions);
                options.ApplyRules = true;
                // Keep the selected file across regeneration (manual
                // "再生成" as well as the stale-preview confirmation),
                // restoring it by name when it still exists.
                string selectedName = lastResult != null &&
                    selectedFileIndex >= 0 &&
                    selectedFileIndex < lastResult.Files.Count
                    ? lastResult.Files[selectedFileIndex].FileName : null;
                lastResult = CSharpCodeGenerator.Generate(diagram, options);
                lastResultSignature = ComputePreviewSignature() ?? "";
                previewStale = false;
                selectedFileIndex = 0;
                if (selectedName != null)
                {
                    for (int i = 0; i < lastResult.Files.Count; i++)
                    {
                        if (lastResult.Files[i].FileName == selectedName)
                        {
                            selectedFileIndex = i;
                            break;
                        }
                    }
                }
                showPreview = true;
                statusMessage = "コードを生成しました（" + lastResult.Files.Count +
                    " ファイル、警告 " + lastResult.Warnings.Count + " 件）。";
                SaveStateToEditorPrefs();
            }
            catch (Exception e)
            {
                statusMessage = "コード生成に失敗しました: " + e.Message;
                Debug.LogException(e);
            }
            Repaint();
        }

        private void DrawPreviewPanel()
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox,
                GUILayout.ExpandHeight(true));
            try
            {
                string previousOutputFolder = outputFolder;
                EditorGUILayout.BeginHorizontal();
                try
                {
                    EditorGUILayout.LabelField("生成プレビュー（読み取り専用）",
                        EditorStyles.boldLabel, GUILayout.Width(190f));
                    EditorGUILayout.LabelField("生成先フォルダ", GUILayout.Width(84f));
                    outputFolder = EditorGUILayout.TextField(outputFolder);
                    if (GUILayout.Button("参照", GUILayout.Width(48f)))
                    {
                        BrowseOutputFolder();
                    }
                    if (GUILayout.Button("再生成", GUILayout.Width(60f)))
                    {
                        GeneratePreview();
                    }
                    if (GUILayout.Button("閉じる", GUILayout.Width(52f)))
                    {
                        showPreview = false;
                    }
                }
                finally { EditorGUILayout.EndHorizontal(); }
                if (outputFolder != previousOutputFolder &&
                    Event.current.type != EventType.Layout)
                {
                    SaveStateToEditorPrefs();
                }

                if (previewStale && lastResult != null)
                {
                    EditorGUILayout.HelpBox(
                        "生成後にクラス図・規約・生成モードが変更されています。" +
                        "表示中のコードは古い可能性があります。「再生成」してください。" +
                        "コピー・出力時にも確認します。",
                        MessageType.Warning);
                }

                if (lastResult == null || lastResult.Files.Count == 0)
                {
                    EditorGUILayout.HelpBox("生成対象のクラスがありません。",
                        MessageType.Info);
                    return;
                }
                if (selectedFileIndex < 0 ||
                    selectedFileIndex >= lastResult.Files.Count)
                {
                    selectedFileIndex = 0;
                }

                EditorGUILayout.BeginHorizontal();
                try
                {
                    fileListScroll = EditorGUILayout.BeginScrollView(
                        fileListScroll, GUILayout.Width(190f));
                    try
                    {
                        for (int i = 0; i < lastResult.Files.Count; i++)
                        {
                            bool selected = i == selectedFileIndex;
                            bool pressed = GUILayout.Toggle(selected,
                                PopupDisplayName(lastResult.Files[i].FileName),
                                EditorStyles.miniButton);
                            if (pressed && !selected) selectedFileIndex = i;
                        }
                    }
                    finally { EditorGUILayout.EndScrollView(); }

                    EditorGUILayout.BeginVertical();
                    try
                    {
                        codeScroll = EditorGUILayout.BeginScrollView(codeScroll);
                        try
                        {
                            string content =
                                lastResult.Files[selectedFileIndex].Content ?? "";
                            GUIStyle codeStyle =
                                new GUIStyle(EditorStyles.textArea);
                            codeStyle.wordWrap = false;
                            float codeHeight = Mathf.Max(80f,
                                codeStyle.CalcHeight(
                                    new GUIContent(content), 100000f) + 8f);
                            float codeWidth = 400f;
                            string[] codeLines = content.Split('\n');
                            for (int i = 0; i < codeLines.Length; i++)
                            {
                                float lineWidth = codeStyle.CalcSize(
                                    new GUIContent(codeLines[i])).x + 16f;
                                if (lineWidth > codeWidth) codeWidth = lineWidth;
                            }
                            EditorGUILayout.SelectableLabel(content, codeStyle,
                                GUILayout.Width(codeWidth),
                                GUILayout.Height(codeHeight));
                        }
                        finally { EditorGUILayout.EndScrollView(); }

                        if (lastResult.Warnings.Count > 0)
                        {
                            EditorGUILayout.LabelField(
                                "警告 / 規約違反 (" +
                                lastResult.Warnings.Count + " 件)",
                                EditorStyles.boldLabel);
                            warningsScroll = EditorGUILayout.BeginScrollView(
                                warningsScroll, GUILayout.Height(74f));
                            try
                            {
                                GUIStyle warningStyle = new GUIStyle(
                                    EditorStyles.wordWrappedMiniLabel);
                                float warningWidth = Mathf.Max(160f,
                                    position.width - 240f);
                                for (int i = 0;
                                     i < lastResult.Warnings.Count; i++)
                                {
                                    string warning =
                                        "• " + lastResult.Warnings[i];
                                    float warningHeight = Mathf.Max(18f,
                                        warningStyle.CalcHeight(
                                            new GUIContent(warning),
                                            warningWidth) + 4f);
                                    EditorGUILayout.SelectableLabel(
                                        warning, warningStyle,
                                        GUILayout.Height(warningHeight));
                                }
                            }
                            finally { EditorGUILayout.EndScrollView(); }
                        }
                    }
                    finally { EditorGUILayout.EndVertical(); }
                }
                finally { EditorGUILayout.EndHorizontal(); }

                EditorGUILayout.BeginHorizontal();
                try
                {
                    if (GUILayout.Button("表示中コードをコピー",
                            GUILayout.Width(160f)) &&
                        ConfirmPreviewFreshForAction(true) &&
                        lastResult != null &&
                        selectedFileIndex >= 0 &&
                        selectedFileIndex < lastResult.Files.Count)
                    {
                        EditorGUIUtility.systemCopyBuffer =
                            lastResult.Files[selectedFileIndex].Content;
                        statusMessage =
                            lastResult.Files[selectedFileIndex].FileName +
                            " のコードをコピーしました。";
                    }
                    if (GUILayout.Button("表示中ファイルだけ出力",
                            GUILayout.Width(170f)))
                    {
                        WriteGeneratedFiles(true);
                    }
                    if (GUILayout.Button("全クラスをフォルダへ出力",
                            GUILayout.Width(190f)))
                    {
                        WriteGeneratedFiles(false);
                    }
                    GUILayout.FlexibleSpace();
                }
                finally { EditorGUILayout.EndHorizontal(); }
            }
            finally { EditorGUILayout.EndVertical(); }
        }

        private void BrowseOutputFolder()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string start = Path.Combine(projectRoot, outputFolder);
            if (!Directory.Exists(start)) start = Application.dataPath;
            string selected = EditorUtility.OpenFolderPanel(
                "生成先フォルダを選択", start, "");
            if (string.IsNullOrEmpty(selected)) return;
            string relative = ToProjectRelativePath(selected);
            if (relative == null)
            {
                EditorUtility.DisplayDialog("生成先フォルダ",
                    "生成先はUnityプロジェクト内の Assets フォルダ配下を指定してください。",
                    "OK");
                return;
            }
            outputFolder = relative;
        }

        private static string ToProjectRelativePath(string absolutePath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName
                .Replace('\\', '/');
            string normalized = absolutePath.Replace('\\', '/');
            if (!normalized.StartsWith(projectRoot + "/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            string relative = normalized.Substring(projectRoot.Length + 1);
            if (!string.Equals(relative, "Assets",
                    StringComparison.OrdinalIgnoreCase) &&
                !relative.StartsWith("Assets/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            // Normalize the casing of the Assets segment itself.
            return "Assets" + relative.Substring("Assets".Length);
        }

        private static bool IsSafeGeneratedFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            if (fileName != fileName.Trim()) return false;
            if (fileName == "." || fileName == "..") return false;
            // Windows rejects trailing dots/spaces on every OS check
            // here, not only where Path.GetInvalidFileNameChars does.
            if (fileName.EndsWith(".") || fileName.EndsWith(" ")) return false;
            if (fileName.Length > 255) return false;
            if (Encoding.UTF8.GetByteCount(fileName) > 255) return false;
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < fileName.Length; i++)
            {
                char c = fileName[i];
                if (c < 32 || c == 127) return false;
                if (c == '/' || c == '\\' || c == ':' || c == '*' ||
                    c == '?' || c == '"' || c == '<' || c == '>' || c == '|')
                {
                    return false;
                }
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j]) return false;
                }
            }
            string baseName = fileName;
            int dot = baseName.IndexOf('.');
            if (dot >= 0) baseName = baseName.Substring(0, dot);
            // ".cs" (extension only) and other dotfiles have no base
            // name and are not valid generated file names.
            if (baseName.TrimEnd('.', ' ').Length == 0) return false;
            string upper = baseName.TrimEnd('.', ' ').ToUpperInvariant();
            string[] reserved = new string[]
            {
                "CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$",
                "COM1", "COM2", "COM3", "COM4", "COM5",
                "COM6", "COM7", "COM8", "COM9",
                "LPT1", "LPT2", "LPT3", "LPT4", "LPT5",
                "LPT6", "LPT7", "LPT8", "LPT9"
            };
            for (int i = 0; i < reserved.Length; i++)
            {
                if (upper == reserved[i]) return false;
            }
            return true;
        }

        private void WriteGeneratedFiles(bool onlySelected)
        {
            if (lastResult == null || lastResult.Files.Count == 0) return;
            if (!ConfirmPreviewFreshForAction(onlySelected)) return;
            if (lastResult == null || lastResult.Files.Count == 0) return;

            string folder = (outputFolder ?? "").Trim().Replace('\\', '/').TrimEnd('/');
            string[] segments = folder.Split('/');
            bool hasDotSegment = false;
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == "." || segments[i] == ".." ||
                    segments[i].Length == 0)
                {
                    hasDotSegment = true;
                    break;
                }
            }
            if (hasDotSegment)
            {
                EditorUtility.DisplayDialog("生成先フォルダ",
                    "生成先フォルダに「.」や「..」は使用できません。\n" +
                    "例: Assets/Scripts/Generated",
                    "OK");
                return;
            }
            if (!string.Equals(folder, "Assets",
                    StringComparison.OrdinalIgnoreCase) &&
                !folder.StartsWith("Assets/",
                    StringComparison.OrdinalIgnoreCase))
            {
                EditorUtility.DisplayDialog("生成先フォルダ",
                    "生成先は Assets 配下の相対パスで指定してください。\n" +
                    "例: Assets/Scripts/Generated",
                    "OK");
                return;
            }
            folder = "Assets" + folder.Substring("Assets".Length);
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absoluteFolder = Path.Combine(projectRoot, folder);

            selectedFileIndex = Mathf.Clamp(
                selectedFileIndex, 0, lastResult.Files.Count - 1);
            List<GeneratedFile> candidates = new List<GeneratedFile>();
            if (onlySelected)
            {
                candidates.Add(lastResult.Files[selectedFileIndex]);
            }
            else
            {
                candidates.AddRange(lastResult.Files);
            }

            // Validate file names and drop duplicates within the batch
            // so a generated name can never escape the output folder
            // or silently overwrite a sibling in the same batch.
            List<GeneratedFile> targets = new List<GeneratedFile>();
            List<string> skippedNames = new List<string>();
            HashSet<string> seenNames = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < candidates.Count; i++)
            {
                string fileName = candidates[i] != null
                    ? candidates[i].FileName : null;
                if (!IsSafeGeneratedFileName(fileName))
                {
                    skippedNames.Add(string.IsNullOrEmpty(fileName)
                        ? "(名前なし)" : fileName);
                    continue;
                }
                if (!seenNames.Add(fileName))
                {
                    skippedNames.Add(fileName + "（重複）");
                    continue;
                }
                targets.Add(candidates[i]);
            }
            if (targets.Count == 0)
            {
                EditorUtility.DisplayDialog("出力エラー",
                    "出力できるファイルがありません。" +
                    (skippedNames.Count > 0
                        ? "\nスキップ: " + string.Join(", ", skippedNames.ToArray())
                        : ""),
                    "OK");
                return;
            }

            List<string> existing = new List<string>();
            for (int i = 0; i < targets.Count; i++)
            {
                if (File.Exists(Path.Combine(absoluteFolder, targets[i].FileName)))
                {
                    existing.Add(targets[i].FileName);
                }
            }

            bool skipExisting = false;
            if (existing.Count > 0)
            {
                int choice = EditorUtility.DisplayDialogComplex(
                    "既存ファイルの確認",
                    "次のファイルが既に存在します:\n" +
                    string.Join("\n", existing.ToArray()) +
                    "\n\n確認なしに上書きはしません。どうしますか？",
                    "上書きする", "キャンセル", "既存ファイルはスキップ");
                if (choice == 1) return;
                skipExisting = choice == 2;
            }

            int written = 0;
            int skipped = skippedNames.Count;
            try
            {
                Directory.CreateDirectory(absoluteFolder);
                for (int i = 0; i < targets.Count; i++)
                {
                    string path = Path.Combine(absoluteFolder, targets[i].FileName);
                    if (skipExisting && File.Exists(path))
                    {
                        skipped++;
                        continue;
                    }
                    File.WriteAllText(path, targets[i].Content ?? "",
                        new UTF8Encoding(false));
                    written++;
                }
                statusMessage = folder + " に " + written + " ファイルを出力しました" +
                    (skipped > 0 ? "（" + skipped + " 件スキップ" +
                        (skippedNames.Count > 0
                            ? ": " + string.Join(", ", skippedNames.ToArray())
                            : "") + "）" : "") +
                    "。AssetDatabase.Refresh() を実行済みです。";
                EditorUtility.DisplayDialog("出力完了", statusMessage, "OK");
            }
            catch (Exception e)
            {
                statusMessage = "出力に失敗しました（" + written +
                    " 件出力済み）: " + e.Message;
                EditorUtility.DisplayDialog("出力エラー", statusMessage, "OK");
            }
            finally
            {
                try { AssetDatabase.Refresh(); }
                catch (Exception) { }
            }
        }
    }
}
