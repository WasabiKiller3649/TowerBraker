using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace ClassDiagramEditor.Core
{
    /// <summary>
    /// Versioned shared JSON format. Export writes the version 2 shape used
    /// by the external HTML tool (lowercase kind values, fromId/toId/type
    /// relationships, isStatic/isVirtual/... member flags, params, and
    /// unity.base "mono"/"scriptable" with unity.lifecycle), plus the
    /// version 1 keys earlier builds of this package wrote, so either tool
    /// can read the other's files. Import additionally tolerates aliases
    /// (nodes/edges, kind/type, position objects, modifier lists,
    /// name-based relationship endpoints, Japanese labels).
    /// </summary>
    public static class DiagramSerializer
    {
        public static string Serialize(ClassDiagram diagram)
        {
            if (diagram == null) diagram = new ClassDiagram();
            Dictionary<string, object> root = new Dictionary<string, object>();
            // Unknown keys first; known keys below always win.
            AddExtensionData(root, diagram.ExtensionData);
            root["format"] = "class-diagram";
            root["version"] = (double)ClassDiagram.CurrentVersion;
            root["name"] = diagram.Name ?? "ClassDiagram";

            List<object> classes = new List<object>();
            if (diagram.Classes != null)
            {
                for (int i = 0; i < diagram.Classes.Count; i++)
                {
                    if (diagram.Classes[i] != null)
                        classes.Add(WriteClass(diagram.Classes[i]));
                }
            }
            root["classes"] = classes;

            List<object> relationships = new List<object>();
            for (int i = 0; diagram.Relationships != null &&
                 i < diagram.Relationships.Count; i++)
            {
                RelationshipDefinition rel = diagram.Relationships[i];
                if (rel == null) continue;
                Dictionary<string, object> item = new Dictionary<string, object>();
                item["id"] = rel.Id ?? "";
                item["fromId"] = rel.SourceId ?? "";
                item["toId"] = rel.TargetId ?? "";
                item["type"] = RelationshipKindName(rel.Kind);
                item["sourceId"] = rel.SourceId ?? "";
                item["targetId"] = rel.TargetId ?? "";
                item["kind"] = rel.Kind.ToString();
                item["label"] = rel.Label ?? "";
                relationships.Add(item);
            }
            root["relationships"] = relationships;
            return MiniJson.Write(root);
        }

        private static Dictionary<string, object> WriteClass(ClassDefinition cls)
        {
            Dictionary<string, object> item = new Dictionary<string, object>();
            AddExtensionData(item, cls.ExtensionData);
            item["id"] = cls.Id ?? "";
            item["name"] = cls.Name ?? "";
            item["namespace"] = cls.Namespace ?? "";
            item["access"] = cls.Access ?? "public";
            item["kind"] = ClassKindName(cls.Kind);
            // Explicit abstract flag (including false) so a class
            // changed back from abstract is not revived by a stale
            // modifiers list retained by the other tool.
            item["isAbstract"] = cls.Kind == ClassKind.AbstractClass;
            item["abstract"] = cls.Kind == ClassKind.AbstractClass;
            item["isSealed"] = cls.IsSealed;
            item["sealed"] = cls.IsSealed;
            item["isStatic"] = cls.IsStatic;
            item["static"] = cls.IsStatic;
            List<object> classModifiers = new List<object>();
            if (cls.Kind == ClassKind.AbstractClass)
                classModifiers.Add("abstract");
            if (cls.IsSealed) classModifiers.Add("sealed");
            if (cls.IsStatic) classModifiers.Add("static");
            // Always written (possibly empty) so removing the last
            // modifier overwrites a stale retained list.
            item["modifiers"] = classModifiers;
            item["baseClass"] = cls.BaseClass ?? "";
            item["interfaces"] = cls.Interfaces ?? "";
            item["x"] = (double)cls.X;
            item["y"] = (double)cls.Y;
            item["width"] = (double)cls.Width;

            List<object> fields = new List<object>();
            for (int i = 0; cls.Fields != null && i < cls.Fields.Count; i++)
            {
                FieldDefinition f = cls.Fields[i];
                if (f == null) continue;
                Dictionary<string, object> fd = new Dictionary<string, object>();
                fd["id"] = f.Id ?? "";
                fd["access"] = f.Access ?? "private";
                fd["isStatic"] = f.IsStatic;
                fd["isReadonly"] = f.IsReadonly;
                fd["isConst"] = f.IsConst;
                fd["static"] = f.IsStatic;
                fd["readonly"] = f.IsReadonly;
                fd["const"] = f.IsConst;
                fd["name"] = f.Name ?? "";
                fd["type"] = f.Type ?? "";
                fd["defaultValue"] = f.DefaultValue ?? "";
                Dictionary<string, object> unity = new Dictionary<string, object>();
                unity["serializeField"] = f.SerializeField;
                unity["serializeReference"] = f.SerializeReference;
                unity["header"] = f.Header ?? "";
                unity["tooltip"] = f.Tooltip ?? "";
                // The HTML tool treats a non-empty rangeMin/rangeMax pair
                // (or a non-empty min) as "attribute enabled", so disabled
                // attributes are written as empty strings there. The
                // explicit *Enabled keys keep this package's own reading
                // unambiguous.
                unity["rangeMin"] = f.RangeEnabled ? (f.RangeMin ?? "0") : "";
                unity["rangeMax"] = f.RangeEnabled ? (f.RangeMax ?? "1") : "";
                unity["min"] = f.MinEnabled ? (f.MinValue ?? "0") : "";
                unity["rangeEnabled"] = f.RangeEnabled;
                unity["rangeMinValue"] = f.RangeMin ?? "0";
                unity["rangeMaxValue"] = f.RangeMax ?? "1";
                unity["minEnabled"] = f.MinEnabled;
                unity["minValue"] = f.MinValue ?? "0";
                unity["hideInInspector"] = f.HideInInspector;
                fd["unity"] = unity;
                fields.Add(fd);
            }
            item["fields"] = fields;

            List<object> properties = new List<object>();
            for (int i = 0; cls.Properties != null && i < cls.Properties.Count; i++)
            {
                PropertyDefinition p = cls.Properties[i];
                if (p == null) continue;
                Dictionary<string, object> pd = new Dictionary<string, object>();
                pd["id"] = p.Id ?? "";
                pd["access"] = p.Access ?? "public";
                pd["isStatic"] = p.IsStatic;
                pd["isVirtual"] = p.IsVirtual;
                pd["isOverride"] = p.IsOverride;
                pd["isAbstract"] = p.IsAbstract;
                pd["static"] = p.IsStatic;
                pd["virtual"] = p.IsVirtual;
                pd["override"] = p.IsOverride;
                pd["abstract"] = p.IsAbstract;
                pd["name"] = p.Name ?? "";
                pd["type"] = p.Type ?? "";
                pd["getter"] = p.HasGetter;
                // The HTML tool spells "no setter" as "none".
                pd["setter"] = string.IsNullOrEmpty(p.Setter) ? "none" : p.Setter;
                properties.Add(pd);
            }
            item["properties"] = properties;

            List<object> methods = new List<object>();
            for (int i = 0; cls.Methods != null && i < cls.Methods.Count; i++)
            {
                MethodDefinition m = cls.Methods[i];
                if (m == null) continue;
                Dictionary<string, object> md = new Dictionary<string, object>();
                md["id"] = m.Id ?? "";
                md["access"] = m.Access ?? "public";
                md["isStatic"] = m.IsStatic;
                md["isVirtual"] = m.IsVirtual;
                md["isOverride"] = m.IsOverride;
                md["isAbstract"] = m.IsAbstract;
                md["static"] = m.IsStatic;
                md["virtual"] = m.IsVirtual;
                md["override"] = m.IsOverride;
                md["abstract"] = m.IsAbstract;
                md["name"] = m.Name ?? "";
                md["returnType"] = m.ReturnType ?? "void";
                List<object> parameters = new List<object>();
                for (int j = 0; m.Parameters != null &&
                     j < m.Parameters.Count; j++)
                {
                    if (m.Parameters[j] == null) continue;
                    Dictionary<string, object> param = new Dictionary<string, object>();
                    param["name"] = m.Parameters[j].Name ?? "";
                    param["type"] = m.Parameters[j].Type ?? "";
                    param["defaultValue"] = m.Parameters[j].DefaultValue ?? "";
                    parameters.Add(param);
                }
                md["params"] = parameters;
                md["parameters"] = parameters;
                Dictionary<string, object> unity = new Dictionary<string, object>();
                unity["isCoroutine"] = m.IsCoroutine;
                unity["coroutine"] = m.IsCoroutine;
                unity["contextMenu"] = m.ContextMenu ?? "";
                md["unity"] = unity;
                methods.Add(md);
            }
            item["methods"] = methods;

            List<object> enumValues = new List<object>();
            for (int i = 0; cls.EnumValues != null && i < cls.EnumValues.Count; i++)
            {
                if (cls.EnumValues[i] != null) enumValues.Add(cls.EnumValues[i]);
            }
            item["enumValues"] = enumValues;

            Dictionary<string, object> unityClass = new Dictionary<string, object>();
            // The HTML tool spells the Unity base class "mono" /
            // "scriptable" / "none" and the lifecycle list "lifecycle".
            unityClass["base"] = cls.UnityBase == UnityBaseKind.MonoBehaviour ? "mono"
                : cls.UnityBase == UnityBaseKind.ScriptableObject ? "scriptable"
                : "none";
            List<object> lifecycle = new List<object>();
            for (int i = 0; cls.LifecycleMethods != null && i < cls.LifecycleMethods.Count; i++)
            {
                if (cls.LifecycleMethods[i] != null)
                    lifecycle.Add(cls.LifecycleMethods[i]);
            }
            unityClass["lifecycle"] = lifecycle;
            unityClass["lifecycleMethods"] = lifecycle;
            unityClass["requireComponent"] = cls.RequireComponent ?? "";
            unityClass["disallowMultiple"] = cls.DisallowMultipleComponent;
            unityClass["disallowMultipleComponent"] = cls.DisallowMultipleComponent;
            // In the HTML tool createAssetMenu is the menu name string
            // (empty means no attribute); the explicit keys below keep the
            // enabled flag and file name unambiguous for this package.
            unityClass["createAssetMenu"] = cls.CreateAssetMenu
                ? (string.IsNullOrEmpty(cls.CreateAssetMenuName)
                    ? "ScriptableObjects/" + (cls.Name ?? "NewClass")
                    : cls.CreateAssetMenuName)
                : "";
            unityClass["createAssetMenuEnabled"] = cls.CreateAssetMenu;
            unityClass["createAssetMenuName"] = cls.CreateAssetMenuName ?? "";
            unityClass["createAssetMenuFileName"] = cls.CreateAssetMenuFileName ?? "";
            unityClass["addComponentMenu"] = cls.AddComponentMenu ?? "";
            item["unity"] = unityClass;
            return item;
        }

        private static void AddExtensionData(
            Dictionary<string, object> target,
            Dictionary<string, object> extensionData)
        {
            AddExtensionData(target, extensionData, null);
        }

        private static void AddExtensionData(
            Dictionary<string, object> target,
            Dictionary<string, object> extensionData,
            List<string> warnings)
        {
            if (target == null || extensionData == null) return;
            foreach (KeyValuePair<string, object> pair in extensionData)
            {
                if (pair.Key == null || target.ContainsKey(pair.Key)) continue;
                object copy;
                if (TryDeepCopyJson(pair.Value, 0,
                        new HashSet<object>(new ReferenceComparer()),
                        warnings, pair.Key, out copy))
                {
                    target[pair.Key] = copy;
                }
                // Cyclic or too-deep values are skipped (with a warning
                // when a warning list is available).
            }
        }

        private sealed class ReferenceComparer : IEqualityComparer<object>
        {
            public new bool Equals(object x, object y)
            {
                return object.ReferenceEquals(x, y);
            }

            public int GetHashCode(object obj)
            {
                return obj == null ? 0 : RuntimeHelpers.GetHashCode(obj);
            }
        }

        // Well below MiniJson.MaxDepth (200): extension data sits a
        // few levels below the root (root -> classes -> class), so
        // copying up to the JSON limit could still overflow on write
        // and make Serialize throw. 180 leaves ample headroom.
        private const int MaxExtensionDepth = 180;

        private static bool TryDeepCopyJson(
            object value, int depth, HashSet<object> path,
            List<string> warnings, string key, out object copy)
        {
            copy = value;
            Dictionary<string, object> dict =
                value as Dictionary<string, object>;
            List<object> list = value as List<object>;
            if (dict == null && list == null) return true;
            if (depth > MaxExtensionDepth)
            {
                if (warnings != null)
                {
                    warnings.Add("拡張データ '" + key +
                        "' が深すぎるためスキップしました。");
                }
                copy = null;
                return false;
            }
            if (path.Contains(value))
            {
                if (warnings != null)
                {
                    warnings.Add("拡張データ '" + key +
                        "' に循環参照があるためスキップしました。");
                }
                copy = null;
                return false;
            }
            path.Add(value);
            try
            {
                if (dict != null)
                {
                    Dictionary<string, object> dictCopy =
                        new Dictionary<string, object>();
                    foreach (KeyValuePair<string, object> pair in dict)
                    {
                        if (pair.Key == null) continue;
                        object child;
                        if (TryDeepCopyJson(pair.Value, depth + 1, path,
                                warnings, key + "." + pair.Key, out child))
                        {
                            dictCopy[pair.Key] = child;
                        }
                    }
                    copy = dictCopy;
                    return true;
                }
                List<object> listCopy = new List<object>();
                for (int i = 0; i < list.Count; i++)
                {
                    object child;
                    if (TryDeepCopyJson(list[i], depth + 1, path,
                            warnings, key + "[" + i + "]", out child))
                    {
                        listCopy.Add(child);
                    }
                    else
                    {
                        // Keep positions stable for cyclic/deep items.
                        listCopy.Add(null);
                    }
                }
                copy = listCopy;
                return true;
            }
            finally
            {
                path.Remove(value);
            }
        }

        private static Dictionary<string, object> CaptureExtensionData(
            Dictionary<string, object> item, HashSet<string> knownKeys)
        {
            return CaptureExtensionData(item, knownKeys, null);
        }

        private static Dictionary<string, object> CaptureExtensionData(
            Dictionary<string, object> item, HashSet<string> knownKeys,
            List<string> warnings)
        {
            Dictionary<string, object> extension =
                new Dictionary<string, object>();
            if (item == null) return extension;
            foreach (KeyValuePair<string, object> pair in item)
            {
                if (pair.Key == null) continue;
                if (knownKeys != null && knownKeys.Contains(pair.Key))
                    continue;
                object copy;
                if (TryDeepCopyJson(pair.Value, 0,
                        new HashSet<object>(new ReferenceComparer()),
                        warnings, pair.Key, out copy))
                {
                    extension[pair.Key] = copy;
                }
            }
            return extension;
        }

        private static readonly string[] ClassListKeys =
            new string[] { "classes", "nodes", "types", "items", "classDefinitions" };
        private static readonly string[] RelationshipListKeys =
            new string[]
            {
                "relationships", "edges", "links", "connections",
                "relations", "relationshipDefinitions"
            };

        // One present key spelling (exact or case-variant) with a
        // non-null value, in canonical-first priority order.
        private sealed class KeyEntry
        {
            public string Key;
            public object Value;
            public int Priority;
            public bool Exact;
        }

        // Collect every present spelling of the given keys (including
        // case variants such as "Classes"), canonical key first and
        // exact spelling before case variants. Null values mean
        // "not specified" and are skipped, so alias keys are only
        // read when the canonical key is absent or null. An empty
        // canonical value is a deliberate deletion and always wins
        // over stale alias content.
        private static List<KeyEntry> CollectKeyEntries(
            Dictionary<string, object> dict, string[] keys)
        {
            List<KeyEntry> entries = new List<KeyEntry>();
            if (dict == null || keys == null) return entries;
            foreach (KeyValuePair<string, object> pair in dict)
            {
                if (pair.Key == null || pair.Value == null) continue;
                for (int i = 0; i < keys.Length; i++)
                {
                    if (keys[i] == null) continue;
                    if (string.Equals(pair.Key, keys[i],
                            StringComparison.OrdinalIgnoreCase))
                    {
                        KeyEntry entry = new KeyEntry();
                        entry.Key = pair.Key;
                        entry.Value = pair.Value;
                        entry.Priority = i;
                        entry.Exact = pair.Key == keys[i];
                        entries.Add(entry);
                        break;
                    }
                }
            }
            entries.Sort(delegate(KeyEntry a, KeyEntry b)
            {
                if (a.Priority != b.Priority)
                    return a.Priority.CompareTo(b.Priority);
                if (a.Exact != b.Exact) return a.Exact ? -1 : 1;
                return string.CompareOrdinal(a.Key, b.Key);
            });
            return entries;
        }

        private static bool JsonContentEquals(object a, object b)
        {
            if (object.ReferenceEquals(a, b)) return true;
            try
            {
                return MiniJson.Write(a) == MiniJson.Write(b);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void WarnDroppedAlias(
            List<string> warnings, string description,
            string winnerKey, string aliasKey, bool winnerEmpty)
        {
            if (warnings == null) return;
            warnings.Add(description + "は正規キー '" + winnerKey +
                "' を読み込み、内容の異なる別名キー '" + aliasKey +
                "' は読み込みませんでした。" +
                (winnerEmpty
                    ? "（正規キーが空のため、削除済みの内容は復活させません。）"
                    : ""));
        }

        // Returns the canonical key's array, or null when no key
        // holds a non-null value. An empty canonical array wins over
        // alias content (deliberate deletion); differing alias
        // content is dropped with a warning, never silently. A
        // type-invalid alias is ignored with a warning when another
        // key is readable; only when nothing is readable is it a
        // format error.
        private static List<object> RequireArrayIfPresent(
            Dictionary<string, object> dict, string description,
            params string[] keys)
        {
            return RequireArrayIfPresent(dict, description, null, keys);
        }

        private static List<object> RequireArrayIfPresent(
            Dictionary<string, object> dict, string description,
            List<string> warnings, params string[] keys)
        {
            List<KeyEntry> entries = CollectKeyEntries(dict, keys);
            KeyEntry winner = null;
            List<object> winnerList = null;
            for (int i = 0; i < entries.Count; i++)
            {
                List<object> list = entries[i].Value as List<object>;
                if (list == null && entries[i].Value is string)
                {
                    // A string form is readable: an empty canonical
                    // string is a deliberate deletion and wins over
                    // stale alias content (fields:"" must not revive
                    // fieldDefinitions), and a non-empty string is a
                    // comma-separated list (enumValues:"A, B").
                    list = new List<object>();
                    List<string> parts =
                        JsonUtil.GetStringList(dict, entries[i].Key);
                    for (int j = 0; j < parts.Count; j++)
                        list.Add(parts[j]);
                }
                if (list == null &&
                    entries[i].Value is Dictionary<string, object>)
                {
                    // Single-object form, e.g. fields:{"name":"hp"}.
                    list = new List<object> { entries[i].Value };
                }
                if (list == null)
                {
                    if (warnings != null)
                    {
                        warnings.Add(description + "のキー '" +
                            entries[i].Key +
                            "' は配列ではないため無視しました。");
                    }
                    continue;
                }
                if (winner == null)
                {
                    winner = entries[i];
                    winnerList = list;
                    continue;
                }
                if (!JsonContentEquals(winnerList, list))
                {
                    WarnDroppedAlias(warnings, description,
                        winner.Key, entries[i].Key,
                        winnerList.Count == 0);
                }
            }
            // No readable key: return null (callers treat it as an
            // absent list; the mandatory class list then fails as
            // "not class-diagram JSON"). A type-invalid member list
            // must not reject the whole diagram.
            return winnerList;
        }

        // String-list variant of the same canonical-key rule, used
        // for interfaces / modifiers / lifecycle. Values may be a
        // comma-separated string or an array.
        private static List<string> ReadStringListCanonical(
            Dictionary<string, object> dict, List<string> warnings,
            string description, params string[] keys)
        {
            List<KeyEntry> entries = CollectKeyEntries(dict, keys);
            KeyEntry winner = null;
            List<string> winnerList = null;
            for (int i = 0; i < entries.Count; i++)
            {
                if (!(entries[i].Value is string) &&
                    !(entries[i].Value is List<object>))
                {
                    if (warnings != null)
                    {
                        warnings.Add(description + "のキー '" +
                            entries[i].Key +
                            "' は文字列でも配列でもないため無視しました。");
                    }
                    continue;
                }
                List<string> values =
                    JsonUtil.GetStringList(dict, entries[i].Key);
                if (winner == null)
                {
                    winner = entries[i];
                    winnerList = values;
                    continue;
                }
                bool same = winnerList.Count == values.Count;
                for (int j = 0; same && j < values.Count; j++)
                    same = winnerList[j] == values[j];
                if (!same)
                {
                    WarnDroppedAlias(warnings, description,
                        winner.Key, entries[i].Key,
                        winnerList.Count == 0);
                }
            }
            return winnerList ?? new List<string>();
        }

        // Presence-aware bool: distinguishes "key absent / value not
        // a bool" from an explicit false. String forms ("true",
        // "off", ...) are interpreted by JsonUtil.GetBool.
        private static bool TryGetBoolValue(
            Dictionary<string, object> dict, out bool value,
            params string[] keys)
        {
            value = false;
            if (dict == null || keys == null) return false;
            List<KeyEntry> entries = CollectKeyEntries(dict, keys);
            if (entries.Count == 0) return false;
            string key = entries[0].Key;
            bool whenTrue = JsonUtil.GetBool(dict, true, key);
            bool whenFalse = JsonUtil.GetBool(dict, false, key);
            if (whenTrue != whenFalse) return false;
            value = whenTrue;
            return true;
        }

        private static string NewId()
        {
            return Guid.NewGuid().ToString("N");
        }

        private static string EnsureUniqueId(
            string id, HashSet<string> used, List<string> warnings,
            string description)
        {
            string trimmed = (id ?? "").Trim();
            if (trimmed.Length == 0 || used.Contains(trimmed))
            {
                string reassigned = NewId();
                if (warnings != null)
                {
                    warnings.Add(description + "のIDが" +
                        (trimmed.Length == 0 ? "空" : "重複") +
                        "していたため再採番しました。");
                }
                used.Add(reassigned);
                return reassigned;
            }
            used.Add(trimmed);
            return trimmed;
        }

        public static ClassDiagram Deserialize(string json)
        {
            object parsed = MiniJson.Parse(json);
            Dictionary<string, object> root = JsonUtil.AsDict(parsed);
            if (root == null)
            {
                throw new FormatException("クラス図JSONのルートはオブジェクトである必要があります。");
            }

            // A class list is mandatory: never accept unrelated JSON as
            // an empty diagram.
            List<string> earlyWarnings = new List<string>();
            List<object> classItems = RequireArrayIfPresent(
                root, "クラス一覧", earlyWarnings, ClassListKeys);
            if (classItems == null)
            {
                // A missing class list, or one that is explicitly
                // null, means this is not class-diagram JSON (an
                // empty diagram is written as "classes": []).
                throw new FormatException(
                    "クラス図JSONにクラス一覧（classes）がありません。");
            }
            List<object> relItems = RequireArrayIfPresent(
                root, "関係線一覧", earlyWarnings, RelationshipListKeys);

            ClassDiagram diagram = new ClassDiagram();
            double versionValue = JsonUtil.GetDouble(
                root, ClassDiagram.CurrentVersion, "version", "formatVersion");
            diagram.Version = double.IsNaN(versionValue) ||
                double.IsInfinity(versionValue) ||
                versionValue < 0.0 || versionValue > 1000.0
                ? ClassDiagram.CurrentVersion
                : (int)versionValue;
            diagram.Name = JsonUtil.GetString(root, "ClassDiagram", "name", "title", "diagramName");
            diagram.LoadWarnings.AddRange(earlyWarnings);
            diagram.ExtensionData = CaptureExtensionData(
                root, RootKnownKeys(), diagram.LoadWarnings);

            for (int i = 0; i < classItems.Count; i++)
            {
                Dictionary<string, object> item = JsonUtil.AsDict(classItems[i]);
                if (item == null)
                {
                    diagram.LoadWarnings.Add(
                        "クラス一覧の " + (i + 1) +
                        " 件目はオブジェクトではないため読み飛ばしました。");
                    continue;
                }
                diagram.Classes.Add(ReadClass(item, i, diagram.LoadWarnings));
            }

            // Empty/duplicate class IDs are reassigned; the first class
            // keeps its ID so relationships bind to it.
            HashSet<string> classIds = new HashSet<string>();
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                diagram.Classes[i].Id = EnsureUniqueId(
                    diagram.Classes[i].Id, classIds, diagram.LoadWarnings,
                    "クラス '" + diagram.Classes[i].Name + "'");
            }
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition cls = diagram.Classes[i];
                // Member IDs only need to be unique within their class.
                HashSet<string> memberIds = new HashSet<string>();
                for (int j = 0; j < cls.Fields.Count; j++)
                    cls.Fields[j].Id = EnsureUniqueId(cls.Fields[j].Id,
                        memberIds, diagram.LoadWarnings,
                        "フィールド '" + cls.Fields[j].Name + "'");
                for (int j = 0; j < cls.Properties.Count; j++)
                    cls.Properties[j].Id = EnsureUniqueId(cls.Properties[j].Id,
                        memberIds, diagram.LoadWarnings,
                        "プロパティ '" + cls.Properties[j].Name + "'");
                for (int j = 0; j < cls.Methods.Count; j++)
                    cls.Methods[j].Id = EnsureUniqueId(cls.Methods[j].Id,
                        memberIds, diagram.LoadWarnings,
                        "メソッド '" + cls.Methods[j].Name + "'");
            }

            int droppedRelationships = 0;
            if (relItems != null)
            {
                HashSet<string> relationshipIds = new HashSet<string>();
                for (int i = 0; i < relItems.Count; i++)
                {
                    Dictionary<string, object> item = JsonUtil.AsDict(relItems[i]);
                    if (item == null)
                    {
                        droppedRelationships++;
                        diagram.LoadWarnings.Add(
                            "関係線一覧の " + (i + 1) +
                            " 件目はオブジェクトではないため破棄しました。");
                        continue;
                    }
                    RelationshipDefinition rel = new RelationshipDefinition();
                    rel.Id = EnsureUniqueId(
                        JsonUtil.GetString(item, rel.Id, "id"),
                        relationshipIds, diagram.LoadWarnings, "関係線");
                    // HTML version 2 canonical keys win over legacy keys.
                    string source = JsonUtil.GetString(item, "",
                        "fromId", "sourceId", "source", "from",
                        "sourceClass", "startId", "childId");
                    string target = JsonUtil.GetString(item, "",
                        "toId", "targetId", "target", "to",
                        "targetClass", "endId", "parentId");
                    rel.SourceId = ResolveEndpoint(diagram, source);
                    rel.TargetId = ResolveEndpoint(diagram, target);
                    rel.Kind = ParseRelationshipKind(JsonUtil.GetString(item, "Association",
                        "type", "kind", "relationType", "relationshipType", "relation"));
                    rel.Label = JsonUtil.GetString(item, "", "label", "name", "text");
                    if (rel.SourceId.Length > 0 && rel.TargetId.Length > 0)
                    {
                        diagram.Relationships.Add(rel);
                    }
                    else
                    {
                        droppedRelationships++;
                        diagram.LoadWarnings.Add(
                            "関係線を破棄しました: 接続元 '" + source +
                            "' / 接続先 '" + target +
                            "' のどちらか（または両方）が見つかりません。");
                    }
                }
            }
            if (droppedRelationships > 0)
            {
                diagram.LoadWarnings.Add(
                    "解決できない関係線を " + droppedRelationships +
                    " 件破棄しました。");
            }
            CapLoadWarnings(diagram.LoadWarnings);
            return diagram;
        }

        private const int MaxLoadWarnings = 50;

        private static void CapLoadWarnings(List<string> warnings)
        {
            if (warnings == null || warnings.Count <= MaxLoadWarnings)
                return;
            int omitted = warnings.Count - MaxLoadWarnings;
            warnings.RemoveRange(MaxLoadWarnings, omitted);
            warnings.Add("他 " + omitted +
                " 件の読み込み警告を省略しました。");
        }

        private static HashSet<string> RootKnownKeys()
        {
            HashSet<string> keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] known = new string[]
            {
                "format", "version", "formatVersion",
                "name", "title", "diagramName"
            };
            for (int i = 0; i < known.Length; i++) keys.Add(known[i]);
            for (int i = 0; i < ClassListKeys.Length; i++) keys.Add(ClassListKeys[i]);
            for (int i = 0; i < RelationshipListKeys.Length; i++)
                keys.Add(RelationshipListKeys[i]);
            return keys;
        }

        private static HashSet<string> ClassKnownKeys()
        {
            return new HashSet<string>(new string[]
            {
                "id", "key", "name", "title", "label", "className",
                "namespace", "ns", "nameSpace",
                "access", "accessModifier", "visibility",
                "modifier", "modifiers", "modifierList",
                "isSealed", "sealed", "isStatic", "static",
                "isAbstract", "abstract",
                "kind", "classKind", "type", "category",
                "baseClass", "base", "extends", "superClass",
                "parentClass", "inheritance",
                "interfaces", "implements", "implementedInterfaces", "interface",
                "position", "pos", "location", "x", "left", "y", "top",
                "width", "w",
                "fields", "fieldDefinitions",
                "properties", "propertyDefinitions",
                "methods", "methodDefinitions", "members",
                "enumValues", "values", "enumMembers",
                "unity", "unitySettings", "unityBase", "unityBaseKind",
                "monoBehaviour", "isMonoBehaviour",
                "scriptableObject", "isScriptableObject",
                "lifecycle", "lifecycleMethods", "unityLifecycle", "events"
            }, StringComparer.OrdinalIgnoreCase);
        }

        public static ClassDiagram Clone(ClassDiagram diagram)
        {
            return Deserialize(Serialize(diagram));
        }

        private static string ResolveEndpoint(ClassDiagram diagram, string endpoint)
        {
            if (diagram == null || string.IsNullOrEmpty(endpoint))
                return "";
            string trimmed = endpoint.Trim();
            if (trimmed.Length == 0) return "";
            ClassDefinition byId = diagram.FindClass(trimmed);
            if (byId != null) return (byId.Id ?? "").Trim();
            ClassDefinition byName = diagram.FindClassByName(trimmed);
            return byName != null ? (byName.Id ?? "").Trim() : "";
        }

        // Access may be a string ("protected internal") or a list
        // (["protected", "internal"]). Compound values such as
        // "public static" also carry non-access modifiers; see
        // AccessHasModifier.
        private static string ReadAccess(
            Dictionary<string, object> item, string fallback,
            List<string> warnings = null, string description = null)
        {
            object value = JsonUtil.Get(item,
                "access", "accessModifier", "visibility");
            if (value == null) return fallback;
            string text = value as string;
            List<object> list = value as List<object>;
            if (text == null && list != null)
            {
                List<string> parts = new List<string>();
                for (int i = 0; i < list.Count; i++)
                {
                    string part = list[i] as string;
                    if (part != null && part.Trim().Length > 0)
                        parts.Add(part.Trim());
                }
                text = string.Join(" ", parts.ToArray());
            }
            if (text == null) return fallback;
            string normalized = NormalizeAccessCore(text);
            if (normalized != null) return normalized;
            if (warnings != null && text.Trim().Length > 0)
            {
                warnings.Add((description ?? "メンバー") +
                    "のアクセス修飾子 '" + text.Trim() +
                    "' は解釈できない（矛盾する指定を含む）ため '" +
                    fallback + "' として読み込みました。");
            }
            return NormalizeAccess(fallback, "private");
        }

        // True when a compound access value ("public static" or
        // ["public", "static"]) contains the given modifier token.
        private static bool AccessHasModifier(
            Dictionary<string, object> item, string modifier)
        {
            object value = JsonUtil.Get(item,
                "access", "accessModifier", "visibility");
            List<string> texts = new List<string>();
            string text = value as string;
            if (text != null) texts.Add(text);
            List<object> list = value as List<object>;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    string part = list[i] as string;
                    if (part != null) texts.Add(part);
                }
            }
            for (int i = 0; i < texts.Count; i++)
            {
                string[] tokens = texts[i].ToLowerInvariant().Split(
                    new char[] { ' ', ',', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);
                for (int j = 0; j < tokens.Length; j++)
                {
                    if (tokens[j] == modifier) return true;
                }
            }
            return false;
        }

        private static List<string> DedupePreserveOrder(List<string> values)
        {
            List<string> result = new List<string>();
            HashSet<string> seen = new HashSet<string>();
            if (values == null) return result;
            for (int i = 0; i < values.Count; i++)
            {
                string value = (values[i] ?? "").Trim();
                if (value.Length == 0 || seen.Contains(value)) continue;
                seen.Add(value);
                result.Add(value);
            }
            return result;
        }

        private static ClassDefinition ReadClass(
            Dictionary<string, object> item, int index,
            List<string> warnings)
        {
            ClassDefinition cls = new ClassDefinition();
            cls.ExtensionData = CaptureExtensionData(
                item, ClassKnownKeys(), warnings);
            cls.Id = JsonUtil.GetString(item, cls.Id, "id", "key").Trim();
            cls.Name = JsonUtil.GetString(item, "NewClass", "name", "title", "label", "className");
            cls.Namespace = JsonUtil.GetString(item, "", "namespace", "ns", "nameSpace");
            string classDescription = "クラス '" + cls.Name + "'";
            List<string> classModifiers = ReadModifiers(
                item, warnings, classDescription);
            cls.Access = ReadAccess(item,
                AccessFromModifiers(classModifiers, "public"),
                warnings, classDescription);
            string kindText = JsonUtil.GetString(item, "Class",
                "kind", "classKind", "type", "category");
            cls.Kind = ParseClassKind(kindText);
            // "sealed class" / "static class" kinds and abstract /
            // sealed / static modifier lists are preserved instead
            // of being silently dropped.
            bool kindSealed, kindStatic, kindAbstract;
            ClassKindModifiers(kindText,
                out kindSealed, out kindStatic, out kindAbstract);
            bool explicitFlag;
            cls.IsSealed = TryGetBoolValue(item, out explicitFlag,
                    "isSealed", "sealed")
                ? explicitFlag
                : kindSealed || classModifiers.Contains("sealed");
            cls.IsStatic = TryGetBoolValue(item, out explicitFlag,
                    "isStatic", "static")
                ? explicitFlag
                : kindStatic || classModifiers.Contains("static") ||
                  AccessHasModifier(item, "static");
            // An explicit isAbstract flag (true or false) is
            // canonical: isAbstract:false must not be revived by a
            // stale modifiers:["abstract"] or kind text retained by
            // the other tool.
            bool hasAbstractFlag = TryGetBoolValue(item,
                out explicitFlag, "isAbstract", "abstract");
            bool abstractFlag = hasAbstractFlag
                ? explicitFlag
                : kindAbstract || classModifiers.Contains("abstract");
            if (hasAbstractFlag && !explicitFlag &&
                (kindAbstract || classModifiers.Contains("abstract")) &&
                warnings != null)
            {
                warnings.Add(classDescription +
                    "は isAbstract:false が明示されているため、" +
                    "古い abstract 指定は読み込みませんでした。");
            }
            if (abstractFlag && cls.IsStatic && warnings != null)
            {
                warnings.Add(classDescription +
                    "は abstract と static が両方指定されているため、" +
                    "abstract を解除して読み込みました。");
            }
            if (abstractFlag && !cls.IsStatic &&
                (cls.Kind == ClassKind.Class ||
                 cls.Kind == ClassKind.AbstractClass))
            {
                cls.Kind = ClassKind.AbstractClass;
            }
            else if ((!abstractFlag || cls.IsStatic) &&
                     cls.Kind == ClassKind.AbstractClass)
            {
                cls.Kind = ClassKind.Class;
            }
            if (cls.Kind == ClassKind.AbstractClass && cls.IsSealed)
            {
                if (warnings != null)
                {
                    warnings.Add(classDescription +
                        "は abstract と sealed が両方指定されているため、" +
                        "sealed を解除して読み込みました。");
                }
                cls.IsSealed = false;
            }
            cls.BaseClass = JsonUtil.GetString(item, "",
                "baseClass", "base", "extends", "superClass", "parentClass", "inheritance");
            List<string> interfaces = DedupePreserveOrder(
                ReadStringListCanonical(item, warnings,
                    classDescription + "のインターフェース一覧",
                    "interfaces", "implements",
                    "implementedInterfaces", "interface"));
            cls.Interfaces = string.Join(", ", interfaces.ToArray());

            Dictionary<string, object> position = JsonUtil.AsDict(
                JsonUtil.Get(item, "position", "pos", "location"));
            bool hasX = JsonUtil.Get(item, "x", "left") != null ||
                        JsonUtil.Get(position, "x", "left") != null;
            bool hasY = JsonUtil.Get(item, "y", "top") != null ||
                        JsonUtil.Get(position, "y", "top") != null;
            if (position != null)
            {
                cls.X = (float)JsonUtil.GetDouble(position, cls.X, "x", "left");
                cls.Y = (float)JsonUtil.GetDouble(position, cls.Y, "y", "top");
            }
            // Top-level x/y win over the position object when present.
            if (JsonUtil.Get(item, "x", "left") != null)
                cls.X = (float)JsonUtil.GetDouble(item, cls.X, "x", "left");
            if (JsonUtil.Get(item, "y", "top") != null)
                cls.Y = (float)JsonUtil.GetDouble(item, cls.Y, "y", "top");
            cls.Width = (float)JsonUtil.GetDouble(item, cls.Width, "width", "w");
            if (float.IsNaN(cls.Width) || float.IsInfinity(cls.Width) ||
                cls.Width <= 0f)
            {
                cls.Width = 230f;
            }
            // Only correct extreme widths; ordinary sizes are preserved.
            if (cls.Width < 20f) cls.Width = 20f;
            if (cls.Width > 10000f) cls.Width = 10000f;
            float gridX = 80f + (index % 4) * 280f;
            float gridY = 80f + (index / 4) * 240f;
            // (0, 0) is a real position when x/y keys are present; grid
            // placement is only for missing or non-finite coordinates.
            if (!hasX || float.IsNaN(cls.X) || float.IsInfinity(cls.X))
                cls.X = gridX;
            if (!hasY || float.IsNaN(cls.Y) || float.IsInfinity(cls.Y))
                cls.Y = gridY;
            cls.X = Math.Max(-10000000f, Math.Min(10000000f, cls.X));
            cls.Y = Math.Max(-10000000f, Math.Min(10000000f, cls.Y));

            // Enum values first so generic members can merge into them.
            List<object> enumItems = RequireArrayIfPresent(
                item, "列挙値一覧", warnings,
                "enumValues", "values", "enumMembers");
            cls.EnumValues = ReadEnumValues(enumItems);

            ReadMembers(item, cls, warnings,
                enumItems != null && enumItems.Count == 0);

            if (cls.Kind == ClassKind.Enum && cls.EnumValues.Count == 0 && cls.Fields.Count > 0)
            {
                // Some tools store enum members as fields.
                for (int i = 0; i < cls.Fields.Count; i++) cls.EnumValues.Add(cls.Fields[i].Name);
                cls.Fields.Clear();
            }

            Dictionary<string, object> unity = JsonUtil.AsDict(JsonUtil.Get(item, "unity", "unitySettings"));
            // An explicit unity.base (including "none" and "") is
            // canonical: stale auxiliary keys (unityBase,
            // monoBehaviour:true, a MonoBehaviour baseClass, ...)
            // must not revive a removed Unity base. Only a missing
            // or null unity.base falls back to the top-level key.
            bool hasUnityObjectBase =
                JsonUtil.Has(unity, "base", "unityBase", "baseKind",
                    "inheritance") &&
                JsonUtil.Get(unity, "base", "unityBase", "baseKind",
                    "inheritance") != null;
            bool hasTopLevelUnityBase =
                JsonUtil.Has(item, "unityBase", "unityBaseKind") &&
                JsonUtil.Get(item, "unityBase", "unityBaseKind") != null;
            bool hasExplicitUnityBase =
                hasUnityObjectBase || hasTopLevelUnityBase;
            string unityBase = hasUnityObjectBase
                ? JsonUtil.GetString(unity, "",
                    "base", "unityBase", "baseKind", "inheritance")
                : JsonUtil.GetString(item, "",
                    "unityBase", "unityBaseKind");
            if (hasUnityObjectBase && hasTopLevelUnityBase &&
                warnings != null)
            {
                string topLevel = JsonUtil.GetString(item, "",
                    "unityBase", "unityBaseKind");
                if (topLevel.Trim().Length > 0 &&
                    topLevel.Trim() != unityBase.Trim())
                {
                    warnings.Add(classDescription +
                        "のUnity基底は unity.base を読み込み、" +
                        "内容の異なる unityBase は読み込みませんでした。");
                }
            }
            cls.UnityBase = ParseUnityBase(unityBase);
            if (!hasExplicitUnityBase)
            {
                if (JsonUtil.GetBool(item, false, "monoBehaviour", "isMonoBehaviour") ||
                    JsonUtil.GetBool(unity, false, "monoBehaviour", "isMonoBehaviour"))
                {
                    cls.UnityBase = UnityBaseKind.MonoBehaviour;
                }
                if (JsonUtil.GetBool(item, false, "scriptableObject", "isScriptableObject") ||
                    JsonUtil.GetBool(unity, false, "scriptableObject", "isScriptableObject"))
                {
                    cls.UnityBase = UnityBaseKind.ScriptableObject;
                }
                if (cls.BaseClass == "MonoBehaviour") cls.UnityBase = UnityBaseKind.MonoBehaviour;
                if (cls.BaseClass == "ScriptableObject") cls.UnityBase = UnityBaseKind.ScriptableObject;
            }

            // Canonical "lifecycle" wins over legacy
            // "lifecycleMethods"; an empty canonical list is a
            // deliberate deletion and does not revive alias content.
            List<string> lifecycle;
            if (CollectKeyEntries(unity, new string[]
                    {
                        "lifecycle", "lifecycleMethods",
                        "unityLifecycle", "events"
                    }).Count > 0)
            {
                lifecycle = ReadStringListCanonical(unity, warnings,
                    classDescription + "のライフサイクル一覧",
                    "lifecycle", "lifecycleMethods",
                    "unityLifecycle", "events");
            }
            else
            {
                lifecycle = ReadStringListCanonical(item, warnings,
                    classDescription + "のライフサイクル一覧",
                    "lifecycle", "lifecycleMethods", "unityLifecycle");
            }
            cls.LifecycleMethods = DedupePreserveOrder(lifecycle);
            cls.RequireComponent = JsonUtil.GetString(unity, "",
                "requireComponent", "requiredComponent");
            // Canonical "disallowMultiple" wins over the legacy key.
            cls.DisallowMultipleComponent = JsonUtil.GetBool(unity, false,
                "disallowMultiple", "disallowMultipleComponent");
            // createAssetMenu is a menu-name string in the HTML tool and
            // a bool in version 1 files. When the canonical key is
            // present, its empty/non-empty state decides enablement and
            // the legacy createAssetMenuEnabled flag cannot override it;
            // the stored name is retained either way.
            cls.CreateAssetMenuName = JsonUtil.GetString(unity, "",
                "createAssetMenuName", "menuName");
            cls.CreateAssetMenuFileName = JsonUtil.GetString(unity, "",
                "createAssetMenuFileName", "fileName");
            if (JsonUtil.Has(unity, "createAssetMenu") &&
                JsonUtil.Get(unity, "createAssetMenu") != null)
            {
                object value = JsonUtil.Get(unity, "createAssetMenu");
                string text = value as string;
                if (text != null)
                {
                    string trimmed = text.Trim();
                    string lower = trimmed.ToLowerInvariant();
                    if (trimmed.Length == 0 || lower == "off" ||
                        lower == "false" || lower == "none" ||
                        lower == "no" || lower == "disabled" ||
                        lower == "disable" || lower == "inactive" ||
                        lower == "0")
                    {
                        // Boolean-style spellings mean "no attribute",
                        // not a menu literally named "off".
                        cls.CreateAssetMenu = false;
                    }
                    else if (lower == "true" || lower == "yes" ||
                             lower == "on" || lower == "enabled" ||
                             lower == "1")
                    {
                        cls.CreateAssetMenu = true;
                    }
                    else
                    {
                        cls.CreateAssetMenu = true;
                        cls.CreateAssetMenuName = trimmed;
                    }
                }
                else if (value is bool)
                {
                    cls.CreateAssetMenu = (bool)value;
                }
                else
                {
                    cls.CreateAssetMenu = false;
                }
            }
            else
            {
                cls.CreateAssetMenu = JsonUtil.GetBool(unity, false,
                    "createAssetMenuEnabled");
            }
            cls.AddComponentMenu = JsonUtil.GetString(unity, "", "addComponentMenu");
            return cls;
        }

        private static List<string> ReadEnumValues(List<object> items)
        {
            List<string> result = new List<string>();
            if (items == null) return result;
            for (int i = 0; i < items.Count; i++)
            {
                string text = items[i] as string;
                if (text != null)
                {
                    if (text.Trim().Length > 0) result.Add(text.Trim());
                    continue;
                }
                Dictionary<string, object> entry = JsonUtil.AsDict(items[i]);
                if (entry != null)
                {
                    string name = JsonUtil.GetString(entry, "",
                        "name", "label", "key");
                    if (name.Trim().Length == 0) continue;
                    object value = JsonUtil.Get(entry,
                        "value", "val", "initialValue");
                    if (value == null)
                    {
                        result.Add(name.Trim());
                        continue;
                    }
                    string valueText = value as string;
                    if (valueText == null && value is double)
                    {
                        double d = (double)value;
                        valueText = !double.IsNaN(d) && !double.IsInfinity(d) &&
                            d == Math.Floor(d) && Math.Abs(d) < 1000000000000000.0
                            ? ((long)d).ToString(
                                System.Globalization.CultureInfo.InvariantCulture)
                            : d.ToString(
                                System.Globalization.CultureInfo.InvariantCulture);
                    }
                    result.Add(valueText != null && valueText.Trim().Length > 0
                        ? name.Trim() + " = " + valueText.Trim()
                        : name.Trim());
                }
                // Numbers, nested lists and other shapes are skipped.
            }
            return result;
        }

        private static void ReadMembers(
            Dictionary<string, object> item, ClassDefinition cls,
            List<string> warnings, bool enumValuesExplicitlyEmpty)
        {
            List<object> fields = RequireArrayIfPresent(
                item, "フィールド一覧", warnings, "fields", "fieldDefinitions");
            bool fieldsExplicitlyEmpty =
                fields != null && fields.Count == 0;
            if (fields != null)
            {
                for (int i = 0; i < fields.Count; i++)
                {
                    Dictionary<string, object> fd = JsonUtil.AsDict(fields[i]);
                    if (fd != null)
                        cls.Fields.Add(ReadField(fd, false, warnings,
                            "クラス '" + cls.Name + "' のフィールド"));
                    else if (warnings != null)
                        warnings.Add("クラス '" + cls.Name +
                            "' のフィールド " + (i + 1) +
                            " 件目を読み飛ばしました。");
                }
            }
            List<object> properties = RequireArrayIfPresent(
                item, "プロパティ一覧", warnings, "properties", "propertyDefinitions");
            bool propertiesExplicitlyEmpty =
                properties != null && properties.Count == 0;
            if (properties != null)
            {
                for (int i = 0; i < properties.Count; i++)
                {
                    Dictionary<string, object> pd = JsonUtil.AsDict(properties[i]);
                    if (pd != null)
                        cls.Properties.Add(ReadProperty(pd, false, warnings,
                            "クラス '" + cls.Name + "' のプロパティ"));
                    else if (warnings != null)
                        warnings.Add("クラス '" + cls.Name +
                            "' のプロパティ " + (i + 1) +
                            " 件目を読み飛ばしました。");
                }
            }
            List<object> methods = RequireArrayIfPresent(
                item, "メソッド一覧", warnings, "methods", "methodDefinitions");
            bool methodsExplicitlyEmpty =
                methods != null && methods.Count == 0;
            if (methods != null)
            {
                for (int i = 0; i < methods.Count; i++)
                {
                    Dictionary<string, object> md = JsonUtil.AsDict(methods[i]);
                    if (md != null)
                        cls.Methods.Add(ReadMethod(md, false, warnings));
                    else if (warnings != null)
                        warnings.Add("クラス '" + cls.Name +
                            "' のメソッド " + (i + 1) +
                            " 件目を読み飛ばしました。");
                }
            }

            // Duplicate detection uses C# signature identity:
            // fields and properties share one member namespace
            // (name), methods are name + parameter types. Access,
            // attributes, initializers and parameter names do not
            // make two members coexistable, so differences there
            // only change the warning wording. Typed-list internal
            // duplicates are warned about; generic duplicates are
            // dropped in favour of the typed entry.
            Dictionary<string, string> existingDetails =
                new Dictionary<string, string>();
            // Fields/properties and methods also share one name
            // space in C#: a field and a method with the same name
            // cannot coexist even though their signatures differ.
            HashSet<string> valueMemberNames = new HashSet<string>();
            HashSet<string> methodNames = new HashSet<string>();
            HashSet<string> warnedCrossNames = new HashSet<string>();
            for (int i = 0; i < cls.Fields.Count; i++)
                RegisterTypedMember(existingDetails,
                    FieldSignature(cls.Fields[i]),
                    FieldDetail(cls.Fields[i]), cls, warnings,
                    "フィールド '" + cls.Fields[i].Name + "'",
                    cls.Fields[i].Name, false,
                    valueMemberNames, methodNames, warnedCrossNames);
            for (int i = 0; i < cls.Properties.Count; i++)
                RegisterTypedMember(existingDetails,
                    PropertySignature(cls.Properties[i]),
                    PropertyDetail(cls.Properties[i]), cls, warnings,
                    "プロパティ '" + cls.Properties[i].Name + "'",
                    cls.Properties[i].Name, false,
                    valueMemberNames, methodNames, warnedCrossNames);
            for (int i = 0; i < cls.Methods.Count; i++)
                RegisterTypedMember(existingDetails,
                    MethodSignature(cls.Methods[i]),
                    MethodDetail(cls.Methods[i]), cls, warnings,
                    "メソッド '" + cls.Methods[i].Name + "'",
                    cls.Methods[i].Name, true,
                    valueMemberNames, methodNames, warnedCrossNames);

            // Generic members list with a discriminator. When typed
            // lists are also present, generic entries that duplicate an
            // already-read member are not added twice.
            List<object> members = RequireArrayIfPresent(
                item, "メンバー一覧", warnings, "members");
            if (members == null) return;

            for (int i = 0; i < members.Count; i++)
            {
                Dictionary<string, object> member = JsonUtil.AsDict(members[i]);
                if (member == null)
                {
                    string text = members[i] as string;
                    if (text != null && cls.Kind == ClassKind.Enum &&
                        text.Trim().Length > 0 &&
                        !cls.EnumValues.Contains(text.Trim()))
                    {
                        cls.EnumValues.Add(text.Trim());
                        WarnGenericSupplement(warnings, cls,
                            "列挙値 '" + text.Trim() + "'",
                            enumValuesExplicitlyEmpty);
                    }
                    continue;
                }
                string rawKind = JsonUtil.GetString(member, "",
                    "kind", "memberKind", "category", "memberType",
                    "discriminator").Trim();
                // Exact (normalized) matches only: "nonmethod" is
                // not a method and "propertyfield" is not a
                // property. Unknown kinds are warned about and
                // read as fields.
                string kind = NormalizeMemberKind(rawKind);
                bool typeIsDiscriminator = false;
                if (rawKind.Length == 0)
                {
                    string typeValue = JsonUtil.GetString(member, "", "type")
                        .Trim().ToLowerInvariant();
                    if (IsMemberDiscriminator(typeValue))
                    {
                        kind = NormalizeMemberKind(typeValue);
                        typeIsDiscriminator = true;
                    }
                }
                else if (kind.Length == 0 && warnings != null)
                {
                    warnings.Add("クラス '" + cls.Name +
                        "' の汎用メンバーの種別 '" + rawKind +
                        "' は不明なため、フィールドとして読み込みました。");
                }
                if (kind == "enum")
                {
                    List<string> values = ReadEnumValues(
                        new List<object> { member });
                    for (int j = 0; j < values.Count; j++)
                    {
                        if (!cls.EnumValues.Contains(values[j]))
                        {
                            cls.EnumValues.Add(values[j]);
                            WarnGenericSupplement(warnings, cls,
                                "列挙値 '" + values[j] + "'",
                                enumValuesExplicitlyEmpty);
                        }
                    }
                }
                else if (kind == "property" ||
                    (rawKind.Length == 0 && kind.Length == 0 &&
                     (JsonUtil.Get(member, "getter", "setter", "accessors") != null)))
                {
                    PropertyDefinition property = ReadProperty(
                        member, typeIsDiscriminator, warnings,
                        "クラス '" + cls.Name + "' のプロパティ");
                    if (IsGenericDuplicate(existingDetails,
                            PropertySignature(property),
                            PropertyDetail(property), cls, warnings,
                            "プロパティ '" + property.Name + "'",
                            property.Name, false,
                            valueMemberNames, methodNames))
                    {
                        continue;
                    }
                    cls.Properties.Add(property);
                    WarnGenericSupplement(warnings, cls,
                        "プロパティ '" + property.Name + "'",
                        propertiesExplicitlyEmpty);
                }
                else if (kind == "method" ||
                    (rawKind.Length == 0 && kind.Length == 0 &&
                     (JsonUtil.Get(member, "params", "parameters",
                          "returnType", "returns") != null)))
                {
                    MethodDefinition method =
                        ReadMethod(member, typeIsDiscriminator, warnings);
                    if (IsGenericDuplicate(existingDetails,
                            MethodSignature(method),
                            MethodDetail(method), cls, warnings,
                            "メソッド '" + method.Name + "'",
                            method.Name, true,
                            valueMemberNames, methodNames))
                    {
                        continue;
                    }
                    cls.Methods.Add(method);
                    WarnGenericSupplement(warnings, cls,
                        "メソッド '" + method.Name + "'",
                        methodsExplicitlyEmpty);
                }
                else
                {
                    // Field (explicit, inferred, or unknown kind). A
                    // discriminator in "type" is never used as the
                    // field type.
                    FieldDefinition field = ReadField(
                        member, typeIsDiscriminator, warnings,
                        "クラス '" + cls.Name + "' のフィールド");
                    if (IsGenericDuplicate(existingDetails,
                            FieldSignature(field),
                            FieldDetail(field), cls, warnings,
                            "フィールド '" + field.Name + "'",
                            field.Name, false,
                            valueMemberNames, methodNames))
                    {
                        continue;
                    }
                    cls.Fields.Add(field);
                    WarnGenericSupplement(warnings, cls,
                        "フィールド '" + field.Name + "'",
                        fieldsExplicitlyEmpty);
                }
            }
        }

        // C# signature identity (case-sensitive): fields and
        // properties share one member namespace, so both are just
        // the name; methods are name + parameter types. Everything
        // else (access, type, attributes, initializers, parameter
        // names/defaults, return type) goes into the detail string
        // used only to word duplicate warnings.
        private static string FieldSignature(FieldDefinition field)
        {
            return "member|" + (field.Name ?? "").Trim();
        }

        private static string PropertySignature(PropertyDefinition property)
        {
            return "member|" + (property.Name ?? "").Trim();
        }

        private static string MethodSignature(MethodDefinition method)
        {
            List<string> types = new List<string>();
            if (method.Parameters != null)
            {
                for (int i = 0; i < method.Parameters.Count; i++)
                {
                    ParameterDefinition param = method.Parameters[i];
                    if (param == null) continue;
                    types.Add(NormalizeTypeForSignature(param.Type));
                }
            }
            return "method|" + (method.Name ?? "").Trim() +
                "(" + string.Join(",", types.ToArray()) + ")";
        }

        // Spelling variants of the same parameter type must compare
        // equal for duplicate detection: whitespace, global::,
        // System.Int32 vs int, System.Collections.Generic.List<int>
        // vs List<int>, UnityEngine.Vector3 vs Vector3.
        private static string NormalizeTypeForSignature(string type)
        {
            string value = (type ?? "").Trim();
            value = value.Replace(" ", "").Replace("\t", "");
            if (value.StartsWith("global::"))
                value = value.Substring("global::".Length);
            string[] qualified = new string[]
            {
                "System.String", "System.Int32", "System.Int64",
                "System.Int16", "System.Boolean", "System.Object",
                "System.Single", "System.Double", "System.Decimal",
                "System.Char", "System.Byte", "System.SByte",
                "System.UInt32", "System.UInt64", "System.UInt16",
                "System.Void"
            };
            string[] aliases = new string[]
            {
                "string", "int", "long", "short", "bool", "object",
                "float", "double", "decimal", "char", "byte",
                "sbyte", "uint", "ulong", "ushort", "void"
            };
            for (int i = 0; i < qualified.Length; i++)
                value = value.Replace(qualified[i], aliases[i]);
            value = value.Replace("System.Collections.Generic.", "");
            value = value.Replace("System.Collections.", "");
            value = value.Replace("UnityEngine.", "");
            value = value.Replace("System.", "");
            return value;
        }

        // A generic member that supplements a typed list the JSON
        // explicitly emptied may be reviving a deliberate deletion
        // (fields:[] plus members:[{field hp}]); never do it
        // silently.
        private static void WarnGenericSupplement(
            List<string> warnings, ClassDefinition cls,
            string description, bool typedListExplicitlyEmpty)
        {
            if (warnings == null || !typedListExplicitlyEmpty) return;
            warnings.Add("クラス '" + cls.Name + "' の" + description +
                "は、型付き一覧が空のため汎用 members から補完しました。" +
                "削除済みのメンバーが復活している可能性があります。");
        }

        private static string FieldDetail(FieldDefinition field)
        {
            return "field|" + (field.Type ?? "") +
                "|" + (field.Access ?? "") +
                "|" + field.IsStatic + "|" + field.IsReadonly +
                "|" + field.IsConst +
                "|" + (field.DefaultValue ?? "") +
                "|" + field.SerializeField +
                "|" + field.SerializeReference +
                "|" + (field.Header ?? "") +
                "|" + (field.Tooltip ?? "") +
                "|" + field.RangeEnabled +
                "|" + (field.RangeMin ?? "") +
                "|" + (field.RangeMax ?? "") +
                "|" + field.MinEnabled +
                "|" + (field.MinValue ?? "") +
                "|" + field.HideInInspector;
        }

        private static string PropertyDetail(PropertyDefinition property)
        {
            return "property|" + (property.Type ?? "") +
                "|" + (property.Access ?? "") +
                "|" + property.IsStatic + "|" + property.IsVirtual +
                "|" + property.IsOverride + "|" + property.IsAbstract +
                "|" + property.HasGetter +
                "|" + (property.Setter ?? "");
        }

        private static string MethodDetail(MethodDefinition method)
        {
            List<string> parameters = new List<string>();
            if (method.Parameters != null)
            {
                for (int i = 0; i < method.Parameters.Count; i++)
                {
                    ParameterDefinition param = method.Parameters[i];
                    if (param == null) continue;
                    parameters.Add((param.Type ?? "").Trim() + " " +
                        (param.Name ?? "").Trim() + "=" +
                        (param.DefaultValue ?? ""));
                }
            }
            return "method|" + (method.ReturnType ?? "") +
                "(" + string.Join(",", parameters.ToArray()) + ")" +
                "|" + (method.Access ?? "") +
                "|" + method.IsStatic + "|" + method.IsVirtual +
                "|" + method.IsOverride + "|" + method.IsAbstract +
                "|" + method.IsCoroutine +
                "|" + (method.ContextMenu ?? "");
        }

        private static void RegisterTypedMember(
            Dictionary<string, string> existingDetails,
            string signature, string detail, ClassDefinition cls,
            List<string> warnings, string description,
            string name, bool isMethod,
            HashSet<string> valueMemberNames,
            HashSet<string> methodNames,
            HashSet<string> warnedCrossNames)
        {
            string trimmedName = (name ?? "").Trim();
            if (trimmedName.Length > 0)
            {
                bool crossDuplicate = isMethod
                    ? valueMemberNames.Contains(trimmedName)
                    : methodNames.Contains(trimmedName);
                if (crossDuplicate && warnings != null &&
                    !warnedCrossNames.Contains(trimmedName))
                {
                    warnedCrossNames.Add(trimmedName);
                    warnings.Add("クラス '" + cls.Name + "' の" +
                        description +
                        "は同名の" +
                        (isMethod ? "フィールド／プロパティ" : "メソッド") +
                        "と名前が重複しています。" +
                        "C#では同名のフィールド／プロパティとメソッドは共存できません。");
                }
                if (isMethod) methodNames.Add(trimmedName);
                else valueMemberNames.Add(trimmedName);
            }
            string existing;
            if (existingDetails.TryGetValue(signature, out existing))
            {
                if (warnings != null)
                {
                    warnings.Add("クラス '" + cls.Name + "' の" +
                        description +
                        "は既存メンバーとC#シグネチャが重複しています。" +
                        (existing != detail
                            ? "（アクセス修飾子・属性・初期値等が異なりますが、" +
                              "同名・同シグネチャのメンバーは共存できません。）"
                            : ""));
                }
                return;
            }
            existingDetails[signature] = detail;
        }

        // True when a generic member duplicates an existing one;
        // the existing (typed) entry wins and the generic entry is
        // dropped with a warning.
        private static bool IsGenericDuplicate(
            Dictionary<string, string> existingDetails,
            string signature, string detail, ClassDefinition cls,
            List<string> warnings, string description,
            string name, bool isMethod,
            HashSet<string> valueMemberNames,
            HashSet<string> methodNames)
        {
            string trimmedName = (name ?? "").Trim();
            bool crossDuplicate = trimmedName.Length > 0 &&
                (isMethod
                    ? valueMemberNames.Contains(trimmedName)
                    : methodNames.Contains(trimmedName));
            if (crossDuplicate)
            {
                if (warnings != null)
                {
                    warnings.Add("クラス '" + cls.Name +
                        "' の汎用メンバー（" + description +
                        "）は同名の" +
                        (isMethod ? "フィールド／プロパティ" : "メソッド") +
                        "と名前が重複するため読み込みませんでした。" +
                        "C#では同名のフィールド／プロパティとメソッドは共存できません。");
                }
                return true;
            }
            string existing;
            if (!existingDetails.TryGetValue(signature, out existing))
            {
                existingDetails[signature] = detail;
                if (trimmedName.Length > 0)
                {
                    if (isMethod) methodNames.Add(trimmedName);
                    else valueMemberNames.Add(trimmedName);
                }
                return false;
            }
            if (warnings != null)
            {
                warnings.Add("クラス '" + cls.Name +
                    "' の汎用メンバー（" + description +
                    "）は既存メンバーとC#シグネチャが重複するため" +
                    "読み込みませんでした。" +
                    (existing != detail
                        ? "（アクセス修飾子・属性・初期値等が異なりますが、" +
                          "既存メンバーを優先しました。）"
                        : ""));
            }
            return true;
        }

        // Exact member-kind names, or "" for unknown kinds.
        private static string NormalizeMemberKind(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string normalized = value.Trim().ToLowerInvariant()
                .Replace(" ", "").Replace("_", "").Replace("-", "")
                .Replace("\t", "");
            switch (normalized)
            {
                case "field":
                case "variable":
                case "var":
                case "フィールド":
                case "変数":
                    return "field";
                case "property":
                case "prop":
                case "プロパティ":
                    return "property";
                case "method":
                case "function":
                case "func":
                case "メソッド":
                case "関数":
                    return "method";
                case "enum":
                case "enumeration":
                case "enumvalue":
                case "enummember":
                case "列挙":
                case "列挙値":
                case "列挙メンバー":
                    return "enum";
                default:
                    return "";
            }
        }

        private static bool IsMemberDiscriminator(string value)
        {
            return NormalizeMemberKind(value).Length > 0;
        }

        private static List<string> ReadModifiers(
            Dictionary<string, object> item,
            List<string> warnings = null, string description = null)
        {
            // Canonical "modifiers" wins; an empty list is a
            // deliberate deletion and does not revive "modifier".
            List<string> raw = ReadStringListCanonical(
                item, warnings,
                (description ?? "メンバー") + "の修飾子一覧",
                "modifiers", "modifierList", "modifier");
            List<string> modifiers = new List<string>();
            for (int i = 0; i < raw.Count; i++)
            {
                // Entries may be compound: "public static".
                string[] parts = (raw[i] ?? "").Split(
                    new char[] { ' ', ',', '\t' },
                    StringSplitOptions.RemoveEmptyEntries);
                for (int j = 0; j < parts.Length; j++)
                    modifiers.Add(parts[j].ToLowerInvariant());
            }
            return modifiers;
        }

        // Presence-aware string lookup across the unity object and the
        // member itself: the first present key wins, even when empty.
        private static bool TryGetPresentString(
            Dictionary<string, object> primary,
            Dictionary<string, object> secondary,
            out string value, params string[] keys)
        {
            // A null value is "not specified", not a present empty.
            // Non-string/non-number values (bool, list, object) are
            // type errors and also count as not specified.
            object primaryValue = JsonUtil.Get(primary, keys);
            if (primaryValue is string || primaryValue is double)
            {
                value = JsonUtil.GetString(primary, "", keys);
                return true;
            }
            object secondaryValue = JsonUtil.Get(secondary, keys);
            if (secondaryValue is string || secondaryValue is double)
            {
                value = JsonUtil.GetString(secondary, "", keys);
                return true;
            }
            value = "";
            return false;
        }

        private static FieldDefinition ReadField(
            Dictionary<string, object> item, bool typeIsDiscriminator,
            List<string> warnings = null, string description = null)
        {
            FieldDefinition field = new FieldDefinition();
            List<string> modifiers = ReadModifiers(
                item, warnings, description);
            field.Id = JsonUtil.GetString(item, field.Id, "id").Trim();
            field.Access = ReadAccess(item,
                AccessFromModifiers(modifiers, "private"),
                warnings, description);
            // Canonical is* keys win over legacy bare keys. A
            // compound access value ("public static") also sets
            // the static flag when no explicit key is present.
            field.IsStatic = JsonUtil.GetBool(item,
                modifiers.Contains("static") ||
                AccessHasModifier(item, "static"),
                "isStatic", "static");
            field.IsReadonly = JsonUtil.GetBool(item, modifiers.Contains("readonly"), "isReadonly", "isReadOnly", "readonly");
            field.IsConst = JsonUtil.GetBool(item, modifiers.Contains("const"), "isConst", "const");
            field.Name = JsonUtil.GetString(item, "field", "name", "fieldName", "variableName");
            field.Type = typeIsDiscriminator
                ? JsonUtil.GetString(item, "int", "dataType", "fieldType")
                : JsonUtil.GetString(item, "int", "type", "dataType", "fieldType");
            field.DefaultValue = JsonUtil.GetString(item, "",
                "defaultValue", "default", "initialValue", "value", "initializer");

            Dictionary<string, object> unity = JsonUtil.AsDict(JsonUtil.Get(item, "unity", "unitySettings"));
            field.SerializeField = JsonUtil.GetBool(unity,
                JsonUtil.GetBool(item, false, "serializeField"), "serializeField");
            field.SerializeReference = JsonUtil.GetBool(unity,
                JsonUtil.GetBool(item, false, "serializeReference"), "serializeReference");
            field.Header = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "header"), "header");
            field.Tooltip = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "tooltip"), "tooltip");
            // Range/Min: when the canonical keys (rangeMin/rangeMax,
            // min) are present, their empty/non-empty state decides
            // enablement and legacy *Enabled flags cannot override it.
            // Stored values (rangeMinValue etc.) are retained so a
            // disabled attribute keeps its numbers.
            string canonicalRangeMin;
            string canonicalRangeMax;
            bool hasRangeMin = TryGetPresentString(
                unity, item, out canonicalRangeMin, "rangeMin");
            bool hasRangeMax = TryGetPresentString(
                unity, item, out canonicalRangeMax, "rangeMax");
            string retainedRangeMin = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "rangeMinValue"), "rangeMinValue");
            string retainedRangeMax = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "rangeMaxValue"), "rangeMaxValue");
            if (hasRangeMin || hasRangeMax)
            {
                // One canonical side present: combine it with the
                // retained value for the other side. Any non-empty
                // canonical side means the attribute is enabled; both
                // sides empty means disabled.
                field.RangeEnabled =
                    canonicalRangeMin.Trim().Length > 0 ||
                    canonicalRangeMax.Trim().Length > 0;
            }
            else
            {
                // Bool or string form ("true" / "off" / ...).
                bool rangeEnabled;
                if (TryGetBoolValue(unity, out rangeEnabled,
                        "rangeEnabled") ||
                    TryGetBoolValue(item, out rangeEnabled,
                        "rangeEnabled"))
                {
                    field.RangeEnabled = rangeEnabled;
                }
                else
                {
                    field.RangeEnabled =
                        retainedRangeMin.Trim().Length > 0 &&
                        retainedRangeMax.Trim().Length > 0;
                }
            }
            field.RangeMin = canonicalRangeMin.Trim().Length > 0
                ? canonicalRangeMin.Trim()
                : retainedRangeMin.Trim().Length > 0
                    ? retainedRangeMin.Trim() : "0";
            field.RangeMax = canonicalRangeMax.Trim().Length > 0
                ? canonicalRangeMax.Trim()
                : retainedRangeMax.Trim().Length > 0
                    ? retainedRangeMax.Trim() : "1";
            string canonicalMin;
            bool hasMin = TryGetPresentString(
                unity, item, out canonicalMin, "min");
            string retainedMin = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "minValue"), "minValue");
            if (hasMin)
            {
                field.MinEnabled = canonicalMin.Trim().Length > 0;
            }
            else
            {
                bool minEnabled;
                if (TryGetBoolValue(unity, out minEnabled,
                        "minEnabled") ||
                    TryGetBoolValue(item, out minEnabled,
                        "minEnabled"))
                {
                    field.MinEnabled = minEnabled;
                }
                else
                {
                    field.MinEnabled = retainedMin.Trim().Length > 0;
                }
            }
            field.MinValue = canonicalMin.Trim().Length > 0
                ? canonicalMin.Trim()
                : retainedMin.Trim().Length > 0 ? retainedMin.Trim() : "0";
            field.HideInInspector = JsonUtil.GetBool(unity,
                JsonUtil.GetBool(item, false, "hideInInspector"), "hideInInspector");
            return field;
        }

        private static PropertyDefinition ReadProperty(
            Dictionary<string, object> item, bool typeIsDiscriminator,
            List<string> warnings = null, string description = null)
        {
            PropertyDefinition property = new PropertyDefinition();
            List<string> modifiers = ReadModifiers(
                item, warnings, description);
            property.Id = JsonUtil.GetString(item, property.Id, "id").Trim();
            property.Access = ReadAccess(item,
                AccessFromModifiers(modifiers, "public"),
                warnings, description);
            property.IsStatic = JsonUtil.GetBool(item,
                modifiers.Contains("static") ||
                AccessHasModifier(item, "static"),
                "isStatic", "static");
            property.IsVirtual = JsonUtil.GetBool(item, modifiers.Contains("virtual"), "isVirtual", "virtual");
            property.IsOverride = JsonUtil.GetBool(item, modifiers.Contains("override"), "isOverride", "override");
            property.IsAbstract = JsonUtil.GetBool(item, modifiers.Contains("abstract"), "isAbstract", "abstract");
            property.Name = JsonUtil.GetString(item, "Property", "name", "propertyName");
            property.Type = typeIsDiscriminator
                ? JsonUtil.GetString(item, "int", "dataType", "propertyType")
                : JsonUtil.GetString(item, "int", "type", "dataType", "propertyType");

            object getter = JsonUtil.Get(item, "getter", "get", "hasGetter");
            if (getter is bool) property.HasGetter = (bool)getter;
            else if (getter is string)
            {
                string value = ((string)getter).Trim().ToLowerInvariant();
                if (value == "false" || value == "none" || value == "no" ||
                    value == "off" || value == "disabled" ||
                    value == "disable" || value == "inactive" ||
                    value == "0" || value.Length == 0)
                {
                    property.HasGetter = false;
                }
                else if (value == "true" || value == "get" ||
                    value == "yes" || value == "on" ||
                    value == "enabled" || value == "1")
                {
                    property.HasGetter = true;
                }
                // Unknown strings keep the default (getter present).
            }

            object setter = JsonUtil.Get(item, "setter", "set", "hasSetter");
            if (setter is bool) property.Setter = (bool)setter ? "set" : "";
            else if (setter is string)
            {
                property.Setter = NormalizeSetter((string)setter);
            }
            string accessors = JsonUtil.GetString(item, "", "accessors", "accessor");
            if (accessors.Trim().Length > 0)
            {
                // Token-based parse so word order does not matter:
                // "internal protected set" is protected internal.
                string[] tokens = accessors.ToLowerInvariant().Split(
                    new char[] { ' ', '\t', ';', ',', '{', '}' },
                    StringSplitOptions.RemoveEmptyEntries);
                bool accessorsHasGetter = false;
                bool accessorsHasSetter = false;
                string accessorsSetter = "";
                for (int i = 0; i < tokens.Length; i++)
                {
                    if (tokens[i] == "get") accessorsHasGetter = true;
                    if (tokens[i] == "set")
                    {
                        accessorsHasSetter = true;
                        List<string> access = new List<string>();
                        for (int j = i - 1; j >= 0 && access.Count < 2; j--)
                        {
                            if (tokens[j] == "private" ||
                                tokens[j] == "protected" ||
                                tokens[j] == "internal" ||
                                tokens[j] == "public")
                            {
                                access.Insert(0, tokens[j]);
                            }
                            else break;
                        }
                        accessorsSetter = NormalizeSetter(
                            string.Join(" ", access.ToArray()) + " set");
                    }
                }
                bool accessorsExplicitNone = tokens.Length == 1 &&
                    (tokens[0] == "none" || tokens[0] == "false" ||
                     tokens[0] == "off" || tokens[0] == "no");
                if (accessorsHasGetter || accessorsHasSetter ||
                    accessorsExplicitNone)
                {
                    // Canonical getter/setter keys win over the
                    // combined accessors string; conflicts warn
                    // instead of silently reviving a removed setter.
                    if (getter != null)
                    {
                        if (property.HasGetter != accessorsHasGetter &&
                            warnings != null)
                        {
                            warnings.Add((description ?? "プロパティ") +
                                " '" + property.Name +
                                "' の getter は正規キーを読み込み、" +
                                "内容の異なる accessors は読み込みませんでした。");
                        }
                    }
                    else
                    {
                        property.HasGetter = accessorsHasGetter;
                    }
                    if (setter != null)
                    {
                        if ((property.Setter ?? "") != accessorsSetter &&
                            warnings != null)
                        {
                            warnings.Add((description ?? "プロパティ") +
                                " '" + property.Name +
                                "' の setter は正規キーを読み込み、" +
                                "内容の異なる accessors は読み込みませんでした。");
                        }
                    }
                    else
                    {
                        property.Setter = accessorsSetter;
                    }
                }
            }
            return property;
        }

        // Setter spellings kept verbatim (normalized spacing/case):
        // "set", "private set", "protected set", "internal set",
        // "protected internal set", "private protected set". Bare
        // access words ("internal") mean that access + set.
        // "none"/"false"/empty and unknown values mean no setter.
        private static string NormalizeSetter(string setter)
        {
            if (setter == null) return "";
            string value = string.Join(" ", setter.Trim()
                .ToLowerInvariant().Split(
                    new char[] { ' ', '\t', ';' },
                    StringSplitOptions.RemoveEmptyEntries));
            switch (value)
            {
                case "set":
                case "public":
                case "public set":
                case "true":
                case "yes":
                    return "set";
                case "private":
                case "private set":
                    return "private set";
                case "protected":
                case "protected set":
                    return "protected set";
                case "internal":
                case "internal set":
                    return "internal set";
                case "protected internal":
                case "protected internal set":
                case "internal protected":
                case "internal protected set":
                    return "protected internal set";
                case "private protected":
                case "private protected set":
                case "protected private":
                case "protected private set":
                    return "private protected set";
                default:
                    return "";
            }
        }

        private static MethodDefinition ReadMethod(
            Dictionary<string, object> item, bool typeIsDiscriminator,
            List<string> warnings = null)
        {
            MethodDefinition method = new MethodDefinition();
            List<string> modifiers = ReadModifiers(item, warnings,
                "メソッド");
            method.Id = JsonUtil.GetString(item, method.Id, "id").Trim();
            method.Access = ReadAccess(item,
                AccessFromModifiers(modifiers, "public"),
                warnings, "メソッド");
            method.IsStatic = JsonUtil.GetBool(item,
                modifiers.Contains("static") ||
                AccessHasModifier(item, "static"),
                "isStatic", "static");
            method.IsVirtual = JsonUtil.GetBool(item, modifiers.Contains("virtual"), "isVirtual", "virtual");
            method.IsOverride = JsonUtil.GetBool(item, modifiers.Contains("override"), "isOverride", "override");
            method.IsAbstract = JsonUtil.GetBool(item, modifiers.Contains("abstract"), "isAbstract", "abstract");
            method.Name = JsonUtil.GetString(item, "Method", "name", "methodName");
            method.ReturnType = typeIsDiscriminator
                ? JsonUtil.GetString(item, "void",
                    "returnType", "returns", "return", "resultType")
                : JsonUtil.GetString(item, "void",
                    "returnType", "returns", "return", "resultType", "type");

            // Canonical "params" wins over legacy "parameters". A
            // null value is unspecified, but an empty canonical
            // list/string is a deliberate deletion: stale alias
            // content is dropped with a warning, never revived.
            // Type-invalid aliases are ignored with a warning when
            // another key is readable.
            object parametersValue = null;
            List<KeyEntry> parameterEntries = CollectKeyEntries(item,
                new string[] { "params", "parameters", "args", "arguments" });
            KeyEntry parameterWinner = null;
            for (int i = 0; i < parameterEntries.Count; i++)
            {
                object candidate = parameterEntries[i].Value;
                if (candidate is Dictionary<string, object>)
                {
                    // Single-object form: params:{"name":"x",...}.
                    candidate = new List<object> { candidate };
                }
                if (!(candidate is List<object>) &&
                    !(candidate is string))
                {
                    if (warnings != null)
                    {
                        warnings.Add("メソッド '" + method.Name +
                            "' の引数一覧のキー '" +
                            parameterEntries[i].Key +
                            "' は配列でも文字列でもないため無視しました。");
                    }
                    continue;
                }
                if (parameterWinner == null)
                {
                    parameterWinner = parameterEntries[i];
                    parametersValue = candidate;
                    continue;
                }
                if (!JsonContentEquals(parametersValue, candidate))
                {
                    bool winnerEmpty =
                        (parametersValue is List<object> &&
                         ((List<object>)parametersValue).Count == 0) ||
                        (parametersValue is string &&
                         ((string)parametersValue).Trim().Length == 0);
                    WarnDroppedAlias(warnings,
                        "メソッド '" + method.Name + "' の引数一覧",
                        parameterWinner.Key, parameterEntries[i].Key,
                        winnerEmpty);
                }
            }
            // No readable params key (e.g. params:123): the warning
            // above stands and the method simply has no parameters;
            // a type-invalid params must not reject the whole
            // diagram.
            string parametersText = parametersValue as string;
            if (parametersText != null)
            {
                method.Parameters = ParseParameterText(parametersText);
            }
            else
            {
                List<object> parameters = JsonUtil.AsList(parametersValue);
                if (parameters != null)
                {
                    for (int i = 0; i < parameters.Count; i++)
                    {
                        Dictionary<string, object> pd = JsonUtil.AsDict(parameters[i]);
                        if (pd != null)
                        {
                            ParameterDefinition param = new ParameterDefinition();
                            param.Name = JsonUtil.GetString(pd, "value" + i, "name", "parameterName");
                            param.Type = JsonUtil.GetString(pd, "object", "type", "dataType", "parameterType");
                            param.DefaultValue = JsonUtil.GetString(pd, "",
                                "defaultValue", "default", "initialValue");
                            method.Parameters.Add(param);
                        }
                        else
                        {
                            string text = parameters[i] as string;
                            if (text != null) method.Parameters.AddRange(ParseParameterText(text));
                        }
                    }
                }
            }

            Dictionary<string, object> unity = JsonUtil.AsDict(JsonUtil.Get(item, "unity", "unitySettings"));
            // Canonical "isCoroutine" wins over legacy "coroutine".
            method.IsCoroutine = JsonUtil.GetBool(unity,
                JsonUtil.GetBool(item, false, "isCoroutine", "coroutine"),
                "isCoroutine", "coroutine");
            method.ContextMenu = JsonUtil.GetString(unity,
                JsonUtil.GetString(item, "", "contextMenu"), "contextMenu");
            return method;
        }

        public static List<ParameterDefinition> ParseParameterText(string text)
        {
            List<ParameterDefinition> result = new List<ParameterDefinition>();
            if (string.IsNullOrEmpty(text)) return result;
            string trimmed = StripWrappingParentheses(text.Trim());
            if (trimmed.Length == 0) return result;
            List<string> parts = SplitTopLevel(trimmed);
            for (int i = 0; i < parts.Count; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0) continue;
                string declaration = part;
                string defaultValue = "";
                int equals = TopLevelEqualsIndex(part);
                if (equals >= 0)
                {
                    declaration = part.Substring(0, equals).Trim();
                    defaultValue = part.Substring(equals + 1).Trim();
                }
                int lastSpace = LastTopLevelSpace(declaration);
                ParameterDefinition param = new ParameterDefinition();
                if (lastSpace > 0)
                {
                    param.Type = declaration.Substring(0, lastSpace).Trim();
                    param.Name = declaration.Substring(lastSpace + 1).Trim();
                }
                else
                {
                    // Name-less parameter, e.g. a bare tuple type
                    // "(int x, string y)": keep the whole declaration
                    // as the type.
                    param.Type = declaration;
                    param.Name = "value" + i;
                }
                param.DefaultValue = defaultValue;
                result.Add(param);
            }
            return result;
        }

        public static string ParameterText(List<ParameterDefinition> parameters)
        {
            List<string> parts = new List<string>();
            if (parameters != null)
            {
                for (int i = 0; i < parameters.Count; i++)
                {
                    if (parameters[i] == null) continue;
                    string text = (parameters[i].Type ?? "") + " " +
                        (parameters[i].Name ?? "");
                    if (!string.IsNullOrEmpty(parameters[i].DefaultValue))
                    {
                        text += " = " + parameters[i].DefaultValue;
                    }
                    parts.Add(text.Trim());
                }
            }
            return string.Join(", ", parts.ToArray());
        }

        // Tracks string / char / verbatim-string literals while
        // scanning parameter text. In a verbatim string (@"..."),
        // a doubled quote is an escaped quote and backslash is a
        // literal character.
        private sealed class LiteralScanner
        {
            private bool inString;
            private bool inChar;
            private bool inVerbatim;

            // Returns true when text[i] is literal content or a
            // literal delimiter (i may advance past an escape).
            public bool Consume(string text, ref int i)
            {
                char c = text[i];
                if (inVerbatim)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"')
                            i++; // escaped quote
                        else
                            inVerbatim = false;
                    }
                    return true;
                }
                if (inString || inChar)
                {
                    if (c == '\\') i++;
                    else if (inString && c == '"') inString = false;
                    else if (inChar && c == '\'') inChar = false;
                    return true;
                }
                if (c == '@' && i + 1 < text.Length &&
                    text[i + 1] == '"')
                {
                    inVerbatim = true;
                    i++; // opening quote
                    return true;
                }
                if (c == '"') { inString = true; return true; }
                if (c == '\'') { inChar = true; return true; }
                return false;
            }
        }

        // Remove one pair of parentheses only when it wraps the whole
        // text without a top-level comma, so a bare tuple-typed
        // parameter "(int x, string y)" stays one parameter while a
        // wrapped single parameter "(int count)" is unwrapped.
        private static string StripWrappingParentheses(string text)
        {
            if (text.Length < 2 || text[0] != '(' ||
                text[text.Length - 1] != ')')
            {
                return text;
            }
            string inner = text.Substring(1, text.Length - 2);
            if (SplitTopLevel(inner).Count > 1) return text;
            int depth = 0;
            LiteralScanner scanner = new LiteralScanner();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (scanner.Consume(text, ref i)) continue;
                if (c == '(') depth++;
                else if (c == ')')
                {
                    depth--;
                    if (depth == 0 && i != text.Length - 1) return text;
                }
            }
            return depth == 0
                ? text.Substring(1, text.Length - 2).Trim()
                : text;
        }

        private static int TopLevelEqualsIndex(string text)
        {
            int depth = 0;
            LiteralScanner scanner = new LiteralScanner();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (scanner.Consume(text, ref i)) continue;
                if (c == '<' || c == '(' || c == '[' || c == '{') depth++;
                else if (c == '>' || c == ')' || c == ']' || c == '}')
                {
                    if (depth > 0) depth--;
                }
                else if (c == '=' && depth == 0)
                {
                    char prev = i > 0 ? text[i - 1] : '\0';
                    char next = i + 1 < text.Length ? text[i + 1] : '\0';
                    if (prev == '=' || prev == '!' || prev == '<' ||
                        prev == '>' || next == '>')
                    {
                        continue;
                    }
                    return i;
                }
            }
            return -1;
        }

        private static List<string> SplitTopLevel(string text)
        {
            List<string> parts = new List<string>();
            int angleDepth = 0;
            int parenDepth = 0;
            int bracketDepth = 0;
            int braceDepth = 0;
            bool inDefaultValue = false;
            int start = 0;
            LiteralScanner scanner = new LiteralScanner();
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (scanner.Consume(text, ref i)) continue;
                if (c == '(') parenDepth++;
                else if (c == ')') { if (parenDepth > 0) parenDepth--; }
                else if (c == '[') bracketDepth++;
                else if (c == ']') { if (bracketDepth > 0) bracketDepth--; }
                else if (c == '{') braceDepth++;
                else if (c == '}') { if (braceDepth > 0) braceDepth--; }
                else if (c == '<' && (!inDefaultValue ||
                         IsGenericAngleOpen(text, i)))
                {
                    // In a default value, only a generic type
                    // argument list ("new Dictionary<int, string>()")
                    // opens angle depth; comparisons and shifts
                    // ("1 < 2", "1 << 2") must not.
                    angleDepth++;
                }
                else if (c == '>')
                {
                    if (angleDepth > 0) angleDepth--;
                }
                else if (c == '=' && !inDefaultValue &&
                         parenDepth == 0 && bracketDepth == 0 &&
                         braceDepth == 0 && angleDepth == 0)
                {
                    char prev = i > 0 ? text[i - 1] : '\0';
                    char next = i + 1 < text.Length ? text[i + 1] : '\0';
                    if (prev != '=' && prev != '!' && prev != '<' &&
                        prev != '>' && next != '=' && next != '>')
                    {
                        inDefaultValue = true;
                        angleDepth = 0;
                    }
                }
                else if (c == ',' && angleDepth == 0 && parenDepth == 0 &&
                         bracketDepth == 0 && braceDepth == 0)
                {
                    parts.Add(text.Substring(start, i - start));
                    start = i + 1;
                    inDefaultValue = false;
                }
            }
            parts.Add(text.Substring(start));
            return parts;
        }

        // Heuristic for '<' inside a default value: a generic type
        // argument list directly follows a type name
        // ("Dictionary<int, string>", "List<List<int>>"), while
        // comparisons and shifts are spaced or doubled
        // ("1 < 2", "x << 2", "a <= b").
        private static bool IsGenericAngleOpen(string text, int index)
        {
            if (index <= 0) return false;
            char prev = text[index - 1];
            char next = index + 1 < text.Length ? text[index + 1] : '\0';
            if (next == '<' || next == '=') return false;
            // A type argument starts with a type name; "1<2" is a
            // comparison, not a generic argument list.
            if (!char.IsLetter(next) && next != '_') return false;
            return char.IsLetterOrDigit(prev) || prev == '_' ||
                prev == '>' || prev == ']';
        }

        private static int LastTopLevelSpace(string text)
        {
            int angleDepth = 0;
            int parenDepth = 0;
            int bracketDepth = 0;
            int braceDepth = 0;
            LiteralScanner scanner = new LiteralScanner();
            int last = -1;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (scanner.Consume(text, ref i)) continue;
                if (c == '<') angleDepth++;
                else if (c == '>') { if (angleDepth > 0) angleDepth--; }
                else if (c == '(') parenDepth++;
                else if (c == ')') { if (parenDepth > 0) parenDepth--; }
                else if (c == '[') bracketDepth++;
                else if (c == ']') { if (bracketDepth > 0) bracketDepth--; }
                else if (c == '{') braceDepth++;
                else if (c == '}') { if (braceDepth > 0) braceDepth--; }
                else if ((c == ' ' || c == '\t') && angleDepth == 0 &&
                         parenDepth == 0 && bracketDepth == 0 &&
                         braceDepth == 0)
                {
                    last = i;
                }
            }
            return last;
        }

        private static string AccessFromModifiers(List<string> modifiers, string fallback)
        {
            bool hasProtected = modifiers.Contains("protected");
            bool hasInternal = modifiers.Contains("internal");
            bool hasPrivate = modifiers.Contains("private");
            if (hasProtected && hasInternal) return "protected internal";
            if (hasPrivate && hasProtected) return "private protected";
            string[] accesses = new string[]
            {
                "public", "private", "protected", "internal"
            };
            for (int i = 0; i < accesses.Length; i++)
            {
                if (modifiers.Contains(accesses[i])) return accesses[i];
            }
            return fallback;
        }

        public static string NormalizeAccess(string access)
        {
            return NormalizeAccess(access, "private");
        }

        public static string NormalizeAccess(string access, string fallback)
        {
            string safeFallback = NormalizeAccessCore(fallback);
            if (safeFallback == null) safeFallback = "private";
            string normalized = NormalizeAccessCore(access);
            return normalized ?? safeFallback;
        }

        private static string NormalizeAccessCore(string access)
        {
            if (string.IsNullOrEmpty(access)) return null;
            string value = access.Trim().ToLowerInvariant();
            switch (value)
            {
                case "+": return "public";
                case "-": return "private";
                case "#": return "protected";
                case "~": return "internal";
            }
            string[] tokens = value.Split(
                new char[] { ' ', ',', '\t' },
                StringSplitOptions.RemoveEmptyEntries);
            // Extract the access part from compound modifiers such as
            // "public static" or ["protected", "internal", "static"].
            HashSet<string> accessTokens = new HashSet<string>();
            HashSet<string> knownModifiers = new HashSet<string>(
                new string[]
                {
                    "static", "abstract", "virtual", "override",
                    "readonly", "const", "sealed", "async", "extern",
                    "unsafe", "partial", "new", "volatile", "ref",
                    "event", "operator", "implicit", "explicit"
                });
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i];
                if (token == "public" || token == "private" ||
                    token == "protected" || token == "internal")
                {
                    accessTokens.Add(token);
                }
                else if (!knownModifiers.Contains(token))
                {
                    return null;
                }
            }
            if (accessTokens.Count == 1)
            {
                foreach (string single in accessTokens) return single;
            }
            if (accessTokens.Count == 2 &&
                accessTokens.Contains("protected") &&
                accessTokens.Contains("internal"))
            {
                return "protected internal";
            }
            if (accessTokens.Count == 2 &&
                accessTokens.Contains("private") &&
                accessTokens.Contains("protected"))
            {
                return "private protected";
            }
            return null;
        }

        // Modifier words embedded in a kind value such as
        // "sealed class", "static_class" or "abstractclass".
        private static void ClassKindModifiers(
            string value, out bool sealedFlag, out bool staticFlag,
            out bool abstractFlag)
        {
            sealedFlag = false;
            staticFlag = false;
            abstractFlag = false;
            if (string.IsNullOrEmpty(value)) return;
            string normalized = value.Trim().ToLowerInvariant()
                .Replace(" ", "").Replace("_", "").Replace("-", "")
                .Replace("\t", "");
            sealedFlag = normalized == "sealedclass" ||
                normalized == "sealed";
            staticFlag = normalized == "staticclass" ||
                normalized == "static";
            abstractFlag = normalized == "abstractclass" ||
                normalized == "abstract";
            string[] tokens = value.ToLowerInvariant().Split(
                new char[] { ' ', '_', '-', '\t' },
                StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (tokens[i] == "sealed") sealedFlag = true;
                else if (tokens[i] == "static") staticFlag = true;
                else if (tokens[i] == "abstract") abstractFlag = true;
            }
        }

        public static ClassKind ParseClassKind(string value)
        {
            if (string.IsNullOrEmpty(value)) return ClassKind.Class;
            string trimmed = value.Trim();
            switch (trimmed)
            {
                case "抽象クラス": return ClassKind.AbstractClass;
                case "インターフェース":
                case "インタフェース": return ClassKind.Interface;
                case "列挙型":
                case "列挙": return ClassKind.Enum;
                case "構造体": return ClassKind.Struct;
                case "クラス": return ClassKind.Class;
            }
            // Exact (normalized) matches only: "nonstruct" is not a
            // struct and "abstractinterface" is an interface.
            string normalized = trimmed.ToLowerInvariant()
                .Replace(" ", "").Replace("_", "").Replace("-", "")
                .Replace("\t", "");
            switch (normalized)
            {
                case "abstract":
                case "abstractclass":
                    return ClassKind.AbstractClass;
                case "interface":
                case "abstractinterface":
                    return ClassKind.Interface;
                case "enum":
                case "enumeration":
                    return ClassKind.Enum;
                case "struct":
                case "structure":
                case "recordstruct":
                case "readonlystruct":
                    return ClassKind.Struct;
                case "class":
                case "sealedclass":
                case "staticclass":
                case "partialclass":
                case "record":
                case "recordclass":
                default:
                    return ClassKind.Class;
            }
        }

        public static RelationshipKind ParseRelationshipKind(string value)
        {
            if (string.IsNullOrEmpty(value))
                return RelationshipKind.Association;
            string trimmed = value.Trim();
            // Japanese label, optionally followed by "(English)".
            string japanese = trimmed;
            int paren = japanese.IndexOf('(');
            if (paren > 0) japanese = japanese.Substring(0, paren).Trim();
            switch (japanese)
            {
                case "継承": return RelationshipKind.Inheritance;
                case "実装": return RelationshipKind.Realization;
                case "コンポジション": return RelationshipKind.Composition;
                case "集約": return RelationshipKind.Aggregation;
                case "依存": return RelationshipKind.Dependency;
                case "関連": return RelationshipKind.Association;
            }
            string normalized = trimmed.ToLowerInvariant()
                .Replace(" ", "").Replace("_", "").Replace("-", "")
                .Replace("\t", "").Replace("(", "").Replace(")", "");
            switch (normalized)
            {
                case "inheritance":
                case "inherit":
                case "inherits":
                case "extends":
                case "generalization":
                case "generalisation":
                case "inheritancerelationship":
                    return RelationshipKind.Inheritance;
                case "realization":
                case "realisation":
                case "realize":
                case "realise":
                case "implementation":
                case "implements":
                case "implement":
                case "realizationrelationship":
                    return RelationshipKind.Realization;
                case "composition":
                case "composite":
                case "compositionrelationship":
                    return RelationshipKind.Composition;
                case "aggregation":
                case "aggregate":
                case "aggregationrelationship":
                    return RelationshipKind.Aggregation;
                case "dependency":
                case "depends":
                case "depend":
                case "dependencyrelationship":
                    return RelationshipKind.Dependency;
                case "association":
                case "associate":
                case "related":
                default:
                    return RelationshipKind.Association;
            }
        }

        public static UnityBaseKind ParseUnityBase(string value)
        {
            if (string.IsNullOrEmpty(value)) return UnityBaseKind.None;
            string normalized = value.Trim().ToLowerInvariant()
                .Replace(" ", "").Replace("_", "").Replace("-", "")
                .Replace("\t", "");
            // "mono" / "scriptable" are the HTML tool's spellings.
            // Exact matches only.
            switch (normalized)
            {
                case "mono":
                case "monobehaviour":
                case "monobehavior":
                    return UnityBaseKind.MonoBehaviour;
                case "scriptable":
                case "scriptableobject":
                    return UnityBaseKind.ScriptableObject;
                default:
                    return UnityBaseKind.None;
            }
        }

        private static string ClassKindName(ClassKind kind)
        {
            switch (kind)
            {
                case ClassKind.AbstractClass: return "abstract";
                case ClassKind.Interface: return "interface";
                case ClassKind.Enum: return "enum";
                case ClassKind.Struct: return "struct";
                default: return "class";
            }
        }

        private static string RelationshipKindName(RelationshipKind kind)
        {
            switch (kind)
            {
                case RelationshipKind.Inheritance: return "inheritance";
                case RelationshipKind.Realization: return "realization";
                case RelationshipKind.Aggregation: return "aggregation";
                case RelationshipKind.Composition: return "composition";
                case RelationshipKind.Dependency: return "dependency";
                default: return "association";
            }
        }
    }
}
