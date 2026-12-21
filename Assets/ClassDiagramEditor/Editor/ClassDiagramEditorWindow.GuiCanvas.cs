using System;
using UnityEditor;
using UnityEngine;
using ClassDiagramEditor.Core;

namespace ClassDiagramEditor.Editor
{
    /// <summary>
    /// キャンバス上で直接「作る・つなぐ・編集する」GUI操作を提供する
    /// partial class。モデル・JSON形式・コード生成は既存実装のまま使う。
    /// </summary>
    public sealed partial class ClassDiagramEditorWindow
    {
        private const float GUI_PORT_SIZE = 12f;
        private const float GUI_HANDLE_SIZE = 12f;
        private const float GUI_MINIMUM_WIDTH = 160f;
        private const float GUI_MAXIMUM_WIDTH = 520f;
        private const float GUI_DRAG_THRESHOLD = 5f;
        private const float GUI_RIGHT_CLICK_THRESHOLD = 5f;
        private const float GUI_QUICK_BUTTON_WIDTH = 78f;
        private const float GUI_QUICK_BAR_HEIGHT = 24f;
        private const float GUI_HINT_MAXIMUM_WIDTH = 560f;
        private const double GUI_CONTEXT_CLICK_SUPPRESS_SECONDS = 0.5d;

        private bool _guiRightPressed;
        private bool _guiRightDragged;
        private double _guiContextClickSuppressUntil;
        private Vector2 _guiRightStartMouse;
        private Vector2 _guiRightStartPan;

        private string _guiHoveredClassId = "";

        private bool _guiPortDragging;
        private string _guiPortSourceId = "";
        private Vector2 _guiPortStart;
        private Vector2 _guiPortCurrent;

        private bool _guiResizing;
        private string _guiResizeClassId = "";
        private float _guiResizeStartWidth;
        private Vector2 _guiResizeStartMouse;
        private string _guiResizeSnapshot = "";

        private bool _guiEndpointDragging;
        private string _guiEndpointRelationshipId = "";
        private bool _guiEndpointIsSource;
        private string _guiEndpointOriginalClassId = "";
        private Vector2 _guiEndpointFixedPoint;
        private Vector2 _guiEndpointMouseStart;
        private Vector2 _guiEndpointCurrent;

        private bool _guiInlineEditing;
        private string _guiInlineClassId = "";
        private string _guiInlineValue = "";
        private bool _guiInlineFocusPending;

        /// <summary>
        /// 空キャンバス中央にクラス作成パネルを描く。
        /// </summary>
        private void DrawEmptyCanvasPanel(Rect rect)
        {
            Rect panelRect = GetGuiEmptyPanelRect(rect);

            Color panelColor = EditorGUIUtility.isProSkin
                ? new Color(0.23f, 0.23f, 0.23f)
                : new Color(0.98f, 0.98f, 0.98f);

            EditorGUI.DrawRect(panelRect, panelColor);

            GUI.Label(
                new Rect(
                    panelRect.x + 12f,
                    panelRect.y + 10f,
                    panelRect.width - 24f,
                    24f),
                "クラスを作成",
                EditorStyles.boldLabel);

            ClassKind[] kinds =
            {
                ClassKind.Class,
                ClassKind.AbstractClass,
                ClassKind.Interface,
                ClassKind.Enum,
                ClassKind.Struct
            };

            string[] labels =
            {
                "Class",
                "Abstract",
                "Interface",
                "Enum",
                "Struct"
            };

            float buttonWidth = 64f;
            float spacing = 4f;
            float startX = panelRect.x + 12f;
            float buttonY = panelRect.y + 45f;

            for (int i = 0; i < kinds.Length; i++)
            {
                Rect buttonRect = new Rect(
                    startX + i * (buttonWidth + spacing),
                    buttonY,
                    buttonWidth,
                    28f);

                if (GUI.Button(buttonRect, labels[i]))
                {
                    Vector2 center = new Vector2(
                        rect.width * 0.5f,
                        rect.height * 0.5f);

                    AddClassAt(
                        kinds[i],
                        ToCanvas(center + rect.position, rect));

                    Repaint();
                }
            }

            GUI.Label(
                new Rect(
                    panelRect.x + 12f,
                    panelRect.y + 84f,
                    panelRect.width - 24f,
                    40f),
                "ダブルクリックまたは右クリックからもクラスを作成できます。",
                EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>
        /// 空キャンバスパネルの矩形（キャンバス内ローカル座標）を返す。
        /// </summary>
        private Rect GetGuiEmptyPanelRect(Rect rect)
        {
            const float panelWidth = 360f;
            const float panelHeight = 142f;

            return new Rect(
                (rect.width - panelWidth) * 0.5f,
                (rect.height - panelHeight) * 0.5f,
                panelWidth,
                panelHeight);
        }

        /// <summary>
        /// ノード描画の上に操作用オーバーレイを描く。
        /// GUI.BeginClip(rect) の中で呼ぶこと。
        /// </summary>
        private void DrawGuiCanvasOverlay(Rect rect)
        {
            DrawGuiConnectionPreview();

            ClassDefinition selected = diagram.FindClass(selectedClassId);

            if (selected != null)
            {
                DrawGuiNodeControls(selected);
            }

            ClassDefinition hovered = diagram.FindClass(_guiHoveredClassId);

            if (hovered != null &&
                (selected == null || hovered.Id != selected.Id))
            {
                DrawGuiPorts(NodeScreenRect(hovered));
            }

            RelationshipDefinition relationship =
                diagram.FindRelationship(selectedRelationshipId);

            if (relationship != null)
            {
                DrawGuiRelationshipHandles(relationship);
            }

            if (_guiInlineEditing)
            {
                DrawGuiInlineEditor();
            }

            DrawGuiCanvasHint(rect);
        }

        /// <summary>
        /// 既存キャンバス処理より先にGUI操作の入力を処理する。
        /// オーバーレイ上のIMGUIコントロール宛てイベントは消費せず委譲する。
        /// </summary>
        private bool HandleGuiCanvasEvents(Rect rect)
        {
            Event current = Event.current;

            if (current == null)
            {
                return false;
            }

            Vector2 localMouse = current.mousePosition - rect.position;
            bool insideCanvas = rect.Contains(current.mousePosition);

            if (current.type == EventType.MouseLeaveWindow)
            {
                SetGuiHoveredClass("");
            }

            if (HandleGuiRightPan(current, rect, localMouse, insideCanvas))
            {
                return true;
            }

            if (HandleGuiKeyboard(current))
            {
                return true;
            }

            if (HandleGuiInlineInput(current, localMouse, insideCanvas))
            {
                return true;
            }

            if (HandleGuiActiveDrag(current, rect, localMouse))
            {
                return true;
            }

            if (HandleGuiMouseMove(current, rect, localMouse, insideCanvas))
            {
                return true;
            }

            if (!insideCanvas)
            {
                return false;
            }

            if (IsGuiOverlayControlEvent(current) &&
                IsGuiOverlayControlAt(rect, localMouse))
            {
                // 既存処理は止めるが、イベント自体は消費せず
                // 後段で描画されるボタン／TextFieldへ委譲する。
                return true;
            }

            if (current.type == EventType.ContextClick)
            {
                if (EditorApplication.timeSinceStartup <
                    _guiContextClickSuppressUntil)
                {
                    _guiContextClickSuppressUntil = 0d;
                    current.Use();
                    return true;
                }

                HandleGuiRightClick(rect, localMouse);
                current.Use();
                return true;
            }

            if (current.type == EventType.MouseDown &&
                current.button == 0)
            {
                if (current.clickCount >= 2)
                {
                    ClassDefinition hit = HitTestNode(localMouse);

                    if (hit != null && IsGuiNodeHeader(hit, localMouse))
                    {
                        ClearLegacyCanvasInteraction();
                        selectedClassId = hit.Id;
                        selectedRelationshipId = "";
                        BeginGuiInlineEdit(hit.Id);
                        current.Use();
                        Repaint();
                        return true;
                    }

                    if (IsGuiCanvasEmpty(localMouse))
                    {
                        ClearLegacyCanvasInteraction();

                        Vector2 center = ToCanvas(
                            current.mousePosition, rect);

                        AddClassAt(ClassKind.Class, center);
                        BeginGuiInlineEdit(selectedClassId);

                        current.Use();
                        Repaint();
                        return true;
                    }
                }

                if (HandleGuiControlMouseDown(localMouse))
                {
                    current.Use();
                    return true;
                }

                // Ports sit on the card edge, where HitTestNode can
                // miss (Rect.Contains excludes the max edge), so test
                // the visible ports of the selected / hovered card
                // before the node hit test.
                if (TryBeginGuiPortDragAt(localMouse))
                {
                    current.Use();
                    return true;
                }

                ClassDefinition hitClass = HitTestNode(localMouse);

                if (hitClass != null &&
                    hitClass.Id == selectedClassId &&
                    GetGuiResizeRect(NodeScreenRect(hitClass))
                        .Contains(localMouse))
                {
                    BeginGuiResize(hitClass, localMouse);
                    current.Use();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// オーバーレイコントロールへ委譲すべきイベント種別かを返す。
        /// </summary>
        private bool IsGuiOverlayControlEvent(Event current)
        {
            switch (current.type)
            {
                case EventType.MouseDown:
                case EventType.MouseUp:
                case EventType.MouseDrag:
                case EventType.MouseMove:
                case EventType.ScrollWheel:
                case EventType.ContextClick:
                case EventType.KeyDown:
                case EventType.KeyUp:
                case EventType.ValidateCommand:
                case EventType.ExecuteCommand:
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// ポインタがオーバーレイコントロール上にあるかを返す。
        /// </summary>
        private bool IsGuiOverlayControlAt(
            Rect rect,
            Vector2 localMouse)
        {
            if (diagram.Classes.Count == 0 &&
                GetGuiEmptyPanelRect(rect).Contains(localMouse))
            {
                return true;
            }

            ClassDefinition selected = diagram.FindClass(selectedClassId);

            if (selected != null &&
                GetGuiQuickBarRect(selected).Contains(localMouse))
            {
                return true;
            }

            if (_guiInlineEditing)
            {
                ClassDefinition editing =
                    diagram.FindClass(_guiInlineClassId);

                if (editing != null &&
                    GetGuiInlineRect(editing).Contains(localMouse))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 右クリックメニューと右ドラッグパンを処理する。
        /// </summary>
        private bool HandleGuiRightPan(
            Event current,
            Rect rect,
            Vector2 localMouse,
            bool insideCanvas)
        {
            if (current.type == EventType.MouseDown &&
                current.button == 1 &&
                insideCanvas)
            {
                ClearLegacyCanvasInteraction();

                _guiRightPressed = true;
                _guiRightDragged = false;
                _guiRightStartMouse = localMouse;
                _guiRightStartPan = pan;

                current.Use();
                return true;
            }

            if (current.type == EventType.MouseDrag &&
                _guiRightPressed)
            {
                Vector2 delta = localMouse - _guiRightStartMouse;

                if (delta.magnitude > GUI_RIGHT_CLICK_THRESHOLD)
                {
                    _guiRightDragged = true;
                    pan = _guiRightStartPan + delta;
                    Repaint();
                }

                current.Use();
                return true;
            }

            if (current.type == EventType.MouseUp &&
                current.button == 1 &&
                _guiRightPressed)
            {
                bool wasDragged = _guiRightDragged;

                _guiRightPressed = false;
                _guiRightDragged = false;

                if (!wasDragged && insideCanvas)
                {
                    HandleGuiRightClick(rect, localMouse);
                    // 直後に来るContextClickで二重にメニューを出さない。
                    _guiContextClickSuppressUntil =
                        EditorApplication.timeSinceStartup +
                        GUI_CONTEXT_CLICK_SUPPRESS_SECONDS;
                }

                current.Use();
                Repaint();
                return true;
            }

            return false;
        }

        /// <summary>
        /// キーボードショートカットと操作キャンセルを処理する。
        /// </summary>
        private bool HandleGuiKeyboard(Event current)
        {
            if (current.type != EventType.KeyDown)
            {
                return false;
            }

            if (_guiResizing && current.keyCode == KeyCode.Escape)
            {
                CancelGuiResize();
                current.Use();
                return true;
            }

            if (_guiPortDragging && current.keyCode == KeyCode.Escape)
            {
                CancelGuiPortDrag();
                current.Use();
                return true;
            }

            if (_guiEndpointDragging && current.keyCode == KeyCode.Escape)
            {
                CancelGuiEndpointDrag();
                current.Use();
                return true;
            }

            if (_guiInlineEditing)
            {
                if (current.keyCode == KeyCode.Escape)
                {
                    CancelGuiInlineEdit();
                    current.Use();
                    return true;
                }

                if (current.keyCode == KeyCode.Return ||
                    current.keyCode == KeyCode.KeypadEnter)
                {
                    CommitGuiInlineEdit();
                    current.Use();
                    return true;
                }

                // 通常の文字入力はフォーカス中のTextFieldへ委譲する。
                if (GUIUtility.keyboardControl != 0)
                {
                    return true;
                }
            }

            if (GUIUtility.keyboardControl != 0)
            {
                return false;
            }

            if (current.keyCode == KeyCode.Escape && connectMode)
            {
                connectMode = false;
                connectSourceId = "";
                statusMessage = "接続モードを終了しました。";
                current.Use();
                Repaint();
                return true;
            }

            if (current.keyCode == KeyCode.F2 &&
                !string.IsNullOrEmpty(selectedClassId))
            {
                BeginGuiInlineEdit(selectedClassId);
                current.Use();
                return true;
            }

            bool command = current.control || current.command;

            if (command && current.keyCode == KeyCode.D)
            {
                DuplicateGuiSelectedClass();
                current.Use();
                return true;
            }

            return false;
        }

        /// <summary>
        /// インライン編集の入力を処理し、矩形外クリックで確定する。
        /// </summary>
        private bool HandleGuiInlineInput(
            Event current,
            Vector2 localMouse,
            bool insideCanvas)
        {
            if (!_guiInlineEditing)
            {
                return false;
            }

            ClassDefinition cls = diagram.FindClass(_guiInlineClassId);

            if (cls == null)
            {
                CancelGuiInlineEdit();
                return false;
            }

            Rect fieldRect = GetGuiInlineRect(cls);

            if (current.type == EventType.MouseDown &&
                insideCanvas &&
                fieldRect.Contains(localMouse))
            {
                // 消費せずTextFieldへ委譲する。
                return true;
            }

            if (current.type == EventType.MouseDown &&
                (!insideCanvas || !fieldRect.Contains(localMouse)))
            {
                CommitGuiInlineEdit();
                return false;
            }

            if (current.type == EventType.KeyDown ||
                current.type == EventType.KeyUp ||
                current.type == EventType.ValidateCommand ||
                current.type == EventType.ExecuteCommand)
            {
                if (current.keyCode == KeyCode.Return ||
                    current.keyCode == KeyCode.KeypadEnter)
                {
                    CommitGuiInlineEdit();
                    current.Use();
                    return true;
                }

                if (current.keyCode == KeyCode.Escape)
                {
                    CancelGuiInlineEdit();
                    current.Use();
                    return true;
                }

                return true;
            }

            if ((current.type == EventType.MouseDrag ||
                 current.type == EventType.MouseUp) &&
                fieldRect.Contains(localMouse))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// ホバー中クラスを更新する。
        /// </summary>
        private bool HandleGuiMouseMove(
            Event current,
            Rect rect,
            Vector2 localMouse,
            bool insideCanvas)
        {
            if (current.type != EventType.MouseMove &&
                current.type != EventType.MouseEnterWindow &&
                current.type != EventType.MouseLeaveWindow)
            {
                return false;
            }

            if (!insideCanvas)
            {
                SetGuiHoveredClass("");
                return false;
            }

            ClassDefinition hovered = HitTestNode(localMouse);

            SetGuiHoveredClass(hovered != null ? hovered.Id : "");

            return false;
        }

        /// <summary>
        /// ホバー中クラスを変更し、変わったときだけ再描画する。
        /// </summary>
        private void SetGuiHoveredClass(string classId)
        {
            classId = classId ?? "";

            if (_guiHoveredClassId == classId)
            {
                return;
            }

            _guiHoveredClassId = classId;
            Repaint();
        }

        /// <summary>
        /// 既存キャンバス処理側のドラッグ／パン状態をクリアする。
        /// </summary>
        private void ClearLegacyCanvasInteraction()
        {
            draggingClassId = "";
            dragOffset = Vector2.zero;
            preDragSnapshot = "";
            dragRecorded = false;
            panning = false;
            panStartMouse = Vector2.zero;
            panStartValue = pan;
        }

        /// <summary>
        /// ポインタがカードヘッダー上にあるかを返す。
        /// </summary>
        private bool IsGuiNodeHeader(
            ClassDefinition cls,
            Vector2 localMouse)
        {
            Rect nodeRect = NodeScreenRect(cls);

            Rect headerRect = new Rect(
                nodeRect.x,
                nodeRect.y,
                nodeRect.width,
                30f * zoom);

            return headerRect.Contains(localMouse);
        }

        /// <summary>
        /// ポインタが空白部分にあるかを返す。
        /// </summary>
        private bool IsGuiCanvasEmpty(Vector2 localMouse)
        {
            if (HitTestNode(localMouse) != null)
            {
                return false;
            }

            if (HitTestRelationship(localMouse) != null)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// 関係線端点ハンドルのMouseDownを処理する。
        /// クイックバーの実行はGUI.Button側だけが行う。
        /// </summary>
        private bool HandleGuiControlMouseDown(Vector2 localMouse)
        {
            RelationshipDefinition relationship =
                diagram.FindRelationship(selectedRelationshipId);

            if (relationship != null)
            {
                Rect sourceRect;
                Rect targetRect;

                GetGuiRelationshipEndpointRects(
                    relationship,
                    out sourceRect,
                    out targetRect);

                if (sourceRect.Contains(localMouse))
                {
                    BeginGuiEndpointDrag(relationship, true, localMouse);
                    return true;
                }

                if (targetRect.Contains(localMouse))
                {
                    BeginGuiEndpointDrag(relationship, false, localMouse);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 対象に応じた右クリックメニューを開く。
        /// </summary>
        private void HandleGuiRightClick(
            Rect rect,
            Vector2 localMouse)
        {
            ClassDefinition cls = HitTestNode(localMouse);

            if (cls != null)
            {
                selectedClassId = cls.Id;
                selectedRelationshipId = "";
                ShowGuiNodeMenu(cls);
                Repaint();
                return;
            }

            RelationshipDefinition relationship =
                HitTestRelationship(localMouse);

            if (relationship != null)
            {
                selectedRelationshipId = relationship.Id;
                selectedClassId = "";
                ShowGuiRelationshipMenu(relationship);
                Repaint();
                return;
            }

            Vector2 center = ToCanvas(
                localMouse + rect.position, rect);

            ShowGuiEmptyMenu(center);
        }

        /// <summary>
        /// 指定したキャンバス座標を中心にクラスカードを生成する。
        /// </summary>
        private void AddClassAt(
            ClassKind kind,
            Vector2 centerCanvasPosition)
        {
            RecordUndo();

            ClassDefinition cls = CreateGuiClassAt(
                kind, centerCanvasPosition);

            statusMessage = cls.Name + " を作成しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// Undo記録と保存をせずにクラスを生成する。呼び出し側が管理する。
        /// </summary>
        private ClassDefinition CreateGuiClassAt(
            ClassKind kind,
            Vector2 centerCanvasPosition)
        {
            ClassDefinition cls = new ClassDefinition();
            cls.Kind = kind;

            string baseName;

            switch (kind)
            {
                case ClassKind.AbstractClass:
                    baseName = "NewAbstractClass";
                    break;

                case ClassKind.Interface:
                    baseName = "INewInterface";
                    break;

                case ClassKind.Enum:
                    baseName = "NewEnum";
                    break;

                case ClassKind.Struct:
                    baseName = "NewStruct";
                    break;

                default:
                    baseName = "NewClass";
                    break;
            }

            cls.Name = UniqueClassName(baseName);

            if (kind == ClassKind.Enum)
            {
                cls.EnumValues.Add("None");
            }

            cls.X = centerCanvasPosition.x - cls.Width * 0.5f;
            cls.Y = centerCanvasPosition.y - NodeHeight(cls) * 0.5f;

            diagram.Classes.Add(cls);

            selectedClassId = cls.Id;
            selectedRelationshipId = "";
            showRules = false;

            EnsureNodeVisible(cls);

            return cls;
        }

        /// <summary>
        /// 空白部分の右クリックメニューを開く。
        /// </summary>
        private void ShowGuiEmptyMenu(Vector2 centerCanvasPosition)
        {
            GenericMenu menu = new GenericMenu();

            AddGuiClassMenuItems(menu, centerCanvasPosition);

            menu.AddSeparator("");

            menu.AddItem(
                new GUIContent("表示/全体表示"),
                false,
                FitView);

            menu.AddItem(
                new GUIContent("表示/リセット"),
                false,
                delegate
                {
                    zoom = 1f;
                    pan = new Vector2(24f, 24f);
                    Repaint();
                });

            menu.ShowAsContext();
        }

        /// <summary>
        /// 生成可能な全種類をメニューへ追加する。
        /// </summary>
        private void AddGuiClassMenuItems(
            GenericMenu menu,
            Vector2 centerCanvasPosition)
        {
            AddGuiClassMenuItem(
                menu, "Class", ClassKind.Class, centerCanvasPosition);

            AddGuiClassMenuItem(
                menu, "Abstract", ClassKind.AbstractClass, centerCanvasPosition);

            AddGuiClassMenuItem(
                menu, "Interface", ClassKind.Interface, centerCanvasPosition);

            AddGuiClassMenuItem(
                menu, "Enum", ClassKind.Enum, centerCanvasPosition);

            AddGuiClassMenuItem(
                menu, "Struct", ClassKind.Struct, centerCanvasPosition);
        }

        /// <summary>
        /// クラス生成メニュー項目を1件追加する。
        /// </summary>
        private void AddGuiClassMenuItem(
            GenericMenu menu,
            string label,
            ClassKind kind,
            Vector2 centerCanvasPosition)
        {
            menu.AddItem(
                new GUIContent(label),
                false,
                delegate
                {
                    AddClassAt(kind, centerCanvasPosition);
                });
        }

        /// <summary>
        /// カードの右クリックメニューを開く。
        /// </summary>
        private void ShowGuiNodeMenu(ClassDefinition cls)
        {
            string classId = cls.Id;
            GenericMenu menu = new GenericMenu();

            menu.AddItem(
                new GUIContent("名前変更"),
                false,
                delegate
                {
                    BeginGuiInlineEdit(classId);
                });

            menu.AddSeparator("");

            if (cls.Kind == ClassKind.Enum)
            {
                menu.AddItem(
                    new GUIContent("列挙値追加"),
                    false,
                    delegate
                    {
                        AddGuiEnumValue(classId);
                    });
            }
            else
            {
                if (cls.Kind != ClassKind.Interface)
                {
                    menu.AddItem(
                        new GUIContent("フィールド追加"),
                        false,
                        delegate
                        {
                            AddGuiField(classId);
                        });
                }

                menu.AddItem(
                    new GUIContent("プロパティ追加"),
                    false,
                    delegate
                    {
                        AddGuiProperty(classId);
                    });

                menu.AddItem(
                    new GUIContent("メソッド追加"),
                    false,
                    delegate
                    {
                        AddGuiMethod(classId);
                    });
            }

            menu.AddSeparator("");

            menu.AddItem(
                new GUIContent("複製"),
                false,
                delegate
                {
                    selectedClassId = classId;
                    DuplicateGuiSelectedClass();
                });

            AddGuiKindMenu(menu, classId);

            menu.AddSeparator("");

            AddGuiRelationshipMenu(menu, classId);

            menu.AddSeparator("");

            menu.AddItem(
                new GUIContent("削除"),
                false,
                delegate
                {
                    selectedClassId = classId;
                    selectedRelationshipId = "";
                    DeleteSelected();
                });

            menu.ShowAsContext();
        }

        /// <summary>
        /// 種類変更サブメニューを追加する。
        /// </summary>
        private void AddGuiKindMenu(
            GenericMenu menu,
            string classId)
        {
            ClassKind[] kinds =
            {
                ClassKind.Class,
                ClassKind.AbstractClass,
                ClassKind.Interface,
                ClassKind.Enum,
                ClassKind.Struct
            };

            string[] labels =
            {
                "Class",
                "Abstract",
                "Interface",
                "Enum",
                "Struct"
            };

            for (int i = 0; i < kinds.Length; i++)
            {
                ClassKind kind = kinds[i];
                string label = labels[i];

                menu.AddItem(
                    new GUIContent("種類変更/" + label),
                    false,
                    delegate
                    {
                        ChangeGuiClassKind(classId, kind);
                    });
            }
        }

        /// <summary>
        /// 接続元設定サブメニューを追加する。
        /// </summary>
        private void AddGuiRelationshipMenu(
            GenericMenu menu,
            string sourceId)
        {
            RelationshipKind[] kinds =
            {
                RelationshipKind.Inheritance,
                RelationshipKind.Realization,
                RelationshipKind.Association,
                RelationshipKind.Aggregation,
                RelationshipKind.Composition,
                RelationshipKind.Dependency
            };

            string[] labels =
            {
                "継承",
                "実装",
                "関連",
                "集約",
                "コンポジション",
                "依存"
            };

            for (int i = 0; i < kinds.Length; i++)
            {
                RelationshipKind kind = kinds[i];
                string label = labels[i];

                menu.AddItem(
                    new GUIContent("接続元に設定/" + label),
                    false,
                    delegate
                    {
                        if (diagram.FindClass(sourceId) == null)
                        {
                            statusMessage =
                                "接続元クラスが見つかりません。";
                            Repaint();
                            return;
                        }

                        connectMode = true;
                        connectSourceId = sourceId;
                        pendingRelationshipKind = kind;

                        statusMessage =
                            "接続先クラスをクリックしてください。Escでキャンセル。";

                        Repaint();
                    });
            }
        }

        /// <summary>
        /// 関係線の右クリックメニューを開く。
        /// </summary>
        private void ShowGuiRelationshipMenu(
            RelationshipDefinition relationship)
        {
            string relationshipId = relationship.Id;
            GenericMenu menu = new GenericMenu();

            RelationshipKind[] kinds =
            {
                RelationshipKind.Inheritance,
                RelationshipKind.Realization,
                RelationshipKind.Association,
                RelationshipKind.Aggregation,
                RelationshipKind.Composition,
                RelationshipKind.Dependency
            };

            string[] labels =
            {
                "継承",
                "実装",
                "関連",
                "集約",
                "コンポジション",
                "依存"
            };

            for (int i = 0; i < kinds.Length; i++)
            {
                RelationshipKind kind = kinds[i];
                string label = labels[i];

                menu.AddItem(
                    new GUIContent("種類変更/" + label),
                    relationship.Kind == kind,
                    delegate
                    {
                        ChangeGuiRelationshipKind(
                            relationshipId, kind);
                    });
            }

            menu.AddSeparator("");

            menu.AddItem(
                new GUIContent("ラベル編集（右パネル）"),
                false,
                delegate
                {
                    selectedRelationshipId = relationshipId;
                    selectedClassId = "";
                    showRules = false;
                    statusMessage =
                        "右パネルで関係ラベルを編集してください。";
                    Repaint();
                });

            menu.AddItem(
                new GUIContent("削除"),
                false,
                delegate
                {
                    DeleteGuiRelationship(relationshipId);
                });

            menu.ShowAsContext();
        }

        /// <summary>
        /// クラスの種類を変更する。
        /// </summary>
        private void ChangeGuiClassKind(
            string classId,
            ClassKind kind)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null)
            {
                statusMessage = "変更対象のクラスが見つかりません。";
                Repaint();
                return;
            }

            if (cls.Kind == kind)
            {
                return;
            }

            RecordUndo();

            cls.Kind = kind;

            if (kind == ClassKind.Enum && cls.EnumValues.Count == 0)
            {
                cls.EnumValues.Add("None");
            }

            // 右パネルの列挙値テキストバッファを読み直させる。
            enumTextBufferClassId = "";

            statusMessage = "クラスの種類を変更しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// 関係の種類を変更する。
        /// </summary>
        private void ChangeGuiRelationshipKind(
            string relationshipId,
            RelationshipKind kind)
        {
            RelationshipDefinition relationship =
                diagram.FindRelationship(relationshipId);

            if (relationship == null)
            {
                statusMessage = "関係が見つかりません。";
                Repaint();
                return;
            }

            if (relationship.Kind == kind)
            {
                return;
            }

            RecordUndo();

            relationship.Kind = kind;

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// 関係を削除する。
        /// </summary>
        private void DeleteGuiRelationship(string relationshipId)
        {
            RelationshipDefinition relationship =
                diagram.FindRelationship(relationshipId);

            if (relationship == null)
            {
                statusMessage = "削除対象の関係が見つかりません。";
                Repaint();
                return;
            }

            RecordUndo();

            diagram.Relationships.Remove(relationship);

            selectedRelationshipId = "";

            statusMessage = "関係を削除しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// フィールドを追加する。
        /// </summary>
        private void AddGuiField(string classId)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null || cls.Kind == ClassKind.Enum ||
                cls.Kind == ClassKind.Interface)
            {
                statusMessage = "この種類のクラスにはフィールドを追加できません。";
                Repaint();
                return;
            }

            RecordUndo();

            FieldDefinition field = new FieldDefinition();
            field.Name = UniqueMemberName(cls, "field");

            cls.Fields.Add(field);
            expandedMembers.Add(MemberKey(cls, field.Id));

            statusMessage = cls.Name + " にフィールドを追加しました。右パネルで編集できます。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// プロパティを追加する。
        /// </summary>
        private void AddGuiProperty(string classId)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null || cls.Kind == ClassKind.Enum)
            {
                statusMessage = "Enumにはプロパティを追加できません。";
                Repaint();
                return;
            }

            RecordUndo();

            PropertyDefinition property = new PropertyDefinition();
            property.Name = UniqueMemberName(cls, "Property");

            cls.Properties.Add(property);
            expandedMembers.Add(MemberKey(cls, property.Id));

            statusMessage = cls.Name + " にプロパティを追加しました。右パネルで編集できます。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// メソッドを追加する。
        /// </summary>
        private void AddGuiMethod(string classId)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null || cls.Kind == ClassKind.Enum)
            {
                statusMessage = "Enumにはメソッドを追加できません。";
                Repaint();
                return;
            }

            RecordUndo();

            MethodDefinition method = new MethodDefinition();
            method.Name = UniqueMemberName(cls, "Method");

            cls.Methods.Add(method);
            expandedMembers.Add(MemberKey(cls, method.Id));

            statusMessage = cls.Name + " にメソッドを追加しました。右パネルで編集できます。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// 一意な列挙値を追加する。
        /// </summary>
        private void AddGuiEnumValue(string classId)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null || cls.Kind != ClassKind.Enum)
            {
                statusMessage = "Enumが見つかりません。";
                Repaint();
                return;
            }

            RecordUndo();

            string baseName = "NewValue";
            string value = baseName;
            int suffix = 2;

            while (cls.EnumValues.Contains(value))
            {
                value = baseName + suffix;
                suffix++;
            }

            cls.EnumValues.Add(value);

            // 右パネルの列挙値テキストバッファを読み直させる。
            enumTextBufferClassId = "";

            statusMessage = cls.Name + " に列挙値を追加しました。右パネルで編集できます。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// シリアライザ往復で深いコピーを作って選択中クラスを複製する。
        /// </summary>
        private void DuplicateGuiSelectedClass()
        {
            ClassDefinition source =
                diagram.FindClass(selectedClassId);

            if (source == null)
            {
                statusMessage = "複製対象のクラスが見つかりません。";
                Repaint();
                return;
            }

            string sourceId = source.Id;
            string sourceName = source.Name;

            ClassDiagram cloneDiagram;

            try
            {
                cloneDiagram = DiagramSerializer.Deserialize(
                    DiagramSerializer.Serialize(diagram));
            }
            catch (Exception exception)
            {
                statusMessage =
                    "複製データの作成に失敗しました: " +
                    exception.Message;

                Repaint();
                return;
            }

            ClassDefinition clone = cloneDiagram.FindClass(sourceId);

            if (clone == null)
            {
                statusMessage = "複製データが見つかりません。";
                Repaint();
                return;
            }

            RecordUndo();

            clone.Id = Guid.NewGuid().ToString("N");
            clone.Name = UniqueClassName(sourceName);
            clone.X += 32f;
            clone.Y += 32f;

            for (int i = 0; i < clone.Fields.Count; i++)
            {
                clone.Fields[i].Id = Guid.NewGuid().ToString("N");
            }

            for (int i = 0; i < clone.Properties.Count; i++)
            {
                clone.Properties[i].Id = Guid.NewGuid().ToString("N");
            }

            for (int i = 0; i < clone.Methods.Count; i++)
            {
                clone.Methods[i].Id = Guid.NewGuid().ToString("N");
            }

            diagram.Classes.Add(clone);

            selectedClassId = clone.Id;
            selectedRelationshipId = "";
            enumTextBufferClassId = "";

            statusMessage = sourceName + " を複製しました。";

            EnsureNodeVisible(clone);

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// インライン名前編集を開始する。
        /// </summary>
        private void BeginGuiInlineEdit(string classId)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null)
            {
                statusMessage = "編集対象のクラスが見つかりません。";
                Repaint();
                return;
            }

            _guiInlineEditing = true;
            _guiInlineClassId = cls.Id;
            _guiInlineValue = cls.Name ?? "";
            _guiInlineFocusPending = true;

            Repaint();
        }

        /// <summary>
        /// インライン編集を取消する。
        /// </summary>
        private void CancelGuiInlineEdit()
        {
            _guiInlineEditing = false;
            _guiInlineClassId = "";
            _guiInlineValue = "";
            _guiInlineFocusPending = false;

            GUI.FocusControl(null);
            Repaint();
        }

        /// <summary>
        /// インライン編集を確定する。同名は許容し警告を表示する。
        /// </summary>
        private void CommitGuiInlineEdit()
        {
            if (!_guiInlineEditing)
            {
                return;
            }

            ClassDefinition cls = diagram.FindClass(_guiInlineClassId);

            if (cls == null)
            {
                CancelGuiInlineEdit();
                statusMessage = "編集対象が見つかりません。";
                return;
            }

            string newName = (_guiInlineValue ?? "").Trim();

            if (newName.Length == 0)
            {
                CancelGuiInlineEdit();
                statusMessage = "空の名前は設定できません。";
                return;
            }

            if (newName == cls.Name)
            {
                CancelGuiInlineEdit();
                return;
            }

            RecordUndo();

            cls.Name = newName;

            bool duplicateName = false;

            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition other = diagram.Classes[i];

                if (other != null &&
                    other.Id != cls.Id &&
                    other.Name == newName)
                {
                    duplicateName = true;
                    break;
                }
            }

            _guiInlineEditing = false;
            _guiInlineClassId = "";
            _guiInlineValue = "";
            _guiInlineFocusPending = false;

            GUI.FocusControl(null);

            statusMessage = duplicateName
                ? "クラス名を変更しました。同名のクラスがあります。右パネルで確認してください。"
                : "クラス名を変更しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// インライン編集TextFieldの矩形を返す。
        /// </summary>
        private Rect GetGuiInlineRect(ClassDefinition cls)
        {
            Rect nodeRect = NodeScreenRect(cls);

            return new Rect(
                nodeRect.x + 8f,
                nodeRect.y + 4f,
                Mathf.Max(20f, nodeRect.width - 16f),
                Mathf.Max(16f, 22f * zoom));
        }

        /// <summary>
        /// インライン名前TextFieldを描き、保留中のフォーカスを適用する。
        /// </summary>
        private void DrawGuiInlineEditor()
        {
            ClassDefinition cls = diagram.FindClass(_guiInlineClassId);

            if (cls == null)
            {
                CancelGuiInlineEdit();
                return;
            }

            GUI.SetNextControlName("ClassDiagramInlineName");

            _guiInlineValue = GUI.TextField(
                GetGuiInlineRect(cls),
                _guiInlineValue,
                EditorStyles.textField);

            if (_guiInlineFocusPending)
            {
                EditorGUI.FocusTextInControl(
                    "ClassDiagramInlineName");

                _guiInlineFocusPending = false;
            }
        }

        /// <summary>
        /// クイックアクションバーの矩形を返す。
        /// </summary>
        private Rect GetGuiQuickBarRect(ClassDefinition cls)
        {
            int buttonCount = GetGuiQuickActionCount(cls);
            float width = buttonCount * GUI_QUICK_BUTTON_WIDTH;

            Rect nodeRect = NodeScreenRect(cls);

            float x = Mathf.Clamp(
                nodeRect.x,
                0f,
                Mathf.Max(0f, lastCanvasRect.width - width));

            float y = nodeRect.y - GUI_QUICK_BAR_HEIGHT - 3f;

            if (y < 0f)
            {
                y = nodeRect.yMax + 3f;
            }

            return new Rect(
                x,
                y,
                width,
                GUI_QUICK_BAR_HEIGHT);
        }

        /// <summary>
        /// 種類に応じたクイックアクション数を返す。
        /// </summary>
        private int GetGuiQuickActionCount(ClassDefinition cls)
        {
            if (cls.Kind == ClassKind.Enum)
            {
                return 4;
            }

            if (cls.Kind == ClassKind.Interface)
            {
                return 5;
            }

            return 6;
        }

        /// <summary>
        /// リサイズハンドルの矩形を返す。
        /// </summary>
        private Rect GetGuiResizeRect(Rect nodeRect)
        {
            return new Rect(
                nodeRect.xMax - GUI_HANDLE_SIZE,
                nodeRect.yMax - GUI_HANDLE_SIZE,
                GUI_HANDLE_SIZE,
                GUI_HANDLE_SIZE);
        }

        /// <summary>
        /// 接続ポート4か所の矩形を返す。
        /// </summary>
        private GuiPortRects GetGuiPortRects(Rect nodeRect)
        {
            float half = GUI_PORT_SIZE * 0.5f;

            return new GuiPortRects(
                new Rect(
                    nodeRect.center.x - half,
                    nodeRect.y - half,
                    GUI_PORT_SIZE,
                    GUI_PORT_SIZE),
                new Rect(
                    nodeRect.center.x - half,
                    nodeRect.yMax - half,
                    GUI_PORT_SIZE,
                    GUI_PORT_SIZE),
                new Rect(
                    nodeRect.x - half,
                    nodeRect.center.y - half,
                    GUI_PORT_SIZE,
                    GUI_PORT_SIZE),
                new Rect(
                    nodeRect.xMax - half,
                    nodeRect.center.y - half,
                    GUI_PORT_SIZE,
                    GUI_PORT_SIZE));
        }

        /// <summary>
        /// 点がポート上ならその中心を返す。
        /// </summary>
        private bool TryGetGuiPortAtPoint(
            Rect nodeRect,
            Vector2 point,
            out Vector2 portCenter)
        {
            GuiPortRects ports = GetGuiPortRects(nodeRect);

            if (ports.Top.Contains(point))
            {
                portCenter = ports.Top.center;
                return true;
            }

            if (ports.Bottom.Contains(point))
            {
                portCenter = ports.Bottom.center;
                return true;
            }

            if (ports.Left.Contains(point))
            {
                portCenter = ports.Left.center;
                return true;
            }

            if (ports.Right.Contains(point))
            {
                portCenter = ports.Right.center;
                return true;
            }

            portCenter = Vector2.zero;
            return false;
        }

        /// <summary>
        /// 選択中カードの操作部品を描く。
        /// </summary>
        private void DrawGuiNodeControls(ClassDefinition cls)
        {
            Rect nodeRect = NodeScreenRect(cls);

            DrawGuiPorts(nodeRect);

            if (cls.Id == selectedClassId)
            {
                DrawGuiResizeHandle(nodeRect);
                DrawGuiQuickBar(cls);
            }
        }

        /// <summary>
        /// 接続ポート4か所を描く。
        /// </summary>
        private void DrawGuiPorts(Rect nodeRect)
        {
            GuiPortRects ports = GetGuiPortRects(nodeRect);

            DrawGuiPort(ports.Top);
            DrawGuiPort(ports.Bottom);
            DrawGuiPort(ports.Left);
            DrawGuiPort(ports.Right);
        }

        /// <summary>
        /// 接続ポート1か所を描きカーソルを登録する。
        /// </summary>
        private void DrawGuiPort(Rect rect)
        {
            EditorGUI.DrawRect(
                rect,
                EditorGUIUtility.isProSkin
                    ? new Color(0.25f, 0.72f, 1f)
                    : new Color(0.05f, 0.43f, 0.85f));

            EditorGUIUtility.AddCursorRect(
                rect, MouseCursor.Link);
        }

        /// <summary>
        /// リサイズハンドルを描きカーソルを登録する。
        /// </summary>
        private void DrawGuiResizeHandle(Rect nodeRect)
        {
            Rect rect = GetGuiResizeRect(nodeRect);

            EditorGUI.DrawRect(
                rect,
                EditorGUIUtility.isProSkin
                    ? new Color(0.8f, 0.8f, 0.8f)
                    : new Color(0.35f, 0.35f, 0.35f));

            EditorGUIUtility.AddCursorRect(
                rect, MouseCursor.ResizeUpLeft);
        }

        /// <summary>
        /// クイックアクションバーを描く。
        /// </summary>
        private void DrawGuiQuickBar(ClassDefinition cls)
        {
            Rect bar = GetGuiQuickBarRect(cls);

            string[] labels;

            if (cls.Kind == ClassKind.Enum)
            {
                labels = new string[]
                {
                    "+列挙値",
                    "名前",
                    "複製",
                    "削除"
                };
            }
            else if (cls.Kind == ClassKind.Interface)
            {
                labels = new string[]
                {
                    "+プロパティ",
                    "+メソッド",
                    "名前",
                    "複製",
                    "削除"
                };
            }
            else
            {
                labels = new string[]
                {
                    "+フィールド",
                    "+プロパティ",
                    "+メソッド",
                    "名前",
                    "複製",
                    "削除"
                };
            }

            EditorGUI.DrawRect(
                bar,
                EditorGUIUtility.isProSkin
                    ? new Color(0.12f, 0.12f, 0.12f)
                    : new Color(0.76f, 0.76f, 0.76f));

            float buttonWidth = bar.width / labels.Length;

            for (int i = 0; i < labels.Length; i++)
            {
                Rect buttonRect = new Rect(
                    bar.x + i * buttonWidth,
                    bar.y,
                    buttonWidth,
                    bar.height);

                if (GUI.Button(
                    buttonRect,
                    labels[i],
                    EditorStyles.miniButton))
                {
                    HandleGuiQuickAction(cls.Id, i);
                }
            }
        }

        /// <summary>
        /// クイックアクションを1件実行する。
        /// </summary>
        private void HandleGuiQuickAction(
            string classId,
            int actionIndex)
        {
            ClassDefinition cls = diagram.FindClass(classId);

            if (cls == null)
            {
                statusMessage = "操作対象のクラスが見つかりません。";
                Repaint();
                return;
            }

            if (cls.Kind == ClassKind.Enum)
            {
                switch (actionIndex)
                {
                    case 0:
                        AddGuiEnumValue(classId);
                        break;

                    case 1:
                        BeginGuiInlineEdit(classId);
                        break;

                    case 2:
                        selectedClassId = classId;
                        DuplicateGuiSelectedClass();
                        break;

                    case 3:
                        selectedClassId = classId;
                        selectedRelationshipId = "";
                        DeleteSelected();
                        break;
                }

                return;
            }

            if (cls.Kind == ClassKind.Interface)
            {
                switch (actionIndex)
                {
                    case 0:
                        AddGuiProperty(classId);
                        break;

                    case 1:
                        AddGuiMethod(classId);
                        break;

                    case 2:
                        BeginGuiInlineEdit(classId);
                        break;

                    case 3:
                        selectedClassId = classId;
                        DuplicateGuiSelectedClass();
                        break;

                    case 4:
                        selectedClassId = classId;
                        selectedRelationshipId = "";
                        DeleteSelected();
                        break;
                }

                return;
            }

            switch (actionIndex)
            {
                case 0:
                    AddGuiField(classId);
                    break;

                case 1:
                    AddGuiProperty(classId);
                    break;

                case 2:
                    AddGuiMethod(classId);
                    break;

                case 3:
                    BeginGuiInlineEdit(classId);
                    break;

                case 4:
                    selectedClassId = classId;
                    DuplicateGuiSelectedClass();
                    break;

                case 5:
                    selectedClassId = classId;
                    selectedRelationshipId = "";
                    DeleteSelected();
                    break;
            }
        }

        /// <summary>
        /// カード幅リサイズを開始する。
        /// </summary>
        private void BeginGuiResize(
            ClassDefinition cls,
            Vector2 localMouse)
        {
            ClearLegacyCanvasInteraction();

            _guiResizing = true;
            _guiResizeClassId = cls.Id;
            _guiResizeStartWidth = cls.Width;
            _guiResizeStartMouse = localMouse;
            _guiResizeSnapshot = DiagramSerializer.Serialize(diagram);
        }

        /// <summary>
        /// リサイズ中の幅を更新する。
        /// </summary>
        private void HandleGuiResizeDrag(Vector2 localMouse)
        {
            ClassDefinition cls = diagram.FindClass(_guiResizeClassId);

            if (cls == null)
            {
                CancelGuiResize();
                statusMessage = "リサイズ対象が見つかりません。";
                return;
            }

            float delta = (localMouse.x - _guiResizeStartMouse.x) / zoom;

            cls.Width = Mathf.Clamp(
                _guiResizeStartWidth + delta,
                GUI_MINIMUM_WIDTH,
                GUI_MAXIMUM_WIDTH);

            Repaint();
        }

        /// <summary>
        /// リサイズを確定し、変化があればUndoを1回記録する。
        /// </summary>
        private void CompleteGuiResize()
        {
            ClassDefinition cls = diagram.FindClass(_guiResizeClassId);

            if (cls != null &&
                !Mathf.Approximately(cls.Width, _guiResizeStartWidth))
            {
                PushUndoSnapshot(_guiResizeSnapshot);
                SaveStateToEditorPrefs();
            }

            _guiResizing = false;
            _guiResizeClassId = "";
            _guiResizeSnapshot = "";

            Repaint();
        }

        /// <summary>
        /// リサイズを取消して元の幅へ戻す。
        /// </summary>
        private void CancelGuiResize()
        {
            ClassDefinition cls = diagram.FindClass(_guiResizeClassId);

            if (cls != null)
            {
                cls.Width = _guiResizeStartWidth;
            }

            _guiResizing = false;
            _guiResizeClassId = "";
            _guiResizeSnapshot = "";

            statusMessage = "幅の変更をキャンセルしました。";

            Repaint();
        }

        /// <summary>
        /// 選択中／ホバー中カードの表示ポート上なら接続ドラッグを開始する。
        /// </summary>
        private bool TryBeginGuiPortDragAt(Vector2 localMouse)
        {
            ClassDefinition selected = diagram.FindClass(selectedClassId);
            ClassDefinition hovered = diagram.FindClass(_guiHoveredClassId);

            Vector2 portPosition;

            if (selected != null &&
                TryGetGuiPortAtPoint(
                    NodeScreenRect(selected), localMouse, out portPosition))
            {
                BeginGuiPortDrag(selected, portPosition);
                return true;
            }

            if (hovered != null &&
                (selected == null || hovered.Id != selected.Id) &&
                TryGetGuiPortAtPoint(
                    NodeScreenRect(hovered), localMouse, out portPosition))
            {
                BeginGuiPortDrag(hovered, portPosition);
                return true;
            }

            return false;
        }

        /// <summary>
        /// ポートからの接続ドラッグを開始する。
        /// </summary>
        private void BeginGuiPortDrag(
            ClassDefinition cls,
            Vector2 portPosition)
        {
            ClearLegacyCanvasInteraction();

            _guiPortDragging = true;
            _guiPortSourceId = cls.Id;
            _guiPortStart = portPosition;
            _guiPortCurrent = portPosition;

            selectedClassId = cls.Id;
            selectedRelationshipId = "";

            statusMessage =
                "接続先のクラスへドラッグしてください。Escでキャンセル。";

            Repaint();
        }

        /// <summary>
        /// ポートドラッグを完了する。
        /// </summary>
        private void CompleteGuiPortDrag(
            Rect rect,
            Vector2 localMouse)
        {
            Vector2 movement = localMouse - _guiPortStart;
            string sourceId = _guiPortSourceId;

            _guiPortDragging = false;
            _guiPortSourceId = "";

            if (movement.magnitude <= GUI_DRAG_THRESHOLD)
            {
                Repaint();
                return;
            }

            if (!rect.Contains(localMouse + rect.position))
            {
                statusMessage = "接続ドラッグをキャンセルしました。";
                Repaint();
                return;
            }

            ClassDefinition source = diagram.FindClass(sourceId);

            if (source == null)
            {
                statusMessage = "接続元クラスが見つかりません。";
                Repaint();
                return;
            }

            ClassDefinition target = HitTestNode(localMouse);

            if (target != null)
            {
                CreateGuiRelationship(source.Id, target.Id);
                return;
            }

            Vector2 centerCanvasPosition = ToCanvas(
                localMouse + rect.position, rect);

            ShowGuiConnectCreateMenu(
                source.Id, centerCanvasPosition);
        }

        /// <summary>
        /// ポートドラッグを取消する。
        /// </summary>
        private void CancelGuiPortDrag()
        {
            _guiPortDragging = false;
            _guiPortSourceId = "";

            statusMessage = "接続ドラッグをキャンセルしました。";

            Repaint();
        }

        /// <summary>
        /// 関係線端点の付け替えドラッグを開始する。
        /// </summary>
        private void BeginGuiEndpointDrag(
            RelationshipDefinition relationship,
            bool isSource,
            Vector2 localMouse)
        {
            ClearLegacyCanvasInteraction();

            Rect sourceRect;
            Rect targetRect;

            GetGuiRelationshipEndpointRects(
                relationship,
                out sourceRect,
                out targetRect);

            _guiEndpointDragging = true;
            _guiEndpointRelationshipId = relationship.Id;
            _guiEndpointIsSource = isSource;

            _guiEndpointOriginalClassId = isSource
                ? relationship.SourceId
                : relationship.TargetId;

            // プレビュー線は固定側の端点からマウスへ引く。
            _guiEndpointFixedPoint = isSource
                ? targetRect.center
                : sourceRect.center;

            _guiEndpointMouseStart = localMouse;
            _guiEndpointCurrent = localMouse;
        }

        /// <summary>
        /// 端点付け替えを完了する。
        /// </summary>
        private void CompleteGuiEndpointDrag(Vector2 localMouse)
        {
            string relationshipId = _guiEndpointRelationshipId;
            bool isSource = _guiEndpointIsSource;
            string originalClassId = _guiEndpointOriginalClassId;

            _guiEndpointDragging = false;
            _guiEndpointRelationshipId = "";

            RelationshipDefinition relationship =
                diagram.FindRelationship(relationshipId);

            if (relationship == null)
            {
                statusMessage = "付け替え対象の関係が見つかりません。";
                Repaint();
                return;
            }

            if (Vector2.Distance(_guiEndpointMouseStart, localMouse) <=
                GUI_DRAG_THRESHOLD)
            {
                Repaint();
                return;
            }

            ClassDefinition target = HitTestNode(localMouse);

            if (target == null)
            {
                statusMessage = "接続先クラスが見つかりません。";
                Repaint();
                return;
            }

            string otherEndpointId = isSource
                ? relationship.TargetId
                : relationship.SourceId;

            if (target.Id == otherEndpointId)
            {
                statusMessage =
                    "接続元と接続先を同じクラスにはできません。";
                Repaint();
                return;
            }

            if (target.Id == originalClassId)
            {
                Repaint();
                return;
            }

            RecordUndo();

            if (isSource)
            {
                relationship.SourceId = target.Id;
            }
            else
            {
                relationship.TargetId = target.Id;
            }

            statusMessage = "関係の端点を変更しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// 端点付け替えを取消する。
        /// </summary>
        private void CancelGuiEndpointDrag()
        {
            _guiEndpointDragging = false;
            _guiEndpointRelationshipId = "";

            statusMessage = "端点変更をキャンセルしました。";

            Repaint();
        }

        /// <summary>
        /// 進行中のポート／リサイズ／端点ドラッグを処理する。
        /// </summary>
        private bool HandleGuiActiveDrag(
            Event current,
            Rect rect,
            Vector2 localMouse)
        {
            if (current.type == EventType.MouseDrag)
            {
                if (_guiPortDragging)
                {
                    _guiPortCurrent = localMouse;
                    Repaint();
                    current.Use();
                    return true;
                }

                if (_guiResizing)
                {
                    HandleGuiResizeDrag(localMouse);
                    current.Use();
                    return true;
                }

                if (_guiEndpointDragging)
                {
                    _guiEndpointCurrent = localMouse;
                    Repaint();
                    current.Use();
                    return true;
                }
            }

            if (current.type == EventType.MouseUp)
            {
                if (_guiPortDragging)
                {
                    CompleteGuiPortDrag(rect, localMouse);
                    current.Use();
                    return true;
                }

                if (_guiResizing)
                {
                    CompleteGuiResize();
                    current.Use();
                    return true;
                }

                if (_guiEndpointDragging)
                {
                    CompleteGuiEndpointDrag(localMouse);
                    current.Use();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 新規カードを作って接続するメニューを開く。
        /// </summary>
        private void ShowGuiConnectCreateMenu(
            string sourceId,
            Vector2 centerCanvasPosition)
        {
            GenericMenu menu = new GenericMenu();

            AddGuiConnectCreateItem(
                menu, "Class", ClassKind.Class,
                sourceId, centerCanvasPosition);

            AddGuiConnectCreateItem(
                menu, "Abstract", ClassKind.AbstractClass,
                sourceId, centerCanvasPosition);

            AddGuiConnectCreateItem(
                menu, "Interface", ClassKind.Interface,
                sourceId, centerCanvasPosition);

            AddGuiConnectCreateItem(
                menu, "Enum", ClassKind.Enum,
                sourceId, centerCanvasPosition);

            AddGuiConnectCreateItem(
                menu, "Struct", ClassKind.Struct,
                sourceId, centerCanvasPosition);

            menu.ShowAsContext();
        }

        /// <summary>
        /// 生成して接続するメニュー項目を1件追加する。
        /// </summary>
        private void AddGuiConnectCreateItem(
            GenericMenu menu,
            string label,
            ClassKind kind,
            string sourceId,
            Vector2 centerCanvasPosition)
        {
            menu.AddItem(
                new GUIContent(label),
                false,
                delegate
                {
                    ClassDefinition source =
                        diagram.FindClass(sourceId);

                    if (source == null)
                    {
                        statusMessage = "接続元クラスが削除されています。";
                        Repaint();
                        return;
                    }

                    // 生成と接続を1回のUndoで戻せるようにする。
                    RecordUndo();

                    ClassDefinition target = CreateGuiClassAt(
                        kind, centerCanvasPosition);

                    RelationshipDefinition relationship =
                        new RelationshipDefinition();

                    relationship.SourceId = source.Id;
                    relationship.TargetId = target.Id;
                    relationship.Kind = pendingRelationshipKind;

                    diagram.Relationships.Add(relationship);

                    selectedClassId = "";
                    selectedRelationshipId = relationship.Id;

                    statusMessage =
                        target.Name + " を作成して接続しました。";

                    SaveStateToEditorPrefs();
                    Repaint();
                });
        }

        /// <summary>
        /// 現在の関係種別で関係を作成する。
        /// </summary>
        private void CreateGuiRelationship(
            string sourceId,
            string targetId)
        {
            ClassDefinition source = diagram.FindClass(sourceId);
            ClassDefinition target = diagram.FindClass(targetId);

            if (source == null || target == null)
            {
                statusMessage = "接続対象のクラスが見つかりません。";
                Repaint();
                return;
            }

            if (source.Id == target.Id)
            {
                statusMessage =
                    "自分自身への接続は作成できません。";
                Repaint();
                return;
            }

            RecordUndo();

            RelationshipDefinition relationship =
                new RelationshipDefinition();

            relationship.SourceId = source.Id;
            relationship.TargetId = target.Id;
            relationship.Kind = pendingRelationshipKind;

            diagram.Relationships.Add(relationship);

            selectedRelationshipId = relationship.Id;
            selectedClassId = "";

            statusMessage = "関係を作成しました。";

            SaveStateToEditorPrefs();
            Repaint();
        }

        /// <summary>
        /// 接続プレビュー線と接続先候補ハイライトを描く。
        /// </summary>
        private void DrawGuiConnectionPreview()
        {
            if (!_guiPortDragging && !_guiEndpointDragging)
            {
                return;
            }

            Vector2 start;
            Vector2 end;

            if (_guiPortDragging)
            {
                start = _guiPortStart;
                end = _guiPortCurrent;
            }
            else
            {
                start = _guiEndpointFixedPoint;
                end = _guiEndpointCurrent;
            }

            Color previousColor = Handles.color;

            try
            {
                Handles.color = new Color(0.25f, 0.75f, 1f);

                Handles.DrawDottedLine(start, end, 4f);

                ClassDefinition candidate = HitTestNode(end);

                if (candidate != null)
                {
                    string forbiddenId = "";

                    if (_guiPortDragging)
                    {
                        forbiddenId = _guiPortSourceId;
                    }
                    else
                    {
                        RelationshipDefinition relationship =
                            diagram.FindRelationship(
                                _guiEndpointRelationshipId);

                        if (relationship != null)
                        {
                            forbiddenId = _guiEndpointIsSource
                                ? relationship.TargetId
                                : relationship.SourceId;
                        }
                    }

                    Color highlight = candidate.Id == forbiddenId
                        ? new Color(1f, 0.2f, 0.2f, 0.22f)
                        : new Color(0.2f, 1f, 0.45f, 0.22f);

                    EditorGUI.DrawRect(
                        NodeScreenRect(candidate),
                        highlight);
                }
            }
            finally
            {
                Handles.color = previousColor;
            }
        }

        /// <summary>
        /// 関係線両端のハンドル矩形を返す。
        /// </summary>
        private void GetGuiRelationshipEndpointRects(
            RelationshipDefinition relationship,
            out Rect sourceRect,
            out Rect targetRect)
        {
            sourceRect = new Rect();
            targetRect = new Rect();

            ClassDefinition source =
                diagram.FindClass(relationship.SourceId);

            ClassDefinition target =
                diagram.FindClass(relationship.TargetId);

            if (source == null || target == null)
            {
                return;
            }

            Rect sourceNode = NodeScreenRect(source);
            Rect targetNode = NodeScreenRect(target);

            Vector2 sourcePoint = RectEdgePoint(
                sourceNode, targetNode.center);

            Vector2 targetPoint = RectEdgePoint(
                targetNode, sourceNode.center);

            float half = GUI_HANDLE_SIZE * 0.5f;

            sourceRect = new Rect(
                sourcePoint.x - half,
                sourcePoint.y - half,
                GUI_HANDLE_SIZE,
                GUI_HANDLE_SIZE);

            targetRect = new Rect(
                targetPoint.x - half,
                targetPoint.y - half,
                GUI_HANDLE_SIZE,
                GUI_HANDLE_SIZE);
        }

        /// <summary>
        /// 選択中の関係線の端点ハンドルを描く。
        /// </summary>
        private void DrawGuiRelationshipHandles(
            RelationshipDefinition relationship)
        {
            Rect sourceRect;
            Rect targetRect;

            GetGuiRelationshipEndpointRects(
                relationship,
                out sourceRect,
                out targetRect);

            if (sourceRect.width <= 0f ||
                targetRect.width <= 0f)
            {
                return;
            }

            EditorGUI.DrawRect(
                sourceRect,
                new Color(1f, 0.65f, 0.1f));

            EditorGUI.DrawRect(
                targetRect,
                new Color(1f, 0.65f, 0.1f));

            EditorGUIUtility.AddCursorRect(
                sourceRect, MouseCursor.Link);

            EditorGUIUtility.AddCursorRect(
                targetRect, MouseCursor.Link);
        }

        /// <summary>
        /// キャンバス左下に小さな操作ヒントを描く。
        /// </summary>
        private void DrawGuiCanvasHint(Rect rect)
        {
            string hint = _guiPortDragging
                ? "接続先へドラッグ / 空白で離すと新規作成 / Escでキャンセル"
                : _guiEndpointDragging
                    ? "接続先クラスへドラッグ / Escでキャンセル"
                    : "ダブルクリック: 作成・名前変更  |  右クリック: メニュー  |  右ドラッグ: パン  |  F2: 名前変更";

            GUIStyle style = EditorStyles.miniLabel;
            float width = Mathf.Min(
                GUI_HINT_MAXIMUM_WIDTH,
                Mathf.Max(180f, rect.width - 16f));

            Vector2 size = style.CalcSize(new GUIContent(hint));
            float hintWidth = Mathf.Min(width, size.x + 12f);

            Rect hintRect = new Rect(
                8f,
                rect.height - 24f,
                hintWidth,
                18f);

            Color background = EditorGUIUtility.isProSkin
                ? new Color(0f, 0f, 0f, 0.48f)
                : new Color(1f, 1f, 1f, 0.72f);

            EditorGUI.DrawRect(hintRect, background);

            GUI.Label(
                new Rect(
                    hintRect.x + 5f,
                    hintRect.y,
                    hintRect.width - 10f,
                    hintRect.height),
                hint,
                style);
        }

        /// <summary>
        /// 接続ポート4か所の矩形を保持する。
        /// </summary>
        private struct GuiPortRects
        {
            public readonly Rect Top;
            public readonly Rect Bottom;
            public readonly Rect Left;
            public readonly Rect Right;

            public GuiPortRects(
                Rect top,
                Rect bottom,
                Rect left,
                Rect right)
            {
                Top = top;
                Bottom = bottom;
                Left = left;
                Right = right;
            }
        }
    }
}
