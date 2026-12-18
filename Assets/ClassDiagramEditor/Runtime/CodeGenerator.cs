using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ClassDiagramEditor.Core
{
    public sealed class GenerationOptions
    {
        public GenerationMode Mode = GenerationMode.Standard;
        // Target Unity version. This tool targets Unity 6000.3 or later.
        public string UnityVersion = "6000.3";
        public ResolvedRules Rules;
        public bool ApplyRules = true;
    }

    public sealed class GeneratedFile
    {
        public string FileName;
        public string ClassName;
        public string Content;
    }

    public sealed class GenerationResult
    {
        public List<GeneratedFile> Files = new List<GeneratedFile>();
        public List<string> Warnings = new List<string>();
    }

    /// <summary>Identifier and type validation shared by the generator and UI.</summary>
    public static class CSharpSyntax
    {
        private static readonly HashSet<string> Keywords = new HashSet<string>
        {
            "abstract", "as", "base", "bool", "break", "byte", "case", "catch",
            "char", "checked", "class", "const", "continue", "decimal", "default",
            "delegate", "do", "double", "else", "enum", "event", "explicit",
            "extern", "false", "finally", "fixed", "float", "for", "foreach",
            "goto", "if", "implicit", "in", "int", "interface", "internal", "is",
            "lock", "long", "namespace", "new", "null", "object", "operator",
            "out", "override", "params", "private", "protected", "public",
            "readonly", "ref", "return", "sbyte", "sealed", "short", "sizeof",
            "stackalloc", "static", "string", "struct", "switch", "this",
            "throw", "true", "try", "typeof", "uint", "ulong", "unchecked",
            "unsafe", "ushort", "using", "virtual", "void", "volatile", "while"
        };

        public static bool IsKeyword(string name)
        {
            return name != null && Keywords.Contains(name);
        }

        public static string SanitizeIdentifier(string name, string fallback)
        {
            string value = (name ?? "").Trim();
            if (value.StartsWith("@")) value = value.Substring(1);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (char.IsLetterOrDigit(c) || c == '_') sb.Append(c);
                else sb.Append('_');
            }
            value = sb.ToString();
            if (value.Length == 0) value = fallback;
            if (char.IsDigit(value[0])) value = "_" + value;
            if (IsKeyword(value)) value = "@" + value;
            return value;
        }

        public static string StripAt(string name)
        {
            if (name != null && name.StartsWith("@")) return name.Substring(1);
            return name ?? "";
        }

        private static readonly HashSet<string> TypeKeywords = new HashSet<string>
        {
            "bool", "byte", "char", "decimal", "double", "float", "int",
            "long", "object", "sbyte", "short", "string", "uint", "ulong",
            "ushort", "dynamic"
        };

        // Known generic types and their exact type-argument counts.
        // A bare use (no <...>) of these is also invalid.
        private static readonly Dictionary<string, int> KnownGenericArity =
            new Dictionary<string, int>
            {
                { "List", 1 }, { "Dictionary", 2 }, { "HashSet", 1 },
                { "Queue", 1 }, { "Stack", 1 }, { "LinkedList", 1 },
                { "SortedList", 2 }, { "SortedDictionary", 2 },
                { "SortedSet", 1 }, { "ISet", 1 },
                // IEnumerable/IList/ICollection/IDictionary also exist
                // as non-generic types (System.Collections), so a bare
                // use is valid; arity is checked in CheckGenericArity.
                { "IReadOnlyList", 1 }, { "IReadOnlyCollection", 1 },
                { "IReadOnlyDictionary", 2 }, { "IEquatable", 1 },
                { "Predicate", 1 }, { "Converter", 2 }, { "Comparison", 1 },
                { "Nullable", 1 }, { "KeyValuePair", 2 }, { "Span", 1 },
                { "Lazy", 1 }, { "IAsyncEnumerable", 1 },
                { "ReadOnlySpan", 1 }, { "Memory", 1 },
                { "ReadOnlyMemory", 1 }, { "ArraySegment", 1 }
            };

        /// <summary>
        /// Validates a C# type string such as "int", "List&lt;string&gt;",
        /// "Dictionary&lt;string, int[]&gt;", "int?" or "(int, string)".
        /// Parameter modifiers (ref/out/in/params) are NOT accepted here;
        /// they are validated in parameter context by the generator.
        /// Returns the normalized type, or null when invalid.
        /// </summary>
        public static string NormalizeType(string type, bool allowVoid)
        {
            if (string.IsNullOrEmpty(type)) return null;
            string value = type.Trim();
            if (value.Length == 0) return null;
            if (value == "void") return allowVoid ? "void" : null;
            // System.Void cannot be written as a return type in C#;
            // only the void keyword is valid there.
            if (value == "Void" || value == "System.Void" ||
                value == "global::System.Void" || value == "@Void")
            {
                return allowVoid ? "void" : null;
            }
            string[] modifiers = new string[] { "ref", "out", "in", "params" };
            for (int i = 0; i < modifiers.Length; i++)
            {
                string m = modifiers[i];
                if (value.Length > m.Length &&
                    value.StartsWith(m, StringComparison.Ordinal) &&
                    (value[m.Length] == ' ' || value[m.Length] == '\t'))
                {
                    return null;
                }
            }
            TypeParser parser = new TypeParser(value);
            if (!parser.ParseType()) return null;
            parser.SkipSpaces();
            if (!parser.AtEnd) return null;
            return NormalizeSpacing(value);
        }

        private static string NormalizeSpacing(string value)
        {
            StringBuilder sb = new StringBuilder();
            bool lastWasSpace = false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == ' ' || c == '\t')
                {
                    if (!lastWasSpace && sb.Length > 0) sb.Append(' ');
                    lastWasSpace = true;
                    continue;
                }
                if (c == ',' && sb.Length > 0 && sb[sb.Length - 1] == ' ')
                {
                    sb.Length = sb.Length - 1;
                }
                sb.Append(c);
                lastWasSpace = false;
                if (c == ',') sb.Append(' ');
            }
            return sb.ToString().Trim();
        }

        private sealed class TypeParser
        {
            private readonly string text;
            private int pos;

            public TypeParser(string text)
            {
                this.text = text;
            }

            public bool AtEnd { get { return pos >= text.Length; } }

            public void SkipSpaces()
            {
                while (pos < text.Length && (text[pos] == ' ' || text[pos] == '\t')) pos++;
            }

            private bool Consume(char c)
            {
                SkipSpaces();
                if (pos < text.Length && text[pos] == c)
                {
                    pos++;
                    return true;
                }
                return false;
            }

            public bool ParseType()
            {
                SkipSpaces();
                if (AtEnd) return false;
                if (text[pos] == '(')
                {
                    // Tuple type: at least two elements, element names
                    // must be valid non-keyword identifiers and unique.
                    pos++;
                    HashSet<string> elementNames = new HashSet<string>();
                    int elements = 0;
                    while (true)
                    {
                        if (!ParseType()) return false;
                        elements++;
                        SkipSpaces();
                        if (!AtEnd && (char.IsLetter(text[pos]) ||
                                       text[pos] == '_' || text[pos] == '@'))
                        {
                            string name;
                            bool verbatim;
                            if (!ParseIdentifier(out name, out verbatim)) return false;
                            if (!verbatim && IsKeyword(name)) return false;
                            if (!elementNames.Add(name)) return false;
                        }
                        if (Consume(',')) continue;
                        break;
                    }
                    if (elements < 2) return false;
                    if (!Consume(')')) return false;
                }
                else
                {
                    List<string> segments;
                    List<bool> verbatimFlags;
                    if (!ParseQualifiedName(out segments, out verbatimFlags)) return false;
                    string last = segments[segments.Count - 1];
                    bool lastVerbatim = verbatimFlags[verbatimFlags.Count - 1];
                    // void is only valid as a whole return type (handled
                    // in NormalizeType); never as an element/argument.
                    if (!lastVerbatim && last == "void") return false;
                    if (segments.Count == 1 && !lastVerbatim && last == "var") return false;
                    bool systemQualified = segments.Count == 1 ||
                        segments[0] == "System" || segments[0] == "global";
                    SkipSpaces();
                    if (pos < text.Length && text[pos] == '<')
                    {
                        pos++;
                        int args = 0;
                        while (true)
                        {
                            if (!ParseType()) return false;
                            args++;
                            if (Consume(',')) continue;
                            break;
                        }
                        if (!Consume('>')) return false;
                        if (!lastVerbatim && systemQualified &&
                            !CheckGenericArity(last, args)) return false;
                    }
                    else if (!lastVerbatim && systemQualified &&
                             KnownGenericArity.ContainsKey(last))
                    {
                        // e.g. bare "List" without type arguments.
                        return false;
                    }
                    else if (!lastVerbatim && systemQualified && last == "Func")
                    {
                        return false;
                    }
                }
                // Suffixes: array ranks and a single nullable marker.
                // Pointers are rejected (generated code is not unsafe),
                // and "int??" is rejected.
                bool lastWasNullable = false;
                while (true)
                {
                    SkipSpaces();
                    if (AtEnd) return true;
                    char c = text[pos];
                    if (c == '[')
                    {
                        pos++;
                        SkipSpaces();
                        while (pos < text.Length && text[pos] == ',')
                        {
                            pos++;
                            SkipSpaces();
                        }
                        if (!Consume(']')) return false;
                        lastWasNullable = false;
                    }
                    else if (c == '?')
                    {
                        if (lastWasNullable) return false;
                        pos++;
                        lastWasNullable = true;
                    }
                    else if (c == '*')
                    {
                        return false;
                    }
                    else
                    {
                        return true;
                    }
                }
            }

            private static bool CheckGenericArity(string name, int args)
            {
                int exact;
                if (KnownGenericArity.TryGetValue(name, out exact))
                {
                    return args == exact;
                }
                switch (name)
                {
                    case "Action": return args >= 1 && args <= 16;
                    case "Func": return args >= 1 && args <= 17;
                    case "IEnumerator": return args == 1;
                    case "IEnumerable": return args == 1;
                    case "IList": return args == 1;
                    case "ICollection": return args == 1;
                    case "IDictionary": return args == 2;
                    case "IAsyncEnumerable": return args == 1;
                    case "IComparable": return args == 1;
                    case "Lazy": return args == 1;
                    case "Task": return args == 1;
                    case "ValueTask": return args == 1;
                    case "IComparer": return args == 1;
                    case "IEqualityComparer": return args == 1;
                    case "IProgress": return args == 1;
                    case "IObservable": return args == 1;
                    case "IObserver": return args == 1;
                    // Known non-generic framework/Unity types: a type
                    // argument list on these does not compile
                    // (IDisposable<int>, StringBuilder<int>, ...).
                    case "IDisposable":
                    case "IAsyncDisposable":
                    case "ICloneable":
                    case "IFormattable":
                    case "StringBuilder":
                    case "String":
                    case "Boolean":
                    case "Char":
                    case "Byte":
                    case "SByte":
                    case "Int16":
                    case "UInt16":
                    case "Int32":
                    case "UInt32":
                    case "Int64":
                    case "UInt64":
                    case "Single":
                    case "Double":
                    case "Decimal":
                    case "Void":
                    case "Object":
                    case "DateTime":
                    case "DateTimeOffset":
                    case "TimeSpan":
                    case "Guid":
                    case "Exception":
                    case "Attribute":
                    case "EventArgs":
                    case "Math":
                    case "Convert":
                    case "Environment":
                    case "Random":
                    case "CancellationToken":
                    case "CancellationTokenSource":
                    case "MonoBehaviour":
                    case "ScriptableObject":
                    case "GameObject":
                    case "Transform":
                    case "Vector2":
                    case "Vector3":
                    case "Vector4":
                    case "Quaternion":
                    case "Color":
                    case "Color32":
                    case "Rigidbody":
                    case "Collider":
                    case "Sprite":
                    case "Texture2D":
                    case "Material":
                    case "AudioSource":
                    case "Animator":
                    case "Camera":
                    case "Rect":
                    case "Bounds":
                    case "LayerMask":
                    case "Matrix4x4":
                    case "Mathf":
                    case "Input":
                    case "Scene":
                    case "Handles":
                        return false;
                    default: return true;
                }
            }

            private bool ParseQualifiedName(out List<string> segments,
                out List<bool> verbatimFlags)
            {
                segments = new List<string>();
                verbatimFlags = new List<bool>();
                string segment;
                bool verbatim;
                if (!ParseIdentifier(out segment, out verbatim)) return false;
                segments.Add(segment);
                verbatimFlags.Add(verbatim);
                while (true)
                {
                    SkipSpaces();
                    if (pos + 1 < text.Length && text[pos] == ':' && text[pos + 1] == ':')
                    {
                        // Only global:: is a valid alias qualifier here.
                        if (segments.Count != 1 || segments[0] != "global") return false;
                        pos += 2;
                        if (!ParseIdentifier(out segment, out verbatim)) return false;
                        segments.Add(segment);
                        verbatimFlags.Add(verbatim);
                        continue;
                    }
                    if (pos < text.Length && text[pos] == '.')
                    {
                        pos++;
                        if (!ParseIdentifier(out segment, out verbatim)) return false;
                        segments.Add(segment);
                        verbatimFlags.Add(verbatim);
                    }
                    else
                    {
                        break;
                    }
                }
                for (int i = 0; i < segments.Count; i++)
                {
                    if (verbatimFlags[i]) continue;
                    string name = segments[i];
                    if (TypeKeywords.Contains(name))
                    {
                        // Type keywords are only valid as a single segment
                        // (e.g. "int", not "System.int" or "int.Foo").
                        if (segments.Count != 1) return false;
                    }
                    else if (IsKeyword(name) && name != "global")
                    {
                        return false;
                    }
                }
                return true;
            }

            private bool ParseIdentifier(out string name, out bool verbatim)
            {
                name = null;
                verbatim = false;
                SkipSpaces();
                if (pos < text.Length && text[pos] == '@')
                {
                    verbatim = true;
                    pos++;
                }
                if (AtEnd) return false;
                char first = text[pos];
                if (!char.IsLetter(first) && first != '_') return false;
                int start = pos;
                pos++;
                while (pos < text.Length &&
                       (char.IsLetterOrDigit(text[pos]) || text[pos] == '_'))
                {
                    pos++;
                }
                name = text.Substring(start, pos - start);
                return true;
            }
        }
    }

    /// <summary>
    /// Generates one .cs file per class from the diagram model. The diagram
    /// itself is never mutated; naming rules are applied to the output only.
    /// Invalid combinations are corrected and reported as warnings instead of
    /// emitting code that does not compile.
    /// </summary>
    public static class CSharpCodeGenerator
    {
        private sealed class Context
        {
            public ClassDiagram Diagram;
            public GenerationOptions Options;
            public ResolvedRules Rules;
            public List<string> Warnings = new List<string>();
            // Generated type name keyed by class id (task requirement),
            // plus a reference-keyed map so duplicate ids/names still
            // resolve to each class's own generated name.
            public Dictionary<string, string> NameMap = new Dictionary<string, string>();
            public Dictionary<ClassDefinition, string> GeneratedNames =
                new Dictionary<ClassDefinition, string>();
            // Original type-name token -> generated name (first class wins)
            // for rewriting references inside type strings.
            public Dictionary<string, string> ReferenceNameMap =
                new Dictionary<string, string>();
            public Dictionary<string, ClassDefinition> ClassByName =
                new Dictionary<string, ClassDefinition>();
            public HashSet<string> EnumNames = new HashSet<string>();
            // Per-enum member name map: original (sanitized) name and
            // generated name both map to the generated member name, so
            // initializers follow naming-rule renames. Keyed by class
            // reference because same-named enums may coexist.
            public Dictionary<ClassDefinition, Dictionary<string, string>>
                EnumMemberNames =
                new Dictionary<ClassDefinition, Dictionary<string, string>>();
            public string IndentUnit = "    ";
            public bool KrBraces;
            // File currently being generated (for namespace qualification
            // of references to known diagram types).
            public ClassDefinition CurrentClass;
            public string CurrentNamespace = "";

            public bool UnityMode { get { return Options.Mode == GenerationMode.Unity; } }

            public void Warn(string message)
            {
                if (!Warnings.Contains(message)) Warnings.Add(message);
            }

            public string GeneratedNameOf(ClassDefinition cls)
            {
                string name;
                if (cls != null && GeneratedNames.TryGetValue(cls, out name)) return name;
                return CSharpSyntax.SanitizeIdentifier(
                    cls != null ? cls.Name : null, "NewClass");
            }

            public ClassDefinition FindClassById(string id)
            {
                if (string.IsNullOrEmpty(id)) return null;
                for (int i = 0; i < Diagram.Classes.Count; i++)
                {
                    if (Diagram.Classes[i].Id == id) return Diagram.Classes[i];
                }
                return null;
            }

            public ClassDefinition FindClassByName(string name)
            {
                if (string.IsNullOrEmpty(name)) return null;
                ClassDefinition cls;
                return ClassByName.TryGetValue(name, out cls) ? cls : null;
            }
        }

        private sealed class FileContext
        {
            public HashSet<string> Usings = new HashSet<string>();
        }

        private sealed class MemberState
        {
            public HashSet<string> NonMethodNames = new HashSet<string>();
            public HashSet<string> MethodNames = new HashSet<string>();
            public HashSet<string> MethodSignatures = new HashSet<string>();
        }

        public static GenerationResult Generate(ClassDiagram diagram, GenerationOptions options)
        {
            try
            {
                return GenerateCore(diagram, options);
            }
            catch (Exception ex)
            {
                // Generation must never throw into the editor window;
                // report the failure as a warning instead.
                GenerationResult failed = new GenerationResult();
                failed.Warnings.Add("警告 コード生成中に予期しないエラーが発生したため、" +
                    "生成を中断しました: " + ex.GetType().Name + ": " + ex.Message);
                return failed;
            }
        }

        private static GenerationResult GenerateCore(ClassDiagram diagram, GenerationOptions options)
        {
            GenerationResult result = new GenerationResult();
            if (diagram == null)
            {
                result.Warnings.Add("警告 クラス図データがnullのため生成できませんでした。");
                return result;
            }
            if (options == null) options = new GenerationOptions();
            NormalizeDiagram(diagram);

            Context ctx = new Context();
            ctx.Diagram = diagram;
            ctx.Options = options;
            ctx.Rules = options.ApplyRules && options.Rules != null
                ? options.Rules
                : new ResolvedRules();
            if (ctx.Rules.Values == null)
                ctx.Rules.Values = new Dictionary<string, string>();
            if (ctx.Rules.Conflicts == null)
                ctx.Rules.Conflicts = new List<string>();
            for (int i = 0; i < ctx.Rules.Conflicts.Count; i++)
            {
                if (!string.IsNullOrEmpty(ctx.Rules.Conflicts[i]))
                    ctx.Warn(ctx.Rules.Conflicts[i]);
            }

            string indent = ctx.Rules.Get("indent", "4");
            if (indent == "tab")
            {
                ctx.IndentUnit = "\t";
            }
            else
            {
                int count;
                if (!int.TryParse(indent, out count) || count < 1 || count > 8)
                {
                    if (ctx.Rules.Has("indent"))
                    {
                        ctx.Warn("警告 コード規約 indent の値 '" + indent +
                            "' は不正なため適用せず、4スペースで出力します。");
                    }
                    count = 4;
                }
                ctx.IndentUnit = new string(' ', count);
            }
            string braceStyle = ValidRuleValue(ctx, "braceStyle", "allman",
                new string[] { "allman", "kr" });
            ctx.KrBraces = braceStyle == "kr";

            if (ctx.UnityMode)
            {
                int major, minor;
                if (!TryParseVersion(options.UnityVersion, out major, out minor))
                {
                    ctx.Warn("警告 対象Unityバージョン '" + options.UnityVersion +
                        "' を判定できないため、6000.3以降として生成します。");
                }
                else if (major < 6000 || (major == 6000 && minor < 3))
                {
                    ctx.Warn("対象Unityバージョン '" + options.UnityVersion +
                        "' は想定（6000.3以降）より古いため、API互換は保証されません。");
                }
            }

            // First pass: generated type names (naming rules applied here so
            // references in other files can be rewritten consistently).
            // Duplicate qualified names are renamed so the output compiles.
            HashSet<string> usedQualifiedNames = new HashSet<string>();
            HashSet<string> seenIds = new HashSet<string>();
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition cls = diagram.Classes[i];
                string sanitized = CSharpSyntax.SanitizeIdentifier(cls.Name, "NewClass");
                string key = cls.Kind == ClassKind.Interface ? "naming.interface"
                    : cls.Kind == ClassKind.Enum ? "naming.enum"
                    : cls.Kind == ClassKind.Struct ? "naming.struct"
                    : "naming.class";
                string generated = ApplyNaming(ctx, key, sanitized, cls.Name, cls.Name);
                if (cls.Kind == ClassKind.Struct && !ctx.Rules.Has(key))
                {
                    generated = ApplyNaming(ctx, "naming.class", sanitized, cls.Name, cls.Name);
                }
                string ns = SanitizeNamespaceText(cls.Namespace);
                string plain = CSharpSyntax.StripAt(generated);
                if (usedQualifiedNames.Contains(ns + "." + plain))
                {
                    int suffix = 2;
                    string renamed;
                    do
                    {
                        renamed = CSharpSyntax.SanitizeIdentifier(plain + suffix, plain);
                        suffix++;
                    }
                    while (usedQualifiedNames.Contains(
                        ns + "." + CSharpSyntax.StripAt(renamed)));
                    ctx.Warn("警告 [" + cls.Name + "] 命名規則適用後の型名 '" + plain +
                        "' が同名前空間で重複するため '" +
                        CSharpSyntax.StripAt(renamed) + "' に改名して出力します。");
                    generated = renamed;
                    plain = CSharpSyntax.StripAt(generated);
                }
                usedQualifiedNames.Add(ns + "." + plain);
                ctx.GeneratedNames[cls] = generated;
                if (KnownTypeUsings.ContainsKey(plain) ||
                    UnityTypeNames.Contains(plain) ||
                    UnitySpecialUsings.ContainsKey(plain))
                {
                    ctx.Warn("警告 [" + cls.Name + "] 型名 '" + plain +
                        "' は既知のフレームワーク/Unity型名と競合します。" +
                        "参照は名前空間で修飾して曖昧さを避けますが、改名を推奨します。");
                }
                if (string.IsNullOrEmpty(cls.Id))
                {
                    ctx.Warn("警告 [" + cls.Name + "] クラスIDが未設定のため、" +
                        "関係線の解決に影響する場合があります。");
                }
                else if (!seenIds.Add(cls.Id))
                {
                    ctx.Warn("警告 [" + cls.Name + "] クラスIDが重複しています。" +
                        "関係線は先に見つかったクラスへ解決されます。");
                }
                else
                {
                    ctx.NameMap[cls.Id] = generated;
                }
                string original = (cls.Name ?? "").Trim();
                if (original.Length > 0 && !ctx.ReferenceNameMap.ContainsKey(original))
                    ctx.ReferenceNameMap[original] = generated;
                string sanitizedPlain = CSharpSyntax.StripAt(sanitized);
                if (!ctx.ReferenceNameMap.ContainsKey(sanitizedPlain))
                    ctx.ReferenceNameMap[sanitizedPlain] = generated;
                if (original.Length > 0 && !ctx.ClassByName.ContainsKey(original))
                    ctx.ClassByName[original] = cls;
                if (!ctx.ClassByName.ContainsKey(sanitizedPlain))
                    ctx.ClassByName[sanitizedPlain] = cls;
                if (cls.Kind == ClassKind.Enum)
                {
                    ctx.EnumNames.Add(plain);
                    Dictionary<string, string> memberNames =
                        new Dictionary<string, string>();
                    HashSet<string> usedMembers = new HashSet<string>();
                    for (int j = 0; j < cls.EnumValues.Count; j++)
                    {
                        string raw = (cls.EnumValues[j] ?? "").Trim();
                        int equals = raw.IndexOf('=');
                        string namePart = equals >= 0
                            ? raw.Substring(0, equals).Trim() : raw;
                        if (namePart.Length == 0) continue;
                        string sanitizedMember = CSharpSyntax.SanitizeIdentifier(
                            namePart, "Value" + j);
                        string originalPlain =
                            CSharpSyntax.StripAt(sanitizedMember);
                        string generatedMember = ApplyNaming(ctx,
                            "naming.constant", sanitizedMember, cls.Name,
                            namePart);
                        if (!usedMembers.Add(generatedMember)) continue;
                        if (!memberNames.ContainsKey(originalPlain))
                            memberNames[originalPlain] = generatedMember;
                        string generatedPlain =
                            CSharpSyntax.StripAt(generatedMember);
                        if (!memberNames.ContainsKey(generatedPlain))
                            memberNames[generatedPlain] = generatedMember;
                    }
                    ctx.EnumMemberNames[cls] = memberNames;
                }
            }

            HashSet<string> usedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition cls = diagram.Classes[i];
                GeneratedFile file;
                try
                {
                    file = GenerateFile(ctx, cls);
                }
                catch (Exception ex)
                {
                    // One broken class must not stop the whole batch.
                    ctx.Warn("警告 [" + cls.Name + "] 生成中にエラーが発生したため、" +
                        "空の型として出力しました: " + ex.GetType().Name +
                        ": " + ex.Message);
                    file = new GeneratedFile();
                    file.ClassName = ctx.GeneratedNameOf(cls);
                    string kindKeyword = cls.Kind == ClassKind.Interface
                        ? "interface"
                        : cls.Kind == ClassKind.Enum ? "enum"
                        : cls.Kind == ClassKind.Struct ? "struct"
                        : cls.Kind == ClassKind.AbstractClass
                            ? "abstract class" : "class";
                    string ns = SanitizeNamespaceText(cls.Namespace);
                    StringBuilder fallback = new StringBuilder();
                    fallback.Append("// Generated by Class Diagram Editor.\n");
                    if (ns.Length > 0)
                        fallback.Append("namespace ").Append(ns).Append("\n{\n");
                    fallback.Append("public ").Append(kindKeyword).Append(' ')
                        .Append(file.ClassName).Append("\n{\n");
                    if (cls.Kind == ClassKind.Enum)
                        fallback.Append("    None\n");
                    fallback.Append("}\n");
                    if (ns.Length > 0) fallback.Append("}\n");
                    file.Content = fallback.ToString();
                }
                string baseName = CSharpSyntax.StripAt(file.ClassName);
                string fileName = baseName + ".cs";
                if (usedFileNames.Contains(fileName))
                {
                    int suffix = 2;
                    while (usedFileNames.Contains(baseName + "_" + suffix + ".cs")) suffix++;
                    fileName = baseName + "_" + suffix + ".cs";
                    ctx.Warn("警告 [" + cls.Name + "] ファイル名 '" + baseName +
                        ".cs' が重複するため '" + fileName + "' として出力します。");
                }
                usedFileNames.Add(fileName);
                file.FileName = fileName;
                result.Files.Add(file);
            }
            result.Warnings = ctx.Warnings;
            return result;
        }

        private static void NormalizeDiagram(ClassDiagram diagram)
        {
            if (diagram.Classes == null) diagram.Classes = new List<ClassDefinition>();
            if (diagram.Relationships == null)
                diagram.Relationships = new List<RelationshipDefinition>();
            diagram.Classes.RemoveAll(delegate (ClassDefinition c) { return c == null; });
            diagram.Relationships.RemoveAll(
                delegate (RelationshipDefinition r) { return r == null; });
            for (int i = 0; i < diagram.Classes.Count; i++)
            {
                ClassDefinition cls = diagram.Classes[i];
                if (cls.Fields == null) cls.Fields = new List<FieldDefinition>();
                if (cls.Properties == null) cls.Properties = new List<PropertyDefinition>();
                if (cls.Methods == null) cls.Methods = new List<MethodDefinition>();
                if (cls.EnumValues == null) cls.EnumValues = new List<string>();
                if (cls.LifecycleMethods == null)
                    cls.LifecycleMethods = new List<string>();
                cls.Fields.RemoveAll(delegate (FieldDefinition f) { return f == null; });
                cls.Properties.RemoveAll(
                    delegate (PropertyDefinition p) { return p == null; });
                cls.Methods.RemoveAll(delegate (MethodDefinition m) { return m == null; });
                for (int j = 0; j < cls.Methods.Count; j++)
                {
                    if (cls.Methods[j].Parameters == null)
                        cls.Methods[j].Parameters = new List<ParameterDefinition>();
                    cls.Methods[j].Parameters.RemoveAll(
                        delegate (ParameterDefinition p) { return p == null; });
                }
            }
        }

        private static bool TryParseVersion(string version, out int major, out int minor)
        {
            major = 0;
            minor = 0;
            if (string.IsNullOrEmpty(version)) return false;
            List<int> parts = new List<int>();
            int current = 0;
            bool inNumber = false;
            for (int i = 0; i <= version.Length; i++)
            {
                if (i < version.Length && char.IsDigit(version[i]))
                {
                    current = current * 10 + (version[i] - '0');
                    inNumber = true;
                }
                else if (inNumber)
                {
                    parts.Add(current);
                    current = 0;
                    inNumber = false;
                    if (parts.Count >= 2) break;
                    if (i < version.Length && version[i] != '.') break;
                }
                else if (parts.Count == 0 && i < version.Length &&
                         !char.IsWhiteSpace(version[i]))
                {
                    // Leading non-digit text such as "Unity 6000.3" is
                    // tolerated by continuing the scan.
                    continue;
                }
            }
            if (parts.Count == 0) return false;
            major = parts[0];
            minor = parts.Count > 1 ? parts[1] : 0;
            return true;
        }

        private static string ValidRuleValue(Context ctx, string key, string fallback,
            string[] allowed)
        {
            string value = ctx.Rules.Get(key, null);
            if (string.IsNullOrEmpty(value)) return fallback;
            value = value.Trim();
            for (int i = 0; i < allowed.Length; i++)
            {
                if (value == allowed[i]) return value;
            }
            ctx.Warn("警告 コード規約 " + key + " の値 '" + value +
                "' は不正なため適用しません。");
            return fallback;
        }

        private static string SanitizeNamespaceText(string value)
        {
            value = (value ?? "").Trim();
            if (value.Length == 0) return "";
            string[] segments = value.Split('.');
            List<string> cleaned = new List<string>();
            for (int i = 0; i < segments.Length; i++)
            {
                string segment = segments[i].Trim();
                if (segment.Length == 0) continue;
                cleaned.Add(CSharpSyntax.SanitizeIdentifier(segment, "Namespace"));
            }
            return string.Join(".", cleaned.ToArray());
        }

        private static string ApplyNaming(Context ctx, string key, string sanitizedName,
            string className, string memberName)
        {
            string style = ctx.Rules.Get(key, null);
            if (string.IsNullOrEmpty(style)) return sanitizedName;
            style = style.Trim();
            switch (style)
            {
                case "PascalCase":
                case "camelCase":
                case "_camelCase":
                case "m_camelCase":
                case "s_camelCase":
                case "UPPER_SNAKE_CASE":
                case "UPPER_SNAKE":
                case "snake_case":
                case "IPascalCase":
                case "I+PascalCase":
                    break;
                default:
                    ctx.Warn("警告 コード規約 " + key + " の値 '" + style +
                        "' は不正なため適用しません。");
                    return sanitizedName;
            }
            string plain = CSharpSyntax.StripAt(sanitizedName);
            if (NamingUtil.Matches(style, plain)) return sanitizedName;
            string renamed = NamingUtil.Apply(style, plain);
            ctx.Warn("規約違反 [" + className + "." + memberName + "] 命名規則 " + key +
                "（" + style + "）に違反しています。修正提案: '" + plain + "' を '" +
                renamed + "' に変更しました（生成コードに反映済み、クラス図は変更していません）。");
            return CSharpSyntax.SanitizeIdentifier(renamed, plain);
        }

        private static GeneratedFile GenerateFile(Context ctx, ClassDefinition cls)
        {
            FileContext file = new FileContext();
            string generatedName = ctx.GeneratedNameOf(cls);
            string ns = SanitizeNamespace(ctx, cls);
            ctx.CurrentClass = cls;
            ctx.CurrentNamespace = ns;
            bool fileScoped = false;
            if (ns.Length > 0 && ValidRuleValue(ctx, "namespaceStyle", "block",
                new string[] { "block", "fileScoped" }) == "fileScoped")
            {
                if (ctx.UnityMode)
                {
                    ctx.Warn("警告 [" + cls.Name + "] ファイルスコープ名前空間はUnity 6000.3の" +
                        "C#言語レベルでは使用できないため、ブロック形式で出力します。");
                }
                else
                {
                    fileScoped = true;
                }
            }

            int baseLevel = ns.Length > 0 && !fileScoped ? 1 : 0;
            List<string> body = new List<string>();
            WriteType(ctx, file, cls, generatedName, baseLevel, body);

            List<string> usings = new List<string>(file.Usings);
            string usingOrder = ValidRuleValue(ctx, "usingOrder", "alphabetical",
                new string[] { "alphabetical", "systemFirst" });
            usings.Sort(delegate (string a, string b)
            {
                if (usingOrder == "systemFirst")
                {
                    bool aSystem = a == "System" || a.StartsWith("System.");
                    bool bSystem = b == "System" || b.StartsWith("System.");
                    if (aSystem != bSystem) return aSystem ? -1 : 1;
                }
                return string.Compare(a, b, StringComparison.Ordinal);
            });

            StringBuilder sb = new StringBuilder();
            sb.Append("// Generated by Class Diagram Editor.\n");
            for (int i = 0; i < usings.Count; i++)
            {
                sb.Append("using ").Append(usings[i]).Append(";\n");
            }
            if (usings.Count > 0) sb.Append('\n');
            if (ns.Length > 0 && fileScoped)
            {
                sb.Append("namespace ").Append(ns).Append(";\n\n");
            }
            else if (ns.Length > 0)
            {
                sb.Append("namespace ").Append(ns);
                if (ctx.KrBraces) sb.Append(" {\n");
                else sb.Append("\n{\n");
            }
            for (int i = 0; i < body.Count; i++)
            {
                sb.Append(body[i]).Append('\n');
            }
            if (ns.Length > 0 && !fileScoped)
            {
                sb.Append("}\n");
            }

            GeneratedFile generated = new GeneratedFile();
            generated.ClassName = generatedName;
            generated.Content = sb.ToString();
            return generated;
        }

        private static string SanitizeNamespace(Context ctx, ClassDefinition cls)
        {
            string value = (cls.Namespace ?? "").Trim();
            if (value.Length == 0) return "";
            string result = SanitizeNamespaceText(value);
            if (result != value)
            {
                ctx.Warn("警告 [" + cls.Name + "] 名前空間 '" + value +
                    "' は識別子として不正なため '" + result + "' に修正しました。");
            }
            return result;
        }

        private static void AddLine(Context ctx, List<string> lines, int level, string text)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < level; i++) sb.Append(ctx.IndentUnit);
            sb.Append(text);
            lines.Add(sb.ToString());
        }

        private static void OpenBlock(Context ctx, List<string> lines, int level, string header)
        {
            if (ctx.KrBraces)
            {
                AddLine(ctx, lines, level, header + " {");
            }
            else
            {
                AddLine(ctx, lines, level, header);
                AddLine(ctx, lines, level, "{");
            }
        }

        private static void WriteXmlDoc(Context ctx, List<string> lines, int level, string name)
        {
            if (ValidRuleValue(ctx, "xmlDoc", "none",
                new string[] { "none", "required" }) != "required") return;
            AddLine(ctx, lines, level, "/// <summary>");
            AddLine(ctx, lines, level, "/// " + CSharpSyntax.StripAt(name));
            AddLine(ctx, lines, level, "/// </summary>");
        }

        private static string ValidAccess(Context ctx, string access, string fallback,
            string className, string memberName)
        {
            string value = DiagramSerializer.NormalizeAccess(access, fallback);
            // If two different fallbacks give different results, the
            // original value was invalid and the fallback was used.
            string probe = DiagramSerializer.NormalizeAccess(access,
                fallback == "public" ? "private" : "public");
            if (probe != value)
            {
                ctx.Warn("警告 [" + className + "." + memberName + "] アクセス修飾子 '" +
                    access + "' は不正なため '" + fallback + "' に修正しました。");
            }
            return value;
        }

        private static string FixStructAccess(Context ctx, string access,
            string className, string memberName)
        {
            // Structs cannot declare protected members (CS0666).
            if (access == "protected" || access == "private protected")
            {
                ctx.Warn("警告 [" + className + "." + memberName +
                    "] structではprotectedメンバーを宣言できないためprivateに修正しました。");
                return "private";
            }
            if (access == "protected internal")
            {
                ctx.Warn("警告 [" + className + "." + memberName +
                    "] structではprotected internalメンバーを宣言できないためinternalに修正しました。");
                return "internal";
            }
            return access;
        }

        private static char PreviousSignificantChar(string text, int index)
        {
            for (int i = index - 1; i >= 0; i--)
            {
                if (text[i] != ' ' && text[i] != '\t') return text[i];
            }
            return '\0';
        }

        // Finds the diagram type a name token refers to. The token may
        // be the original name, its sanitized form, or the generated
        // (renamed) name. When a qualifier is given it must match the
        // type's namespace; otherwise a type in the preferred namespace
        // wins over the first same-named type.
        private static ClassDefinition FindTypeClass(Context ctx, string token,
            string preferredNamespace, string qualifier)
        {
            if (string.IsNullOrEmpty(token)) return null;
            string plain = CSharpSyntax.StripAt(token);
            string qualifierNs = qualifier == null
                ? null : SanitizeNamespaceText(qualifier);
            ClassDefinition first = null;
            for (int i = 0; i < ctx.Diagram.Classes.Count; i++)
            {
                ClassDefinition candidate = ctx.Diagram.Classes[i];
                string original = (candidate.Name ?? "").Trim();
                string sanitizedPlain = CSharpSyntax.StripAt(
                    CSharpSyntax.SanitizeIdentifier(candidate.Name, "NewClass"));
                string generatedPlain = CSharpSyntax.StripAt(
                    ctx.GeneratedNameOf(candidate));
                if (original != plain && sanitizedPlain != plain &&
                    generatedPlain != plain)
                {
                    continue;
                }
                string candidateNs = SanitizeNamespaceText(candidate.Namespace);
                if (qualifierNs != null)
                {
                    if (candidateNs == qualifierNs) return candidate;
                    continue;
                }
                if (first == null) first = candidate;
                if (candidateNs == (preferredNamespace ?? ""))
                    return candidate;
            }
            return qualifierNs != null ? null : first;
        }

        private static ClassDefinition FindReferenceClass(Context ctx, string token)
        {
            return FindTypeClass(ctx, token, ctx.CurrentNamespace, null);
        }

        // Generated name of a known type, qualified with its namespace
        // when referenced from a different namespace. The global::
        // prefix prevents shadowing by a nested namespace segment
        // (e.g. referencing B.Foo from inside A.B).
        private static string QualifiedGeneratedName(Context ctx,
            ClassDefinition known)
        {
            string generated = ctx.GeneratedNameOf(known);
            string knownNs = SanitizeNamespaceText(known.Namespace);
            if (knownNs == ctx.CurrentNamespace) return generated;
            if (knownNs.Length == 0) return "global::" + generated;
            return "global::" + knownNs + "." + generated;
        }

        private static string MapTypeReferences(Context ctx, string type)
        {
            return MapTypeReferences(ctx, type, true);
        }

        // Rewrites references to diagram types inside a type string so
        // they follow naming-rule renames and namespace qualification.
        // Explicitly qualified references (Other.foo, global::foo) and
        // verbatim names (@class) are followed as well; a qualifier
        // that does not match any diagram namespace is left alone
        // (external type such as System.String).
        private static string MapTypeReferences(Context ctx, string type,
            bool qualify)
        {
            if (string.IsNullOrEmpty(type)) return type;
            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < type.Length)
            {
                char c = type[i];
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    int start = i;
                    List<string> segments = new List<string>();
                    List<string> separators = new List<string>();
                    while (true)
                    {
                        if (i < type.Length && type[i] == '@') i++;
                        int segStart = i;
                        while (i < type.Length &&
                               (char.IsLetterOrDigit(type[i]) || type[i] == '_'))
                            i++;
                        if (i == segStart) break;
                        segments.Add(type.Substring(segStart, i - segStart));
                        int save = i;
                        while (i < type.Length &&
                               (type[i] == ' ' || type[i] == '\t')) i++;
                        string separator = null;
                        if (i + 1 < type.Length && type[i] == ':' &&
                            type[i + 1] == ':')
                        {
                            separator = "::";
                            i += 2;
                        }
                        else if (i < type.Length && type[i] == '.')
                        {
                            separator = ".";
                            i++;
                        }
                        if (separator == null)
                        {
                            i = save;
                            break;
                        }
                        while (i < type.Length &&
                               (type[i] == ' ' || type[i] == '\t')) i++;
                        if (i >= type.Length ||
                            !(char.IsLetter(type[i]) || type[i] == '_' ||
                              type[i] == '@'))
                        {
                            i = save;
                            break;
                        }
                        separators.Add(separator);
                    }
                    string originalText = type.Substring(start, i - start);
                    if (segments.Count == 0)
                    {
                        sb.Append(c);
                        i = start + 1;
                        continue;
                    }
                    char prev = PreviousSignificantChar(type, start);
                    // A single token right after a type is a tuple
                    // element name ((int Foo, string Bar)); never rewrite.
                    bool tupleElementName = segments.Count == 1 &&
                        (char.IsLetterOrDigit(prev) || prev == '_' ||
                         prev == ']' || prev == '>' || prev == '?');
                    string root = segments[segments.Count - 1];
                    bool isGlobal = segments.Count > 1 &&
                        segments[0] == "global" && separators[0] == "::";
                    string qualifier = null;
                    if (segments.Count > 1)
                    {
                        List<string> qualifierParts = new List<string>();
                        for (int k = isGlobal ? 1 : 0;
                             k < segments.Count - 1; k++)
                        {
                            qualifierParts.Add(segments[k]);
                        }
                        qualifier = string.Join(".", qualifierParts.ToArray());
                    }
                    ClassDefinition known = tupleElementName
                        ? null
                        : FindTypeClass(ctx, root,
                            isGlobal && qualifier.Length == 0
                                ? ""
                                : ctx.CurrentNamespace,
                            qualifier != null && qualifier.Length == 0
                                ? null
                                : qualifier);
                    if (known != null && segments.Count == 1)
                    {
                        int j = i;
                        while (j < type.Length &&
                               (type[j] == ' ' || type[j] == '\t')) j++;
                        if (j < type.Length && type[j] == '<')
                        {
                            // Diagram types are not generic; a bare
                            // generic use refers to the framework type
                            // (e.g. List<int>), not the diagram type.
                            ctx.Warn("警告 [" +
                                (ctx.CurrentClass != null
                                    ? ctx.CurrentClass.Name : "") +
                                "] 型 '" + root + "' はクラス図内の" +
                                "非ジェネリック型と同名ですが、型引数が" +
                                "あるためフレームワーク型として出力します。");
                            known = null;
                        }
                    }
                    if (known != null)
                    {
                        sb.Append(qualify
                            ? QualifiedGeneratedName(ctx, known)
                            : CSharpSyntax.StripAt(
                                ctx.GeneratedNameOf(known)));
                    }
                    else
                    {
                        sb.Append(originalText);
                    }
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
            return sb.ToString();
        }

        private static readonly Dictionary<string, string> KnownTypeUsings =
            new Dictionary<string, string>
            {
                { "List", "System.Collections.Generic" },
                { "Dictionary", "System.Collections.Generic" },
                { "HashSet", "System.Collections.Generic" },
                { "Queue", "System.Collections.Generic" },
                { "Stack", "System.Collections.Generic" },
                { "LinkedList", "System.Collections.Generic" },
                { "SortedList", "System.Collections.Generic" },
                { "SortedDictionary", "System.Collections.Generic" },
                { "SortedSet", "System.Collections.Generic" },
                { "ISet", "System.Collections.Generic" },
                { "IReadOnlyList", "System.Collections.Generic" },
                { "IReadOnlyCollection", "System.Collections.Generic" },
                { "IReadOnlyDictionary", "System.Collections.Generic" },
                { "KeyValuePair", "System.Collections.Generic" },
                { "IAsyncEnumerable", "System.Collections.Generic" },
                { "Task", "System.Threading.Tasks" },
                { "ValueTask", "System.Threading.Tasks" },
                { "Lazy", "System" },
                { "Comparison", "System" },
                { "Converter", "System" },
                { "Span", "System" },
                { "ReadOnlySpan", "System" },
                { "Memory", "System" },
                { "ReadOnlyMemory", "System" },
                { "ArraySegment", "System" },
                { "DateTime", "System" },
                { "DateTimeOffset", "System" },
                { "TimeSpan", "System" },
                { "Guid", "System" },
                { "Exception", "System" },
                { "Action", "System" },
                { "Func", "System" },
                { "Predicate", "System" },
                { "IDisposable", "System" },
                { "IComparable", "System" },
                { "IEquatable", "System" },
                { "Nullable", "System" },
                { "StringBuilder", "System.Text" },
                { "CancellationToken", "System.Threading" },
                { "CancellationTokenSource", "System.Threading" },
                { "Math", "System" },
                { "Convert", "System" },
                { "Environment", "System" },
                // Capitalized aliases of the built-in types still need
                // "using System;" (String, Int32, Boolean, Void, ...).
                { "String", "System" },
                { "Boolean", "System" },
                { "Char", "System" },
                { "Byte", "System" },
                { "SByte", "System" },
                { "Int16", "System" },
                { "UInt16", "System" },
                { "Int32", "System" },
                { "UInt32", "System" },
                { "Int64", "System" },
                { "UInt64", "System" },
                { "Single", "System" },
                { "Double", "System" },
                { "Decimal", "System" },
                { "Void", "System" },
                { "IntPtr", "System" },
                { "UIntPtr", "System" },
                { "ICloneable", "System" },
                { "IFormattable", "System" },
                { "IAsyncDisposable", "System" },
                { "IComparer", "System.Collections" },
                { "IEqualityComparer", "System.Collections.Generic" },
                { "IProgress", "System" },
                { "IObservable", "System" },
                { "IObserver", "System" }
            };

        private static readonly HashSet<string> UnityTypeNames = new HashSet<string>
        {
            "MonoBehaviour", "ScriptableObject", "GameObject", "Transform",
            "Vector2", "Vector3", "Vector4", "Quaternion", "Color", "Color32",
            "Rigidbody", "Rigidbody2D", "Collider", "Collider2D", "Collision",
            "Collision2D", "Sprite", "Texture2D", "Texture", "Material",
            "AudioSource", "AudioClip", "Animator", "Animation", "Camera",
            "Light", "Rect", "Bounds", "Ray", "RaycastHit", "LayerMask",
            "Matrix4x4", "Plane", "RaycastHit2D", "BoundsInt", "RectInt",
            "Hash128", "Resolution",
            "Mesh", "MeshRenderer", "Renderer", "Canvas", "RectTransform",
            "Component", "Behaviour", "WaitForSeconds", "Coroutine",
            "AsyncOperation", "Vector2Int", "Vector3Int", "SpriteRenderer",
            "WaitForFixedUpdate", "WaitForEndOfFrame", "YieldInstruction",
            "MeshFilter", "SkinnedMeshRenderer", "ParticleSystem",
            "BoxCollider", "SphereCollider", "CapsuleCollider",
            "MeshCollider", "CharacterController",
            "AudioListener", "TextAsset", "Shader", "ComputeShader",
            "RenderTexture", "Cubemap", "Font", "GUISkin", "Cursor",
            "Input", "Screen", "Application", "Time", "Mathf",
            "Debug", "Physics", "Physics2D", "Gizmos"
            // "Random" is qualified explicitly (System.Random vs
            // UnityEngine.Random ambiguity), and "Handles" lives in
            // UnityEditor, so neither gets a UnityEngine using.
            // "Object" is deliberately absent: a bare Object is
            // qualified explicitly to avoid System/UnityEngine ambiguity.
        };

        // Unity types that do not live in the UnityEngine namespace.
        private static readonly Dictionary<string, string> UnitySpecialUsings =
            new Dictionary<string, string>
            {
                { "UnityEvent", "UnityEngine.Events" },
                { "UnityAction", "UnityEngine.Events" },
                { "SceneManager", "UnityEngine.SceneManagement" },
                { "Scene", "UnityEngine.SceneManagement" },
                { "NavMesh", "UnityEngine.AI" },
                { "NavMeshAgent", "UnityEngine.AI" },
                { "Image", "UnityEngine.UI" },
                { "Text", "UnityEngine.UI" },
                { "Button", "UnityEngine.UI" },
                { "Slider", "UnityEngine.UI" },
                { "Toggle", "UnityEngine.UI" },
                { "CanvasScaler", "UnityEngine.UI" }
            };

        // Names that exist both as generic (System.Collections.Generic)
        // and non-generic (System.Collections) types.
        private static readonly HashSet<string> DualCollectionNames =
            new HashSet<string>
            {
                "IEnumerable", "IList", "ICollection", "IDictionary",
                "IEnumerator", "IComparer", "IEqualityComparer"
            };

        private static void CollectUsings(Context ctx, FileContext file, string type)
        {
            if (string.IsNullOrEmpty(type)) return;
            int i = 0;
            while (i < type.Length)
            {
                char c = type[i];
                // Verbatim names (@List<int>, @Math.PI) still refer to
                // the same framework types and need their usings.
                bool verbatim = c == '@' && i + 1 < type.Length &&
                    (char.IsLetter(type[i + 1]) || type[i + 1] == '_');
                if (char.IsLetter(c) || c == '_' || verbatim)
                {
                    int tokenStart = verbatim ? i + 1 : i;
                    int start = tokenStart;
                    i = tokenStart;
                    while (i < type.Length && (char.IsLetterOrDigit(type[i]) || type[i] == '_')) i++;
                    string token = type.Substring(start, i - start);
                    char prevChar = PreviousSignificantChar(type,
                        verbatim ? tokenStart - 1 : start);
                    bool qualified = prevChar == '.' || prevChar == ':' ||
                        char.IsLetterOrDigit(prevChar) || prevChar == '_' ||
                        prevChar == ']' || prevChar == '>' || prevChar == '?';
                    if (!qualified)
                    {
                        string ns;
                        if (DualCollectionNames.Contains(token))
                        {
                            int j = i;
                            while (j < type.Length &&
                                   (type[j] == ' ' || type[j] == '\t')) j++;
                            bool generic = j < type.Length && type[j] == '<';
                            file.Usings.Add(generic
                                ? "System.Collections.Generic"
                                : "System.Collections");
                        }
                        else if (KnownTypeUsings.TryGetValue(token, out ns))
                        {
                            file.Usings.Add(ns);
                        }
                        if (token == "Handles" &&
                            FindReferenceClass(ctx, token) == null)
                        {
                            ctx.Warn("警告 HandlesはUnityEditor名前空間の" +
                                "型のため、using UnityEngineでは解決" +
                                "しません。Editor用コードでのみ使用" +
                                "してください。");
                        }
                        if (token == "Mathf" && !ctx.UnityMode &&
                            FindReferenceClass(ctx, token) == null)
                        {
                            ctx.Warn("警告 MathfはUnityEngineの型のため、" +
                                "通常C#生成では解決しません。");
                        }
                        if (ctx.UnityMode && UnityTypeNames.Contains(token))
                        {
                            file.Usings.Add("UnityEngine");
                        }
                        if (ctx.UnityMode &&
                            UnitySpecialUsings.TryGetValue(token, out ns))
                        {
                            file.Usings.Add(ns);
                        }
                    }
                }
                else
                {
                    i++;
                }
            }
        }

        private enum TypeUse
        {
            Value,
            Return,
            Parameter
        }

        private static string ValidType(Context ctx, FileContext file, string type,
            bool allowVoid, string fallback, string className, string memberName)
        {
            string modifier;
            return ValidTypeCore(ctx, file, type,
                allowVoid ? TypeUse.Return : TypeUse.Value,
                fallback, className, memberName, out modifier);
        }

        private static string ValidParameterType(Context ctx, FileContext file,
            string type, string className, string memberName, out string modifier)
        {
            return ValidTypeCore(ctx, file, type, TypeUse.Parameter,
                "object", className, memberName, out modifier);
        }

        // Strips a leading parameter/return modifier, tolerating any
        // run of spaces/tabs between words ("ref  readonly", "ref\treadonly").
        private static bool TryStripModifier(string value, out string modifier,
            out string rest)
        {
            modifier = "";
            rest = (value ?? "").Trim();
            string[] words = new string[] { "ref", "out", "in", "params" };
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                if (rest.Length <= word.Length ||
                    !rest.StartsWith(word, StringComparison.Ordinal) ||
                    (rest[word.Length] != ' ' && rest[word.Length] != '\t'))
                {
                    continue;
                }
                string after = rest.Substring(word.Length).Trim();
                if (word == "ref" && after.Length > "readonly".Length &&
                    after.StartsWith("readonly", StringComparison.Ordinal) &&
                    (after["readonly".Length] == ' ' ||
                     after["readonly".Length] == '\t'))
                {
                    modifier = "ref readonly";
                    rest = after.Substring("readonly".Length).Trim();
                    return true;
                }
                modifier = word;
                rest = after;
                return true;
            }
            return false;
        }

        private static string ValidTypeCore(Context ctx, FileContext file, string type,
            TypeUse use, string fallback, string className, string memberName,
            out string modifier)
        {
            modifier = "";
            string value = (type ?? "").Trim();
            string rest;
            string found;
            TryStripModifier(value, out found, out rest);
            if (use == TypeUse.Parameter && found == "ref readonly")
            {
                ctx.Warn("警告 [" + className + "." + memberName +
                    "] ref readonly引数はC# 12の機能でUnity 6000.3（C# 9）では" +
                    "使用できないため ref に修正しました。");
                found = "ref";
            }
            bool modifierAllowed =
                (use == TypeUse.Parameter && found.Length > 0) ||
                (use == TypeUse.Return && (found == "ref" || found == "ref readonly"));
            string normalized = null;
            if (found.Length == 0 || modifierAllowed)
            {
                normalized = CSharpSyntax.NormalizeType(
                    rest, use == TypeUse.Return && found.Length == 0);
            }
            if (normalized != null && found == "params" && !IsParamsArrayType(normalized))
            {
                normalized = null;
            }
            if (normalized == null)
            {
                ctx.Warn("警告 [" + className + "." + memberName + "] 型 '" + type +
                    "' はこの位置ではC#の型として不正なため '" + fallback +
                    "' にフォールバックしました。");
                modifier = "";
                normalized = fallback;
            }
            else
            {
                modifier = found;
            }
            normalized = MapTypeReferences(ctx, normalized);
            normalized = QualifyAmbiguousNames(ctx, normalized, className, memberName);
            CollectUsings(ctx, file, normalized);
            return modifier.Length > 0 ? modifier + " " + normalized : normalized;
        }

        // Bare "Object" and "Random" are ambiguous once both System
        // and UnityEngine are imported, so qualify them explicitly
        // with global:: to also avoid namespace shadowing.
        private static string QualifyAmbiguousNames(Context ctx, string type,
            string className, string memberName)
        {
            if (type.IndexOf("Object", StringComparison.Ordinal) < 0 &&
                type.IndexOf("Random", StringComparison.Ordinal) < 0)
            {
                return type;
            }
            StringBuilder sb = new StringBuilder();
            List<string> replaced = new List<string>();
            int i = 0;
            while (i < type.Length)
            {
                char c = type[i];
                if (char.IsLetter(c) || c == '_')
                {
                    int start = i;
                    while (i < type.Length &&
                           (char.IsLetterOrDigit(type[i]) || type[i] == '_')) i++;
                    string token = type.Substring(start, i - start);
                    char prev = PreviousSignificantChar(type, start);
                    bool skip = prev == '.' || prev == '@' || prev == ':' ||
                        char.IsLetterOrDigit(prev) || prev == '_' ||
                        prev == ']' || prev == '>' || prev == '?';
                    if (!skip && (token == "Object" || token == "Random") &&
                        FindReferenceClass(ctx, token) == null)
                    {
                        string replacement = token == "Object"
                            ? (ctx.UnityMode
                                ? "global::UnityEngine.Object"
                                : "global::System.Object")
                            : (ctx.UnityMode
                                ? "global::UnityEngine.Random"
                                : "global::System.Random");
                        sb.Append(replacement);
                        if (!replaced.Contains(token)) replaced.Add(token);
                    }
                    else
                    {
                        sb.Append(token);
                    }
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
            for (int k = 0; k < replaced.Count; k++)
            {
                ctx.Warn("警告 [" + className + "." + memberName +
                    "] 型 '" + replaced[k] + "' はSystemとUnityEngineの" +
                    "曖昧参照になるため明示的に修飾しました。");
            }
            return sb.ToString();
        }

        private static bool IsParamsArrayType(string normalized)
        {
            string value = normalized.Trim();
            if (value.EndsWith("[]?")) value = value.Substring(0, value.Length - 1);
            return value.EndsWith("[]");
        }

        // Splits on top-level commas only, so generic arguments such as
        // Base<int, string> stay in one entry.
        private static List<string> SplitNames(string text)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(text)) return result;
            int depth = 0;
            int start = 0;
            for (int i = 0; i <= text.Length; i++)
            {
                if (i == text.Length || (text[i] == ',' && depth == 0))
                {
                    string part = text.Substring(start, i - start).Trim();
                    if (part.Length > 0) result.Add(part);
                    start = i + 1;
                    continue;
                }
                char c = text[i];
                if (c == '<' || c == '(' || c == '[') depth++;
                else if (c == '>' || c == ')' || c == ']')
                {
                    if (depth > 0) depth--;
                }
            }
            return result;
        }

        private sealed class ResolvedBase
        {
            public string Text;
            public ClassDefinition Known;
        }

        private static bool IsSimpleBaseType(string normalized)
        {
            if (normalized.StartsWith("(")) return false;
            int genericStart = normalized.IndexOf('<');
            if (genericStart < 0)
            {
                return normalized.IndexOf('[') < 0 &&
                       normalized.IndexOf('?') < 0 &&
                       normalized.IndexOf('(') < 0;
            }
            int depth = 0;
            for (int i = genericStart; i < normalized.Length; i++)
            {
                if (normalized[i] == '<') depth++;
                else if (normalized[i] == '>')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return normalized.Substring(i + 1).Trim().Length == 0;
                    }
                }
            }
            return false;
        }

        private static void RootAndQualifier(string normalized,
            out string root, out string qualifier, out string genericPart)
        {
            string head = normalized;
            genericPart = "";
            int genericStart = normalized.IndexOf('<');
            if (genericStart >= 0)
            {
                head = normalized.Substring(0, genericStart).Trim();
                genericPart = normalized.Substring(genericStart);
            }
            if (head.StartsWith("global::")) head = head.Substring("global::".Length);
            int dot = head.LastIndexOf('.');
            if (dot >= 0)
            {
                qualifier = head.Substring(0, dot).Trim();
                root = CSharpSyntax.StripAt(head.Substring(dot + 1).Trim());
            }
            else
            {
                qualifier = "";
                root = CSharpSyntax.StripAt(head.Trim());
            }
        }

        private static ResolvedBase ResolveBaseEntry(Context ctx, FileContext file,
            ClassDefinition cls, string entry, string role)
        {
            string normalized = CSharpSyntax.NormalizeType(entry, false);
            if (normalized == null || !IsSimpleBaseType(normalized))
            {
                ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                    "' はC#の型として不正なため出力しません。");
                return null;
            }
            string root, qualifier, genericPart;
            RootAndQualifier(normalized, out root, out qualifier, out genericPart);
            switch (root)
            {
                case "bool":
                case "byte":
                case "sbyte":
                case "char":
                case "decimal":
                case "double":
                case "float":
                case "int":
                case "long":
                case "short":
                case "string":
                case "uint":
                case "ulong":
                case "ushort":
                case "dynamic":
                case "ValueType":
                case "Enum":
                case "Array":
                case "Delegate":
                case "MulticastDelegate":
                    ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                        "' は基底クラス/インターフェースにできないため出力しません。");
                    return null;
                case "object":
                    if (role != "継承元" ||
                        (cls.Kind != ClassKind.Class &&
                         cls.Kind != ClassKind.AbstractClass))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                            "' はこの位置では使用できないため出力しません。");
                        return null;
                    }
                    break;
            }
            if (root == "Object" && role == "インターフェース")
            {
                ctx.Warn("警告 [" + cls.Name + "] インターフェース '" + entry +
                    "' は使用できないため出力しません。");
                return null;
            }
            // Same-namespace types win, matching type-string references.
            ClassDefinition known = FindTypeClass(ctx, root,
                SanitizeNamespaceText(cls.Namespace),
                qualifier.Length == 0 ? null : qualifier);
            if (known != null && object.ReferenceEquals(known, cls))
            {
                ctx.Warn("警告 [" + cls.Name + "] 自分自身を継承・実装することは" +
                    "できないため '" + entry + "' は出力しません。");
                return null;
            }
            bool frameworkQualifier = qualifier.Length == 0 ||
                qualifier == "System" ||
                qualifier.StartsWith("System.") ||
                qualifier == "UnityEngine" ||
                qualifier.StartsWith("UnityEngine.");
            if (known == null && frameworkQualifier &&
                genericPart.Length > 0 &&
                IsKnownExternalTypeName(root) &&
                !IsGenericCapableKnownName(root))
            {
                // e.g. IDisposable<int>: the known type is not generic.
                ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                    "' はジェネリックではない既知の型に型引数が付いているため出力しません。");
                return null;
            }
            if (known == null && frameworkQualifier &&
                IsKnownUninheritableName(ctx, root, qualifier))
            {
                // Static/sealed classes, delegates and structs cannot
                // be inherited or implemented (Math, StringBuilder,
                // Mathf, Input, Action<int>, Vector3, ...).
                ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                    "' はstatic/sealedクラス・デリゲート・struct等のため" +
                    "継承・実装できず、出力しません。");
                return null;
            }
            ResolvedBase resolved = new ResolvedBase();
            resolved.Known = known;
            string mappedGeneric = MapTypeReferences(ctx, genericPart);
            if (known != null && genericPart.Length > 0)
            {
                // Diagram types are not generic; keeping <...> would not compile.
                ctx.Warn("警告 [" + cls.Name + "] " + role + " '" + entry +
                    "' の型引数は、クラス図内の型がジェネリックではないため省略しました。");
                mappedGeneric = "";
            }
            if (known != null)
            {
                // Qualify with the known type's namespace when it differs
                // from the referencing class's namespace.
                resolved.Text = QualifiedGeneratedName(ctx, known) + mappedGeneric;
            }
            else if (root == "Object" && qualifier.Length == 0)
            {
                resolved.Text = "global::System.Object" + mappedGeneric;
            }
            else if (root == "Random" && qualifier.Length == 0)
            {
                // Unity mode was rejected above (UnityEngine.Random is
                // static); in standard mode qualify System.Random so
                // it cannot be shadowed or left unresolved.
                resolved.Text = "global::System.Random" + mappedGeneric;
            }
            else
            {
                resolved.Text = MapTypeReferences(ctx, normalized);
            }
            CollectUsings(ctx, file, resolved.Text);
            return resolved;
        }

        private static List<ClassDefinition> RawEdgeTargets(Context ctx,
            ClassDefinition node, bool wantInterface)
        {
            List<ClassDefinition> targets = new List<ClassDefinition>();
            if (node.Kind == ClassKind.Enum) return targets;
            if (!wantInterface &&
                (node.Kind == ClassKind.Interface || node.Kind == ClassKind.Struct))
            {
                return targets;
            }
            if (!wantInterface && ctx.UnityMode &&
                node.UnityBase != UnityBaseKind.None &&
                (node.Kind == ClassKind.Class ||
                 node.Kind == ClassKind.AbstractClass))
            {
                return targets;
            }
            for (int i = 0; i < ctx.Diagram.Relationships.Count; i++)
            {
                RelationshipDefinition rel = ctx.Diagram.Relationships[i];
                if (rel.SourceId != node.Id) continue;
                if (wantInterface && rel.Kind != RelationshipKind.Realization &&
                    rel.Kind != RelationshipKind.Inheritance) continue;
                if (!wantInterface && rel.Kind != RelationshipKind.Inheritance) continue;
                ClassDefinition target = ctx.FindClassById(rel.TargetId);
                if (target == null) continue;
                if (wantInterface == (target.Kind == ClassKind.Interface) &&
                    !targets.Contains(target))
                {
                    targets.Add(target);
                }
            }
            List<string> entries = SplitNames(node.BaseClass);
            if (wantInterface) entries.AddRange(SplitNames(node.Interfaces));
            for (int i = 0; i < entries.Count; i++)
            {
                string normalized = CSharpSyntax.NormalizeType(entries[i], false);
                if (normalized == null) continue;
                string root, qualifier, genericPart;
                RootAndQualifier(normalized, out root, out qualifier, out genericPart);
                ClassDefinition target = FindTypeClass(ctx, root,
                    SanitizeNamespaceText(node.Namespace),
                    qualifier.Length == 0 ? null : qualifier);
                if (target == null) continue;
                if (wantInterface == (target.Kind == ClassKind.Interface) &&
                    !targets.Contains(target))
                {
                    targets.Add(target);
                }
            }
            return targets;
        }

        private static bool CreatesCycle(Context ctx, ClassDefinition cls,
            ClassDefinition target, bool wantInterface)
        {
            HashSet<ClassDefinition> visited = new HashSet<ClassDefinition>();
            List<ClassDefinition> stack = new List<ClassDefinition>();
            stack.Add(target);
            while (stack.Count > 0)
            {
                ClassDefinition node = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                if (object.ReferenceEquals(node, cls)) return true;
                if (!visited.Add(node)) continue;
                List<ClassDefinition> next = RawEdgeTargets(ctx, node, wantInterface);
                for (int i = 0; i < next.Count; i++) stack.Add(next[i]);
            }
            return false;
        }

        // Known external interface names. An entry with one of these
        // names in base-class position is an interface implementation,
        // not a base class, and its members can be checked.
        private static bool IsKnownExternalInterfaceName(string root)
        {
            switch (root)
            {
                case "IDisposable":
                case "IAsyncDisposable":
                case "ICloneable":
                case "IFormattable":
                case "IComparable":
                case "IEquatable":
                case "IEnumerable":
                case "IEnumerator":
                case "IList":
                case "ICollection":
                case "IDictionary":
                case "IReadOnlyList":
                case "IReadOnlyCollection":
                case "IReadOnlyDictionary":
                case "ISet":
                case "IAsyncEnumerable":
                case "IComparer":
                case "IEqualityComparer":
                case "IProgress":
                case "IObservable":
                case "IObserver":
                    return true;
                default:
                    return false;
            }
        }

        // Known external types that cannot be a base class or an
        // implemented interface: static classes, sealed classes,
        // delegates and structs.
        private static bool IsKnownUninheritableName(Context ctx, string root,
            string qualifier)
        {
            switch (root)
            {
                // Static classes.
                case "Math":
                case "Convert":
                case "Environment":
                case "Console":
                case "GC":
                case "Mathf":
                case "Input":
                case "Screen":
                case "Application":
                case "Time":
                case "Debug":
                case "Physics":
                case "Physics2D":
                case "Gizmos":
                case "Cursor":
                case "SceneManager":
                case "NavMesh":
                // Sealed classes.
                case "StringBuilder":
                case "String":
                // Delegates.
                case "Action":
                case "Func":
                case "Predicate":
                case "Comparison":
                case "Converter":
                case "UnityAction":
                // Structs / value types.
                case "DateTime":
                case "DateTimeOffset":
                case "TimeSpan":
                case "Guid":
                case "CancellationToken":
                case "Boolean":
                case "Char":
                case "Byte":
                case "SByte":
                case "Int16":
                case "UInt16":
                case "Int32":
                case "UInt32":
                case "Int64":
                case "UInt64":
                case "Single":
                case "Double":
                case "Decimal":
                case "Void":
                case "IntPtr":
                case "UIntPtr":
                    return true;
                case "Random":
                    // UnityEngine.Random is static; System.Random is a
                    // normal (inheritable) class.
                    return ctx.UnityMode && qualifier != "System" &&
                        !(qualifier ?? "").StartsWith("System.");
            }
            return ExternalStructNames.Contains(root);
        }

        // Known external types that exist in a generic form, so a
        // type argument list is legitimate for them.
        private static bool IsGenericCapableKnownName(string root)
        {
            switch (root)
            {
                case "List":
                case "Dictionary":
                case "HashSet":
                case "Queue":
                case "Stack":
                case "LinkedList":
                case "SortedList":
                case "SortedDictionary":
                case "SortedSet":
                case "ISet":
                case "IEnumerable":
                case "IList":
                case "ICollection":
                case "IDictionary":
                case "IEnumerator":
                case "IReadOnlyList":
                case "IReadOnlyCollection":
                case "IReadOnlyDictionary":
                case "IEquatable":
                case "IComparable":
                case "IComparer":
                case "IEqualityComparer":
                case "Predicate":
                case "Converter":
                case "Comparison":
                case "Nullable":
                case "KeyValuePair":
                case "Span":
                case "ReadOnlySpan":
                case "Memory":
                case "ReadOnlyMemory":
                case "ArraySegment":
                case "Lazy":
                case "IAsyncEnumerable":
                case "Task":
                case "ValueTask":
                case "Action":
                case "Func":
                case "IProgress":
                case "IObservable":
                case "IObserver":
                case "UnityEvent":
                case "UnityAction":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsKnownExternalTypeName(string root)
        {
            if (root == "Object" || root == "Exception" ||
                root == "Attribute" || root == "EventArgs" ||
                root == "Random" || root == "Handles")
            {
                return true;
            }
            return KnownTypeUsings.ContainsKey(root) ||
                UnityTypeNames.Contains(root) ||
                UnitySpecialUsings.ContainsKey(root) ||
                DualCollectionNames.Contains(root) ||
                ExternalStructNames.Contains(root) ||
                IsKnownExternalInterfaceName(root);
        }

        // External names that are known classes/structs/static classes,
        // never interfaces. Used to keep e.g. "struct S : MonoBehaviour"
        // or an interface list containing "Object" from being emitted.
        private static bool IsKnownNonInterfaceName(string root)
        {
            switch (root)
            {
                case "MonoBehaviour":
                case "ScriptableObject":
                case "Component":
                case "Behaviour":
                case "Object":
                case "GameObject":
                case "Transform":
                case "Exception":
                case "Attribute":
                case "EventArgs":
                case "StringBuilder":
                case "Random":
                case "Math":
                case "Convert":
                case "Environment":
                case "Array":
                case "ValueType":
                case "Enum":
                case "Delegate":
                case "MulticastDelegate":
                case "String":
                case "Scene":
                case "Handles":
                    return true;
            }
            if (UnityTypeNames.Contains(root)) return true;
            if (UnitySpecialUsings.ContainsKey(root)) return true;
            if (KnownTypeUsings.ContainsKey(root))
            {
                // Interface entries in the known-type table.
                return root != "IDisposable" && root != "IComparable" &&
                       root != "IEquatable" && root != "IAsyncEnumerable" &&
                       root != "IReadOnlyList" &&
                       root != "IReadOnlyCollection" &&
                       root != "IReadOnlyDictionary" && root != "ISet";
            }
            return false;
        }

        private static bool HasAbstractMember(ClassDefinition cls)
        {
            if (cls.Kind != ClassKind.Class &&
                cls.Kind != ClassKind.AbstractClass) return false;
            for (int i = 0; i < cls.Methods.Count; i++)
            {
                if (cls.Methods[i].IsAbstract) return true;
            }
            for (int i = 0; i < cls.Properties.Count; i++)
            {
                if (cls.Properties[i].IsAbstract) return true;
            }
            return false;
        }

        // Silent effective-modifier checks for a known base class, so
        // checking it from a derived class does not duplicate the
        // warnings ResolveClassModifiers emits for the class itself.
        private static bool IsEffectivelySealed(ClassDefinition cls)
        {
            return cls.Kind == ClassKind.Class && cls.IsSealed &&
                !cls.IsStatic && !HasAbstractMember(cls);
        }

        private static bool IsEffectivelyStatic(ClassDefinition cls)
        {
            return cls.Kind == ClassKind.Class && cls.IsStatic &&
                !HasAbstractMember(cls);
        }

        // sealed/static only exist on plain classes. Contradictions are
        // resolved toward the compilable combination with a warning:
        // abstract wins over sealed/static, and static (which already
        // implies sealed) wins over sealed.
        private static void ResolveClassModifiers(Context ctx, ClassDefinition cls,
            out bool effectiveSealed, out bool effectiveStatic)
        {
            effectiveSealed = false;
            effectiveStatic = false;
            if (!cls.IsSealed && !cls.IsStatic) return;
            if (cls.Kind != ClassKind.Class &&
                cls.Kind != ClassKind.AbstractClass)
            {
                ctx.Warn("警告 [" + cls.Name + "] " + cls.Kind +
                    " にはsealed/staticを指定できないため無視しました。");
                return;
            }
            bool abstractClass = cls.Kind == ClassKind.AbstractClass ||
                HasAbstractMember(cls);
            if (abstractClass)
            {
                if (cls.IsSealed)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] abstractとsealedは併記できないためsealedを除去しました。");
                }
                if (cls.IsStatic)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] abstractとstaticは併記できないためstaticを除去しました。");
                }
                return;
            }
            effectiveStatic = cls.IsStatic;
            effectiveSealed = cls.IsSealed && !cls.IsStatic;
            if (cls.IsSealed && cls.IsStatic)
            {
                ctx.Warn("警告 [" + cls.Name +
                    "] sealedとstaticは併記できないためsealedを除去しました" +
                    "（staticクラスは暗黙にsealedです）。");
            }
        }

        private static bool IsProtectedAccess(string access)
        {
            return access == "protected" ||
                access == "protected internal" ||
                access == "private protected";
        }

        // protected members cannot be declared in a static class.
        private static string FixStaticClassAccess(string access)
        {
            if (access == "protected internal") return "internal";
            if (access == "protected" || access == "private protected")
                return "private";
            return access;
        }

        private static void WarnStaticClassMembers(Context ctx, ClassDefinition cls)
        {
            bool instanceMember = false;
            bool protectedMember = false;
            bool virtualMember = false;
            for (int i = 0; i < cls.Fields.Count; i++)
            {
                if (!cls.Fields[i].IsStatic && !cls.Fields[i].IsConst)
                    instanceMember = true;
                if (IsProtectedAccess((cls.Fields[i].Access ?? "").Trim()))
                    protectedMember = true;
            }
            for (int i = 0; i < cls.Properties.Count; i++)
            {
                if (!cls.Properties[i].IsStatic) instanceMember = true;
                if (IsProtectedAccess((cls.Properties[i].Access ?? "").Trim()))
                    protectedMember = true;
                if (cls.Properties[i].IsVirtual || cls.Properties[i].IsOverride)
                    virtualMember = true;
            }
            for (int i = 0; i < cls.Methods.Count; i++)
            {
                if (!cls.Methods[i].IsStatic) instanceMember = true;
                if (IsProtectedAccess((cls.Methods[i].Access ?? "").Trim()))
                    protectedMember = true;
                if (cls.Methods[i].IsVirtual || cls.Methods[i].IsOverride)
                    virtualMember = true;
            }
            if (instanceMember)
            {
                ctx.Warn("警告 [" + cls.Name +
                    "] staticクラスのメンバーはすべてstaticとして出力します。");
            }
            if (virtualMember)
            {
                ctx.Warn("警告 [" + cls.Name +
                    "] staticクラスではvirtual/overrideを指定できないため除去しました。");
            }
            if (protectedMember)
            {
                ctx.Warn("警告 [" + cls.Name +
                    "] staticクラスではprotectedメンバーを宣言できないため" +
                    "アクセス修飾子を修正しました。");
            }
        }

        private static void WarnSealedClassMembers(Context ctx, ClassDefinition cls)
        {
            for (int i = 0; i < cls.Properties.Count; i++)
            {
                if (cls.Properties[i].IsVirtual && !cls.Properties[i].IsOverride)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] sealedクラスではvirtualメンバーに意味がないため除去しました。");
                    return;
                }
            }
            for (int i = 0; i < cls.Methods.Count; i++)
            {
                if (cls.Methods[i].IsVirtual && !cls.Methods[i].IsOverride)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] sealedクラスではvirtualメンバーに意味がないため除去しました。");
                    return;
                }
            }
        }

        private static void WriteType(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, int level, List<string> lines)
        {
            // Resolve base class and interfaces. Entries are validated as
            // types; known diagram types are classified by their actual
            // kind, never by how their name looks.
            List<ResolvedBase> baseCandidates = new List<ResolvedBase>();
            List<ResolvedBase> interfaces = new List<ResolvedBase>();

            System.Action<ResolvedBase> addInterface = delegate (ResolvedBase resolved)
            {
                if (resolved == null) return;
                if (resolved.Known != null &&
                    resolved.Known.Kind != ClassKind.Interface)
                {
                    ctx.Warn("警告 [" + cls.Name + "] '" + resolved.Text +
                        "' はインターフェースではないため、インターフェース一覧には出力しません。");
                    return;
                }
                if (resolved.Known == null)
                {
                    string root, qualifier, genericPart;
                    RootAndQualifier(resolved.Text,
                        out root, out qualifier, out genericPart);
                    if (IsKnownNonInterfaceName(root))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] '" + resolved.Text +
                            "' はインターフェースではないため出力しません。");
                        return;
                    }
                }
                for (int i = 0; i < interfaces.Count; i++)
                {
                    if (interfaces[i].Text == resolved.Text) return;
                }
                interfaces.Add(resolved);
            };
            System.Action<ResolvedBase> addBase = delegate (ResolvedBase resolved)
            {
                if (resolved == null) return;
                if (resolved.Known != null &&
                    (resolved.Known.Kind == ClassKind.Enum ||
                     resolved.Known.Kind == ClassKind.Struct))
                {
                    ctx.Warn("警告 [" + cls.Name + "] " + resolved.Known.Kind +
                        " '" + resolved.Text + "' を基底クラスにすることはできないため出力しません。");
                    return;
                }
                if (resolved.Known != null &&
                    resolved.Known.Kind == ClassKind.Interface)
                {
                    addInterface(resolved);
                    return;
                }
                if (resolved.Known == null)
                {
                    string root, qualifier, genericPart;
                    RootAndQualifier(resolved.Text,
                        out root, out qualifier, out genericPart);
                    if (IsKnownExternalInterfaceName(root) &&
                        (qualifier.Length == 0 || qualifier == "System" ||
                         qualifier.StartsWith("System.")))
                    {
                        // "IDisposable" written in the base-class field
                        // is an interface implementation.
                        addInterface(resolved);
                        return;
                    }
                }
                for (int i = 0; i < baseCandidates.Count; i++)
                {
                    if (baseCandidates[i].Text == resolved.Text) return;
                }
                baseCandidates.Add(resolved);
            };

            for (int i = 0; i < ctx.Diagram.Relationships.Count; i++)
            {
                RelationshipDefinition rel = ctx.Diagram.Relationships[i];
                if (rel.SourceId != cls.Id) continue;
                if (rel.Kind != RelationshipKind.Inheritance &&
                    rel.Kind != RelationshipKind.Realization) continue;
                ClassDefinition target = ctx.FindClassById(rel.TargetId);
                if (target == null)
                {
                    ctx.Warn("警告 [" + cls.Name + "] 関係線の接続先が見つからないため出力しません。");
                    continue;
                }
                if (object.ReferenceEquals(target, cls))
                {
                    ctx.Warn("警告 [" + cls.Name + "] 自分自身への継承・実装関係は出力しません。");
                    continue;
                }
                ResolvedBase resolved = new ResolvedBase();
                resolved.Text = QualifiedGeneratedName(ctx, target);
                resolved.Known = target;
                if (rel.Kind == RelationshipKind.Realization)
                {
                    if (target.Kind != ClassKind.Interface)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] Realization関係の接続先 '" +
                            target.Name + "' はinterfaceではないため出力しません。");
                        continue;
                    }
                    addInterface(resolved);
                }
                else
                {
                    addBase(resolved);
                }
            }

            List<string> baseEntries = SplitNames(cls.BaseClass);
            for (int i = 0; i < baseEntries.Count; i++)
            {
                ResolvedBase resolved = ResolveBaseEntry(
                    ctx, file, cls, baseEntries[i], "継承元");
                if (i > 0 && resolved != null &&
                    (resolved.Known == null ||
                     resolved.Known.Kind == ClassKind.Interface))
                {
                    // "MyBase, IDisposable": entries after the first in
                    // the base-class field are interface implementations.
                    addInterface(resolved);
                }
                else
                {
                    addBase(resolved);
                }
            }
            List<string> interfaceEntries = SplitNames(cls.Interfaces);
            for (int i = 0; i < interfaceEntries.Count; i++)
            {
                addInterface(ResolveBaseEntry(
                    ctx, file, cls, interfaceEntries[i], "インターフェース"));
            }

            bool effectiveSealed;
            bool effectiveStatic;
            ResolveClassModifiers(ctx, cls,
                out effectiveSealed, out effectiveStatic);

            string baseClass = null;
            ClassDefinition baseKnown = null;
            bool unityBaseApplied = false;
            if (ctx.UnityMode && cls.UnityBase != UnityBaseKind.None)
            {
                if (effectiveStatic)
                {
                    ctx.Warn("警告 [" + cls.Name + "] staticクラスにはUnity基底クラス " +
                        cls.UnityBase + " を設定できないため無視しました。");
                }
                else if (cls.Kind == ClassKind.Class || cls.Kind == ClassKind.AbstractClass)
                {
                    baseClass = cls.UnityBase.ToString();
                    unityBaseApplied = true;
                    file.Usings.Add("UnityEngine");
                    for (int i = 0; i < baseCandidates.Count; i++)
                    {
                        string root, qualifier, genericPart;
                        RootAndQualifier(baseCandidates[i].Text,
                            out root, out qualifier, out genericPart);
                        if (root != baseClass)
                        {
                            ctx.Warn("警告 [" + cls.Name + "] Unity基底クラス " + baseClass +
                                " を優先し、継承元 '" + baseCandidates[i].Text +
                                "' は出力しません。中間基底クラスを使う場合はUnity設定を「なし」にしてください。");
                        }
                    }
                    baseCandidates.Clear();
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "] " + cls.Kind +
                        " にはUnity基底クラスを設定できないため無視しました。");
                }
            }

            if (cls.Kind == ClassKind.Interface)
            {
                for (int i = 0; i < baseCandidates.Count; i++)
                {
                    if (baseCandidates[i].Known != null)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] interfaceはクラス '" +
                            baseCandidates[i].Text + "' を継承できないため出力しません。");
                    }
                    else
                    {
                        // Unknown names in base position of an interface
                        // are interface inheritance by position.
                        addInterface(baseCandidates[i]);
                    }
                }
                baseCandidates.Clear();
            }
            else if (cls.Kind == ClassKind.Struct)
            {
                for (int i = 0; i < baseCandidates.Count; i++)
                {
                    if (baseCandidates[i].Known != null)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] structはクラス '" +
                            baseCandidates[i].Text + "' を継承できないため出力しません。");
                    }
                    else
                    {
                        // Unknown names in base position of a struct are
                        // interface implementations by position, matching
                        // how interface inheritance is treated.
                        addInterface(baseCandidates[i]);
                    }
                }
                baseCandidates.Clear();
            }
            else if (cls.Kind == ClassKind.Enum)
            {
                if (baseCandidates.Count > 0 || interfaces.Count > 0)
                {
                    ctx.Warn("警告 [" + cls.Name + "] enumには継承・インターフェース実装を" +
                        "設定できないため出力しません。");
                }
                baseCandidates.Clear();
                interfaces.Clear();
            }
            else if (effectiveStatic)
            {
                if (baseCandidates.Count > 0)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] staticクラスは基底クラスを継承できないため継承元を出力しません。");
                    baseCandidates.Clear();
                }
                if (interfaces.Count > 0)
                {
                    ctx.Warn("警告 [" + cls.Name +
                        "] staticクラスはインターフェースを実装できないため出力しません。");
                    interfaces.Clear();
                }
            }
            else if (baseClass == null)
            {
                bool hasKnownClassCandidate = false;
                for (int i = 0; i < baseCandidates.Count; i++)
                {
                    if (baseCandidates[i].Known != null)
                        hasKnownClassCandidate = true;
                }
                for (int i = 0; i < baseCandidates.Count; i++)
                {
                    ResolvedBase candidate = baseCandidates[i];
                    if (candidate.Known == null && hasKnownClassCandidate)
                    {
                        string root, qualifier, genericPart;
                        RootAndQualifier(candidate.Text,
                            out root, out qualifier, out genericPart);
                        if (!IsKnownNonInterfaceName(root))
                        {
                            // A known class is present, so an unknown
                            // name alongside it is an interface.
                            addInterface(candidate);
                            continue;
                        }
                    }
                    if (candidate.Known != null &&
                        IsEffectivelySealed(candidate.Known))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] 継承元 '" + candidate.Text +
                            "' はsealedクラスのため継承できず、出力しません。");
                        continue;
                    }
                    if (candidate.Known != null &&
                        IsEffectivelyStatic(candidate.Known))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] 継承元 '" + candidate.Text +
                            "' はstaticクラスのため継承できず、出力しません。");
                        continue;
                    }
                    if (candidate.Known != null &&
                        CreatesCycle(ctx, cls, candidate.Known, false))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] 継承元 '" + candidate.Text +
                            "' は継承サイクルになるため出力しません。");
                        continue;
                    }
                    if (baseClass == null)
                    {
                        baseClass = candidate.Text;
                        baseKnown = candidate.Known;
                    }
                    else
                    {
                        ctx.Warn("警告 [" + cls.Name + "] C#は単一継承のみのため、基底クラス '" +
                            candidate.Text + "' は出力しません（先頭の '" + baseClass + "' を採用）。");
                    }
                }
            }

            // A MonoBehaviour/ScriptableObject written in the base-class
            // field also counts as actually applied.
            UnityBaseKind effectiveUnityBase = unityBaseApplied
                ? cls.UnityBase
                : UnityBaseKind.None;
            if (!unityBaseApplied && ctx.UnityMode && baseClass != null &&
                (cls.Kind == ClassKind.Class || cls.Kind == ClassKind.AbstractClass))
            {
                string baseRoot, baseQualifier, baseGeneric;
                RootAndQualifier(baseClass,
                    out baseRoot, out baseQualifier, out baseGeneric);
                if (baseRoot == "MonoBehaviour")
                    effectiveUnityBase = UnityBaseKind.MonoBehaviour;
                else if (baseRoot == "ScriptableObject")
                    effectiveUnityBase = UnityBaseKind.ScriptableObject;
                unityBaseApplied = effectiveUnityBase != UnityBaseKind.None;
            }

            // Interface inheritance cycles.
            for (int i = interfaces.Count - 1; i >= 0; i--)
            {
                if (interfaces[i].Known != null &&
                    CreatesCycle(ctx, cls, interfaces[i].Known, true))
                {
                    ctx.Warn("警告 [" + cls.Name + "] インターフェース '" +
                        interfaces[i].Text + "' は継承サイクルになるため出力しません。");
                    interfaces.RemoveAt(i);
                }
            }

            if (baseClass != null) CollectUsings(ctx, file, baseClass);
            for (int i = 0; i < interfaces.Count; i++)
                CollectUsings(ctx, file, interfaces[i].Text);

            // Class attributes (Unity mode only).
            if (ctx.UnityMode)
            {
                WriteClassAttributes(ctx, file, cls, generatedName, level, lines,
                    effectiveUnityBase, unityBaseApplied);
            }

            string access = ValidAccess(ctx, cls.Access, "public", cls.Name, cls.Name);
            if (access != "public" && access != "internal")
            {
                ctx.Warn("警告 [" + cls.Name + "] トップレベル型のアクセス修飾子はpublic/internalのみ" +
                    "使用できるため '" + access + "' を internal に修正しました。");
                access = "internal";
            }

            bool hasAbstractMember = false;
            if (cls.Kind == ClassKind.Class || cls.Kind == ClassKind.AbstractClass)
            {
                for (int i = 0; i < cls.Methods.Count; i++)
                {
                    if (cls.Methods[i].IsAbstract) hasAbstractMember = true;
                }
                for (int i = 0; i < cls.Properties.Count; i++)
                {
                    if (cls.Properties[i].IsAbstract) hasAbstractMember = true;
                }
            }

            string kindKeyword;
            switch (cls.Kind)
            {
                case ClassKind.AbstractClass: kindKeyword = "abstract class"; break;
                case ClassKind.Interface: kindKeyword = "interface"; break;
                case ClassKind.Enum: kindKeyword = "enum"; break;
                case ClassKind.Struct: kindKeyword = "struct"; break;
                default:
                    if (hasAbstractMember)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] abstractメンバーを持つため、" +
                            "クラスにabstract修飾子を追加しました。");
                        kindKeyword = "abstract class";
                    }
                    else if (effectiveStatic)
                    {
                        kindKeyword = "static class";
                    }
                    else if (effectiveSealed)
                    {
                        kindKeyword = "sealed class";
                    }
                    else
                    {
                        kindKeyword = "class";
                    }
                    break;
            }
            bool effectiveAbstract = cls.Kind == ClassKind.AbstractClass ||
                (cls.Kind == ClassKind.Class && hasAbstractMember);
            if (effectiveStatic) WarnStaticClassMembers(ctx, cls);
            if (effectiveSealed) WarnSealedClassMembers(ctx, cls);
            WarnMissingImplementations(ctx, cls, baseKnown, interfaces, effectiveAbstract);

            List<string> baseList = new List<string>();
            if (baseClass != null) baseList.Add(baseClass);
            for (int i = 0; i < interfaces.Count; i++) baseList.Add(interfaces[i].Text);

            WriteXmlDoc(ctx, lines, level, generatedName);
            string header = access + " " + kindKeyword + " " + generatedName;
            if (baseList.Count > 0) header += " : " + string.Join(", ", baseList.ToArray());
            OpenBlock(ctx, lines, level, header);

            if (cls.Kind == ClassKind.Enum)
            {
                WriteEnumValues(ctx, cls, level + 1, lines);
                if (cls.Fields.Count > 0 || cls.Properties.Count > 0 || cls.Methods.Count > 0)
                {
                    ctx.Warn("警告 [" + cls.Name + "] enum内のフィールド/プロパティ/メソッドは" +
                        "出力できません。列挙値として設定してください。");
                }
            }
            else
            {
                WriteMembers(ctx, file, cls, generatedName, effectiveUnityBase,
                    unityBaseApplied, baseClass != null,
                    effectiveSealed, effectiveStatic, level + 1, lines);
            }

            AddLine(ctx, lines, level, "}");
        }

        // Canonical type key for signature comparison: aliases and
        // framework qualifications are normalized (String == string,
        // System.Object == object) and ref/out/in/ref readonly are
        // kept distinct, as interface/abstract implementation matching
        // requires the exact modifier.
        private static string SilentTypeKey(Context ctx, string type, bool allowVoid)
        {
            string value = (type ?? "").Trim();
            string modifier;
            string rest;
            TryStripModifier(value, out modifier, out rest);
            string normalized = CSharpSyntax.NormalizeType(rest, allowVoid);
            if (normalized == null) normalized = allowVoid ? "void" : "object";
            normalized = MapTypeReferences(ctx, normalized, false);
            normalized = NormalizeSilentType(normalized);
            normalized = normalized.Replace(" ", "");
            if (modifier == "params" || modifier.Length == 0)
                return normalized;
            return modifier + " " + normalized;
        }

        private static string NormalizeSilentType(string type)
        {
            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < type.Length)
            {
                char c = type[i];
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    int start = i;
                    List<string> segments = new List<string>();
                    List<string> separators = new List<string>();
                    while (true)
                    {
                        if (i < type.Length && type[i] == '@') i++;
                        int segStart = i;
                        while (i < type.Length &&
                               (char.IsLetterOrDigit(type[i]) || type[i] == '_'))
                            i++;
                        if (i == segStart) break;
                        segments.Add(type.Substring(segStart, i - segStart));
                        int save = i;
                        while (i < type.Length &&
                               (type[i] == ' ' || type[i] == '\t')) i++;
                        string separator = null;
                        if (i + 1 < type.Length && type[i] == ':' &&
                            type[i + 1] == ':')
                        {
                            separator = "::";
                            i += 2;
                        }
                        else if (i < type.Length && type[i] == '.')
                        {
                            separator = ".";
                            i++;
                        }
                        if (separator == null)
                        {
                            i = save;
                            break;
                        }
                        while (i < type.Length &&
                               (type[i] == ' ' || type[i] == '\t')) i++;
                        if (i >= type.Length ||
                            !(char.IsLetter(type[i]) || type[i] == '_' ||
                              type[i] == '@'))
                        {
                            i = save;
                            break;
                        }
                        separators.Add(separator);
                    }
                    if (segments.Count == 0)
                    {
                        sb.Append(c);
                        i = start + 1;
                        continue;
                    }
                    List<string> effective = new List<string>(segments);
                    if (effective.Count > 1 && effective[0] == "global" &&
                        separators[0] == "::")
                    {
                        effective.RemoveAt(0);
                    }
                    string root = effective[effective.Count - 1];
                    string alias = TypeAliasName(root);
                    bool systemQualified = effective.Count == 1 ||
                        (effective.Count == 2 && effective[0] == "System");
                    if (alias != null && systemQualified)
                    {
                        sb.Append(alias);
                    }
                    else if (effective.Count == 1 && root == "Object")
                    {
                        sb.Append("object");
                    }
                    else
                    {
                        sb.Append(string.Join(".", effective.ToArray()));
                    }
                }
                else
                {
                    sb.Append(c);
                    i++;
                }
            }
            return sb.ToString();
        }

        private static string TypeAliasName(string root)
        {
            switch (root)
            {
                case "String": return "string";
                case "Boolean": return "bool";
                case "Char": return "char";
                case "Byte": return "byte";
                case "SByte": return "sbyte";
                case "Int16": return "short";
                case "UInt16": return "ushort";
                case "Int32": return "int";
                case "UInt32": return "uint";
                case "Int64": return "long";
                case "UInt64": return "ulong";
                case "Single": return "float";
                case "Double": return "double";
                case "Decimal": return "decimal";
                case "Object": return "object";
                case "Void": return "void";
                default: return null;
            }
        }

        private static string GeneratedMemberPlainName(Context ctx,
            ClassDefinition cls, string rawName, string namingKey, string fallback)
        {
            string name = CSharpSyntax.SanitizeIdentifier(rawName, fallback);
            name = ApplyNaming(ctx, namingKey, name, cls.Name, rawName);
            return CSharpSyntax.StripAt(name);
        }

        private static string MethodSignatureKey(Context ctx,
            ClassDefinition cls, MethodDefinition method)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(GeneratedMemberPlainName(
                ctx, cls, method.Name, "naming.method", "Method"));
            sb.Append('(');
            for (int i = 0; i < method.Parameters.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(SilentTypeKey(ctx, method.Parameters[i].Type, false));
            }
            sb.Append(')');
            return sb.ToString();
        }

        private static bool IsCoroutineApplied(Context ctx,
            ClassDefinition cls, MethodDefinition method)
        {
            if (!ctx.UnityMode || !method.IsCoroutine) return false;
            if (cls.Kind != ClassKind.Class &&
                cls.Kind != ClassKind.AbstractClass) return false;
            if (cls.UnityBase != UnityBaseKind.None) return true;
            List<string> entries = SplitNames(cls.BaseClass);
            for (int i = 0; i < entries.Count; i++)
            {
                string normalized = CSharpSyntax.NormalizeType(entries[i], false);
                if (normalized == null) continue;
                string root, qualifier, genericPart;
                RootAndQualifier(normalized,
                    out root, out qualifier, out genericPart);
                if (root == "MonoBehaviour" || root == "ScriptableObject")
                    return true;
            }
            return false;
        }

        private static string MethodReturnKey(Context ctx,
            ClassDefinition cls, MethodDefinition method)
        {
            if (IsCoroutineApplied(ctx, cls, method)) return "IEnumerator";
            return SilentTypeKey(ctx, method.ReturnType, true);
        }

        private static List<ClassDefinition> ClassChain(Context ctx,
            ClassDefinition cls, ClassDefinition baseKnown)
        {
            List<ClassDefinition> chain = new List<ClassDefinition>();
            HashSet<ClassDefinition> visited = new HashSet<ClassDefinition>();
            ClassDefinition node = cls;
            ClassDefinition next = baseKnown;
            while (node != null && visited.Add(node))
            {
                chain.Add(node);
                if (next == null)
                {
                    List<ClassDefinition> targets = RawEdgeTargets(ctx, node, false);
                    next = targets.Count > 0 ? targets[0] : null;
                }
                node = next;
                next = null;
            }
            return chain;
        }

        private sealed class RequiredMember
        {
            public string Name;
            public string ReturnType;
            public string[] ParamTypes;
            public bool IsProperty;
            public string PropertyType;
            public bool NeedSetter;
        }

        private static RequiredMember RequiredMethod(string name,
            string returnType, params string[] paramTypes)
        {
            RequiredMember member = new RequiredMember();
            member.Name = name;
            member.ReturnType = returnType;
            member.ParamTypes = paramTypes;
            return member;
        }

        private static RequiredMember RequiredProperty(string name,
            string propertyType, bool needSetter)
        {
            RequiredMember member = new RequiredMember();
            member.Name = name;
            member.IsProperty = true;
            member.PropertyType = propertyType;
            member.NeedSetter = needSetter;
            return member;
        }

        // Members of well-known framework interfaces, so an external
        // interface in the base/interface field (IDisposable etc.)
        // also gets a missing-implementation warning. Indexers cannot
        // be modelled in the diagram and are not checked.
        private static List<RequiredMember> ExternalInterfaceMembers(
            string root, List<string> args)
        {
            List<RequiredMember> members = new List<RequiredMember>();
            string t = args.Count > 0 ? args[0] : "T";
            switch (root)
            {
                case "IDisposable":
                    members.Add(RequiredMethod("Dispose", "void"));
                    break;
                case "IAsyncDisposable":
                    members.Add(RequiredMethod("DisposeAsync", "ValueTask"));
                    break;
                case "ICloneable":
                    members.Add(RequiredMethod("Clone", "object"));
                    break;
                case "IFormattable":
                    members.Add(RequiredMethod("ToString", "string",
                        "string", "IFormatProvider"));
                    break;
                case "IComparable":
                    members.Add(RequiredMethod("CompareTo", "int",
                        args.Count > 0 ? t : "object"));
                    break;
                case "IEquatable":
                    if (args.Count > 0)
                        members.Add(RequiredMethod("Equals", "bool", t));
                    break;
                case "IEnumerable":
                    if (args.Count > 0)
                    {
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator<" + t + ">"));
                    }
                    members.Add(RequiredMethod("GetEnumerator",
                        "IEnumerator"));
                    break;
                case "IEnumerator":
                    members.Add(RequiredProperty("Current",
                        args.Count > 0 ? t : "object", false));
                    members.Add(RequiredMethod("MoveNext", "bool"));
                    members.Add(RequiredMethod("Reset", "void"));
                    if (args.Count > 0)
                        members.Add(RequiredMethod("Dispose", "void"));
                    break;
                case "IReadOnlyCollection":
                case "IReadOnlyList":
                    members.Add(RequiredProperty("Count", "int", false));
                    if (args.Count > 0)
                    {
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator<" + t + ">"));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator"));
                    }
                    break;
                case "ICollection":
                    if (args.Count > 0)
                    {
                        members.Add(RequiredProperty("Count", "int", false));
                        members.Add(RequiredProperty("IsReadOnly", "bool",
                            false));
                        members.Add(RequiredMethod("Add", "void", t));
                        members.Add(RequiredMethod("Clear", "void"));
                        members.Add(RequiredMethod("Contains", "bool", t));
                        members.Add(RequiredMethod("CopyTo", "void",
                            t + "[]", "int"));
                        members.Add(RequiredMethod("Remove", "bool", t));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator<" + t + ">"));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator"));
                    }
                    else
                    {
                        members.Add(RequiredProperty("Count", "int", false));
                        members.Add(RequiredProperty("IsSynchronized",
                            "bool", false));
                        members.Add(RequiredProperty("SyncRoot", "object",
                            false));
                        members.Add(RequiredMethod("CopyTo", "void",
                            "Array", "int"));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator"));
                    }
                    break;
                case "IList":
                    if (args.Count > 0)
                    {
                        members.AddRange(ExternalInterfaceMembers(
                            "ICollection", args));
                        members.Add(RequiredMethod("IndexOf", "int", t));
                        members.Add(RequiredMethod("Insert", "void",
                            "int", t));
                        members.Add(RequiredMethod("RemoveAt", "void",
                            "int"));
                    }
                    break;
                case "ISet":
                    if (args.Count > 0)
                    {
                        members.AddRange(ExternalInterfaceMembers(
                            "ICollection", args));
                        string[] setMethods = new string[]
                        {
                            "ExceptWith", "IntersectWith",
                            "SymmetricExceptWith", "UnionWith"
                        };
                        for (int i = 0; i < setMethods.Length; i++)
                        {
                            members.Add(RequiredMethod(setMethods[i],
                                "void", "IEnumerable<" + t + ">"));
                        }
                        string[] setPredicates = new string[]
                        {
                            "IsProperSubsetOf", "IsProperSupersetOf",
                            "IsSubsetOf", "IsSupersetOf", "Overlaps",
                            "SetEquals"
                        };
                        for (int i = 0; i < setPredicates.Length; i++)
                        {
                            members.Add(RequiredMethod(setPredicates[i],
                                "bool", "IEnumerable<" + t + ">"));
                        }
                    }
                    break;
                case "IDictionary":
                case "IReadOnlyDictionary":
                    if (args.Count >= 2)
                    {
                        string k = args[0];
                        string v = args[1];
                        members.Add(RequiredProperty("Count", "int", false));
                        members.Add(RequiredProperty("Keys",
                            root == "IDictionary"
                                ? "ICollection<" + k + ">"
                                : "IEnumerable<" + k + ">", false));
                        members.Add(RequiredProperty("Values",
                            root == "IDictionary"
                                ? "ICollection<" + v + ">"
                                : "IEnumerable<" + v + ">", false));
                        members.Add(RequiredMethod("ContainsKey", "bool",
                            k));
                        members.Add(RequiredMethod("TryGetValue", "bool",
                            k, "out " + v));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator<KeyValuePair<" + k + ", " +
                            v + ">>"));
                        members.Add(RequiredMethod("GetEnumerator",
                            "IEnumerator"));
                        if (root == "IDictionary")
                        {
                            members.Add(RequiredProperty("IsReadOnly",
                                "bool", false));
                            members.Add(RequiredMethod("Add", "void",
                                k, v));
                            members.Add(RequiredMethod("Remove", "bool",
                                k));
                            members.Add(RequiredMethod("Clear", "void"));
                        }
                    }
                    break;
                case "IAsyncEnumerable":
                    if (args.Count > 0)
                    {
                        members.Add(RequiredMethod(
                            "GetAsyncEnumerator",
                            "IAsyncEnumerator<" + t + ">",
                            "CancellationToken"));
                    }
                    break;
            }
            return members;
        }

        private static void WarnMissingExternalInterfaceMembers(
            Context ctx, ClassDefinition cls,
            List<ClassDefinition> chain, List<ResolvedBase> interfaces)
        {
            // A static class emits no interface list, so there is no
            // implementation obligation to warn about.
            if (IsEffectivelyStatic(cls)) return;
            // Collect external interface entries from this class and
            // its ancestors (an abstract base may declare IDisposable
            // and defer it to this concrete class).
            Dictionary<string, string> entries =
                new Dictionary<string, string>();
            for (int i = 0; i < interfaces.Count; i++)
            {
                if (interfaces[i].Known == null)
                    entries[interfaces[i].Text] = interfaces[i].Text;
            }
            for (int i = 0; i < chain.Count; i++)
            {
                List<string> texts = SplitNames(chain[i].BaseClass);
                texts.AddRange(SplitNames(chain[i].Interfaces));
                for (int j = 0; j < texts.Count; j++)
                {
                    string normalized = CSharpSyntax.NormalizeType(
                        texts[j], false);
                    if (normalized == null) continue;
                    string root, qualifier, genericPart;
                    RootAndQualifier(normalized,
                        out root, out qualifier, out genericPart);
                    if (!IsKnownExternalInterfaceName(root)) continue;
                    if (qualifier.Length > 0 && qualifier != "System" &&
                        !qualifier.StartsWith("System."))
                    {
                        continue;
                    }
                    if (FindTypeClass(ctx, root,
                            SanitizeNamespaceText(chain[i].Namespace),
                            qualifier.Length == 0 ? null : qualifier) != null)
                    {
                        continue;
                    }
                    entries[root + genericPart] = normalized;
                }
            }

            foreach (KeyValuePair<string, string> entry in entries)
            {
                string root, qualifier, genericPart;
                RootAndQualifier(entry.Value,
                    out root, out qualifier, out genericPart);
                if (!IsKnownExternalInterfaceName(root)) continue;
                List<string> args = new List<string>();
                if (genericPart.Length >= 2)
                {
                    args = SplitNames(genericPart.Substring(
                        1, genericPart.Length - 2));
                }
                List<RequiredMember> required =
                    ExternalInterfaceMembers(root, args);
                for (int r = 0; r < required.Count; r++)
                {
                    RequiredMember member = required[r];
                    bool found = false;
                    for (int k = 0; k < chain.Count && !found; k++)
                    {
                        if (member.IsProperty)
                        {
                            for (int m = 0;
                                 m < chain[k].Properties.Count; m++)
                            {
                                PropertyDefinition candidate =
                                    chain[k].Properties[m];
                                if (candidate.IsStatic ||
                                    candidate.IsAbstract) continue;
                                if (DiagramSerializer.NormalizeAccess(
                                        candidate.Access, "public") !=
                                    "public")
                                {
                                    continue;
                                }
                                if (GeneratedMemberPlainName(ctx,
                                        chain[k], candidate.Name,
                                        "naming.property", "Property") !=
                                    member.Name)
                                {
                                    continue;
                                }
                                if (SilentTypeKey(ctx, candidate.Type,
                                        false) !=
                                    SilentTypeKey(ctx,
                                        member.PropertyType, false))
                                {
                                    continue;
                                }
                                if (!candidate.HasGetter) continue;
                                if (member.NeedSetter &&
                                    (candidate.Setter ?? "").Trim()
                                        .ToLowerInvariant() != "set")
                                {
                                    continue;
                                }
                                found = true;
                                break;
                            }
                        }
                        else
                        {
                            StringBuilder signature = new StringBuilder();
                            signature.Append(member.Name).Append('(');
                            for (int p = 0;
                                 p < member.ParamTypes.Length; p++)
                            {
                                if (p > 0) signature.Append(',');
                                signature.Append(SilentTypeKey(ctx,
                                    member.ParamTypes[p], false));
                            }
                            signature.Append(')');
                            string requiredReturn = SilentTypeKey(ctx,
                                member.ReturnType, true);
                            for (int m = 0;
                                 m < chain[k].Methods.Count; m++)
                            {
                                MethodDefinition candidate =
                                    chain[k].Methods[m];
                                if (candidate.IsStatic ||
                                    candidate.IsAbstract) continue;
                                if (DiagramSerializer.NormalizeAccess(
                                        candidate.Access, "public") !=
                                    "public")
                                {
                                    continue;
                                }
                                if (MethodSignatureKey(ctx, chain[k],
                                        candidate) != signature.ToString())
                                {
                                    continue;
                                }
                                if (MethodReturnKey(ctx, chain[k],
                                        candidate) != requiredReturn)
                                {
                                    continue;
                                }
                                found = true;
                                break;
                            }
                        }
                    }
                    if (!found)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] インターフェース " +
                            entry.Value + " のメンバー '" + member.Name +
                            "' が実装されていません（スタブは生成しません）。");
                    }
                }
            }
        }

        private static void WarnMissingImplementations(Context ctx,
            ClassDefinition cls, ClassDefinition baseKnown,
            List<ResolvedBase> interfaces, bool effectiveAbstract)
        {
            if (cls.Kind == ClassKind.Interface || cls.Kind == ClassKind.Enum) return;
            // An abstract class may defer interface implementation to
            // derived classes, so missing members are not an error here.
            if (effectiveAbstract) return;
            List<ClassDefinition> chain = ClassChain(ctx, cls, baseKnown);

            // Interface members (including inherited interfaces).
            List<ClassDefinition> interfaceClosure = new List<ClassDefinition>();
            HashSet<ClassDefinition> visitedInterfaces = new HashSet<ClassDefinition>();
            List<ClassDefinition> stack = new List<ClassDefinition>();
            for (int i = 0; i < interfaces.Count; i++)
            {
                if (interfaces[i].Known != null) stack.Add(interfaces[i].Known);
            }
            // Interfaces inherited through an abstract base class are
            // still this class's obligation: abstract A : IFoo, then
            // concrete B : A must implement IFoo.
            for (int i = 0; i < chain.Count; i++)
            {
                List<ClassDefinition> inherited =
                    RawEdgeTargets(ctx, chain[i], true);
                for (int j = 0; j < inherited.Count; j++)
                    stack.Add(inherited[j]);
            }
            while (stack.Count > 0)
            {
                ClassDefinition node = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                if (!visitedInterfaces.Add(node)) continue;
                interfaceClosure.Add(node);
                List<ClassDefinition> parents = RawEdgeTargets(ctx, node, true);
                for (int i = 0; i < parents.Count; i++) stack.Add(parents[i]);
            }
            for (int i = 0; i < interfaceClosure.Count; i++)
            {
                ClassDefinition iface = interfaceClosure[i];
                for (int j = 0; j < iface.Properties.Count; j++)
                {
                    PropertyDefinition required = iface.Properties[j];
                    string requiredName = GeneratedMemberPlainName(ctx, iface,
                        required.Name, "naming.property", "Property");
                    string requiredType = SilentTypeKey(ctx, required.Type, false);
                    bool needGetter = required.HasGetter;
                    bool needSetter = !string.IsNullOrEmpty(
                        (required.Setter ?? "").Trim());
                    bool found = false;
                    for (int k = 0; k < chain.Count && !found; k++)
                    {
                        for (int m = 0; m < chain[k].Properties.Count; m++)
                        {
                            PropertyDefinition candidate = chain[k].Properties[m];
                            if (candidate.IsStatic || candidate.IsAbstract) continue;
                            if (DiagramSerializer.NormalizeAccess(
                                    candidate.Access, "public") != "public")
                                continue;
                            if (GeneratedMemberPlainName(ctx, chain[k], candidate.Name,
                                    "naming.property", "Property") != requiredName) continue;
                            if (SilentTypeKey(ctx, candidate.Type, false) != requiredType)
                                continue;
                            if (needGetter && !candidate.HasGetter) continue;
                            if (needSetter &&
                                (candidate.Setter ?? "").Trim().ToLowerInvariant() != "set")
                                continue;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] インターフェース " +
                            ctx.GeneratedNameOf(iface) + " のプロパティ '" + requiredName +
                            "' が実装されていません（スタブは生成しません）。");
                    }
                }
                for (int j = 0; j < iface.Methods.Count; j++)
                {
                    MethodDefinition required = iface.Methods[j];
                    string requiredSignature = MethodSignatureKey(ctx, iface, required);
                    string requiredReturn = MethodReturnKey(ctx, iface, required);
                    bool found = false;
                    for (int k = 0; k < chain.Count && !found; k++)
                    {
                        for (int m = 0; m < chain[k].Methods.Count; m++)
                        {
                            MethodDefinition candidate = chain[k].Methods[m];
                            if (candidate.IsStatic || candidate.IsAbstract) continue;
                            if (DiagramSerializer.NormalizeAccess(
                                    candidate.Access, "public") != "public")
                                continue;
                            if (MethodSignatureKey(ctx, chain[k], candidate) !=
                                requiredSignature) continue;
                            if (MethodReturnKey(ctx, chain[k], candidate) != requiredReturn) continue;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] インターフェース " +
                            ctx.GeneratedNameOf(iface) + " のメソッド '" + requiredSignature +
                            "' が実装されていません（スタブは生成しません）。");
                    }
                }
            }

            WarnMissingExternalInterfaceMembers(ctx, cls, chain, interfaces);

            // Abstract members of known base classes.
            if (effectiveAbstract || cls.Kind != ClassKind.Class) return;
            for (int i = 1; i < chain.Count; i++)
            {
                ClassDefinition ancestor = chain[i];
                for (int j = 0; j < ancestor.Properties.Count; j++)
                {
                    PropertyDefinition required = ancestor.Properties[j];
                    if (!required.IsAbstract) continue;
                    string requiredName = GeneratedMemberPlainName(ctx, ancestor,
                        required.Name, "naming.property", "Property");
                    string requiredType = SilentTypeKey(ctx, required.Type, false);
                    string requiredAccess = DiagramSerializer.NormalizeAccess(
                        required.Access, "public");
                    if (requiredAccess == "private") requiredAccess = "protected";
                    bool found = false;
                    for (int k = 0; k < i && !found; k++)
                    {
                        for (int m = 0; m < chain[k].Properties.Count; m++)
                        {
                            PropertyDefinition candidate = chain[k].Properties[m];
                            if (!candidate.IsOverride || candidate.IsStatic ||
                                candidate.IsAbstract) continue;
                            if (GeneratedMemberPlainName(ctx, chain[k], candidate.Name,
                                    "naming.property", "Property") != requiredName)
                                continue;
                            if (SilentTypeKey(ctx, candidate.Type, false) !=
                                requiredType) continue;
                            string candidateAccess =
                                DiagramSerializer.NormalizeAccess(
                                    candidate.Access, "public");
                            if (candidateAccess == "private")
                                candidateAccess = "protected";
                            if (!AccessCompatibleForOverride(requiredAccess,
                                    candidateAccess)) continue;
                            if (required.HasGetter && !candidate.HasGetter) continue;
                            if (!string.IsNullOrEmpty((required.Setter ?? "").Trim()) &&
                                string.IsNullOrEmpty((candidate.Setter ?? "").Trim()))
                                continue;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] 抽象プロパティ '" + requiredName +
                            "'（" + ctx.GeneratedNameOf(ancestor) +
                            "）が実装されていません（スタブは生成しません）。");
                    }
                }
                for (int j = 0; j < ancestor.Methods.Count; j++)
                {
                    MethodDefinition required = ancestor.Methods[j];
                    if (!required.IsAbstract) continue;
                    string requiredSignature = MethodSignatureKey(ctx, ancestor, required);
                    string requiredReturn = MethodReturnKey(ctx, ancestor, required);
                    string requiredAccess = DiagramSerializer.NormalizeAccess(
                        required.Access, "public");
                    if (requiredAccess == "private") requiredAccess = "protected";
                    bool found = false;
                    for (int k = 0; k < i && !found; k++)
                    {
                        for (int m = 0; m < chain[k].Methods.Count; m++)
                        {
                            MethodDefinition candidate = chain[k].Methods[m];
                            if (!candidate.IsOverride || candidate.IsStatic ||
                                candidate.IsAbstract) continue;
                            if (MethodSignatureKey(ctx, chain[k], candidate) !=
                                requiredSignature) continue;
                            if (MethodReturnKey(ctx, chain[k], candidate) != requiredReturn)
                                continue;
                            string candidateAccess =
                                DiagramSerializer.NormalizeAccess(
                                    candidate.Access, "public");
                            if (candidateAccess == "private")
                                candidateAccess = "protected";
                            if (!AccessCompatibleForOverride(requiredAccess,
                                    candidateAccess)) continue;
                            found = true;
                            break;
                        }
                    }
                    if (!found)
                    {
                        ctx.Warn("警告 [" + cls.Name + "] 抽象メソッド '" +
                            requiredSignature + "'（" + ctx.GeneratedNameOf(ancestor) +
                            "）が実装されていません（スタブは生成しません）。");
                    }
                }
            }
        }

        // An override must keep the base member's accessibility, except
        // that "protected internal" may become "internal" or "protected".
        private static bool AccessCompatibleForOverride(string required,
            string candidate)
        {
            if (required == candidate) return true;
            if (required == "protected internal")
                return candidate == "internal" || candidate == "protected";
            return false;
        }

        private static void WriteClassAttributes(Context ctx, FileContext file,
            ClassDefinition cls, string generatedName, int level,
            List<string> lines, UnityBaseKind effectiveUnityBase,
            bool unityBaseApplied)
        {
            bool isMono = effectiveUnityBase == UnityBaseKind.MonoBehaviour && unityBaseApplied;
            bool isScriptable = effectiveUnityBase == UnityBaseKind.ScriptableObject && unityBaseApplied;

            if (!string.IsNullOrEmpty(cls.RequireComponent) && cls.RequireComponent.Trim().Length > 0)
            {
                if (isMono)
                {
                    string type = ValidType(ctx, file, cls.RequireComponent.Trim(), false,
                        "Component", cls.Name, "RequireComponent");
                    if (!IsSimpleBaseType(type))
                    {
                        ctx.Warn("警告 [" + cls.Name + "] RequireComponentの型 '" +
                            cls.RequireComponent + "' は不正なため Component に修正しました。");
                        type = "Component";
                    }
                    file.Usings.Add("UnityEngine");
                    AddLine(ctx, lines, level, "[RequireComponent(typeof(" + type + "))]");
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "] RequireComponentはMonoBehaviourでのみ" +
                        "使用できるため出力しません。");
                }
            }
            if (cls.DisallowMultipleComponent)
            {
                if (isMono)
                {
                    file.Usings.Add("UnityEngine");
                    AddLine(ctx, lines, level, "[DisallowMultipleComponent]");
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "] DisallowMultipleComponentはMonoBehaviourでのみ" +
                        "使用できるため出力しません。");
                }
            }
            if (!string.IsNullOrEmpty(cls.AddComponentMenu) &&
                cls.AddComponentMenu.Trim().Length > 0)
            {
                if (isMono)
                {
                    file.Usings.Add("UnityEngine");
                    AddLine(ctx, lines, level,
                        "[AddComponentMenu(\"" +
                        EscapeString(cls.AddComponentMenu.Trim()) + "\")]");
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "] AddComponentMenuはMonoBehaviourでのみ" +
                        "使用できるため出力しません。");
                }
            }
            if (cls.CreateAssetMenu)
            {
                if (isScriptable)
                {
                    file.Usings.Add("UnityEngine");
                    string menuName = string.IsNullOrEmpty(cls.CreateAssetMenuName)
                        ? "ScriptableObjects/" + CSharpSyntax.StripAt(generatedName)
                        : cls.CreateAssetMenuName;
                    string fileName = string.IsNullOrEmpty(cls.CreateAssetMenuFileName)
                        ? CSharpSyntax.StripAt(generatedName)
                        : cls.CreateAssetMenuFileName;
                    AddLine(ctx, lines, level,
                        "[CreateAssetMenu(fileName = \"" + EscapeString(fileName) +
                        "\", menuName = \"" + EscapeString(menuName) + "\")]");
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "] CreateAssetMenuはScriptableObjectでのみ" +
                        "使用できるため出力しません。");
                }
            }
        }

        private static string EscapeString(string value)
        {
            if (value == null) return "";
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c == '\\') sb.Append("\\\\");
                else if (c == '"') sb.Append("\\\"");
                else if (c < 0x20 || c == 0x7f || c == '\u0085' ||
                         c == '\u2028' || c == '\u2029')
                {
                    sb.Append("\\u").Append(((int)c).ToString("x4",
                        CultureInfo.InvariantCulture));
                }
                else sb.Append(c);
            }
            return sb.ToString();
        }

        private static void WriteEnumValues(Context ctx, ClassDefinition cls,
            int level, List<string> lines)
        {
            HashSet<string> used = new HashSet<string>();
            Dictionary<string, string> generatedByOriginal =
                new Dictionary<string, string>();
            Dictionary<string, long> memberValues =
                new Dictionary<string, long>();
            List<string> values = new List<string>();
            long nextValue = 0;
            for (int i = 0; i < cls.EnumValues.Count; i++)
            {
                string raw = (cls.EnumValues[i] ?? "").Trim();
                if (raw.Length == 0) continue;
                string namePart = raw;
                string valuePart = "";
                int equals = raw.IndexOf('=');
                if (equals >= 0)
                {
                    namePart = raw.Substring(0, equals).Trim();
                    valuePart = raw.Substring(equals + 1).Trim();
                }
                string sanitized = CSharpSyntax.SanitizeIdentifier(
                    namePart, "Value" + i);
                string originalPlain = CSharpSyntax.StripAt(sanitized);
                sanitized = ApplyNaming(ctx, "naming.constant", sanitized,
                    cls.Name, namePart);
                if (used.Contains(sanitized))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + namePart +
                        "] enum値が重複するため省略しました。");
                    continue;
                }
                string explicitText = null;
                long assignedValue = 0;
                bool hasAssigned = false;
                if (valuePart.Length > 0)
                {
                    long evaluated;
                    string rewritten = TryRewriteEnumValueExpression(ctx,
                        cls, valuePart, generatedByOriginal, memberValues,
                        out evaluated);
                    if (rewritten == null)
                    {
                        ctx.Warn("警告 [" + cls.Name + "." + namePart +
                            "] enum値 '" + valuePart +
                            "' は定数式として不正か範囲外のため値指定を省略しました。");
                    }
                    else
                    {
                        explicitText = rewritten;
                        assignedValue = evaluated;
                        hasAssigned = true;
                    }
                }
                if (!hasAssigned)
                {
                    if (nextValue > int.MaxValue || nextValue < int.MinValue)
                    {
                        ctx.Warn("警告 [" + cls.Name + "." + namePart +
                            "] enum値の暗黙のインクリメントが範囲外になるため、" +
                            "明示的に -2147483648 を出力しました。");
                        assignedValue = int.MinValue;
                        explicitText = "-2147483648";
                    }
                    else
                    {
                        assignedValue = nextValue;
                    }
                }
                used.Add(sanitized);
                generatedByOriginal[originalPlain] = sanitized;
                generatedByOriginal[CSharpSyntax.StripAt(sanitized)] =
                    sanitized;
                memberValues[originalPlain] = assignedValue;
                memberValues[CSharpSyntax.StripAt(sanitized)] = assignedValue;
                nextValue = assignedValue + 1;
                values.Add(explicitText != null
                    ? sanitized + " = " + explicitText
                    : sanitized);
            }
            if (values.Count == 0)
            {
                ctx.Warn("警告 [" + cls.Name + "] enum値が未設定のため 'None' を出力しました。");
                values.Add("None");
            }
            for (int i = 0; i < values.Count; i++)
            {
                AddLine(ctx, lines, level, values[i] + (i < values.Count - 1 ? "," : ""));
            }
        }

        // Validates and rewrites an enum member value expression such
        // as "0x10", "1 << 2", "Read | Write" or "(int)Read". Member
        // references follow naming-rule renames; numeric literals are
        // never rewritten. Returns null (with the value omitted by the
        // caller) for suffix/range/division-by-zero/overflow errors.
        private static string TryRewriteEnumValueExpression(Context ctx,
            ClassDefinition cls, string value,
            Dictionary<string, string> generatedByOriginal,
            Dictionary<string, long> memberValues, out long assignedValue)
        {
            assignedValue = 0;
            string v = (value ?? "").Trim();
            if (v.Length == 0) return null;
            string stripped = StripLiterals(v);
            if (stripped == null || stripped != v) return null;
            if (!IsBalancedExpression(stripped)) return null;

            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < v.Length)
            {
                char c = v[i];
                if (c == ' ' || c == '\t')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                if (char.IsDigit(c))
                {
                    int start = i;
                    while (i < v.Length &&
                           (char.IsLetterOrDigit(v[i]) || v[i] == '_' ||
                            v[i] == '.'))
                    {
                        i++;
                    }
                    string token = v.Substring(start, i - start);
                    string suffix;
                    bool isReal, isNegative;
                    if (!TryParseNumericLiteral(token, out suffix,
                            out isReal, out isNegative) ||
                        isReal || suffix.Length > 0)
                    {
                        return null;
                    }
                    sb.Append(token);
                    continue;
                }
                if (c == '(')
                {
                    int close = v.IndexOf(')', i);
                    if (close > i)
                    {
                        string castText = v.Substring(
                            i + 1, close - i - 1).Trim();
                        string castNormalized =
                            CSharpSyntax.NormalizeType(castText, false);
                        if (castNormalized != null &&
                            castNormalized.IndexOf('<') < 0 &&
                            castNormalized.IndexOf('[') < 0)
                        {
                            string castRoot, castQualifier, castGeneric;
                            RootAndQualifier(castNormalized,
                                out castRoot, out castQualifier,
                                out castGeneric);
                            bool matchesEnum =
                                castRoot == (cls.Name ?? "").Trim() ||
                                castRoot == CSharpSyntax.StripAt(
                                    CSharpSyntax.SanitizeIdentifier(
                                        cls.Name, "NewClass")) ||
                                castRoot == CSharpSyntax.StripAt(
                                    ctx.GeneratedNameOf(cls));
                            if (matchesEnum &&
                                (castQualifier.Length == 0 ||
                                 SanitizeNamespaceText(castQualifier) ==
                                     SanitizeNamespaceText(cls.Namespace)))
                            {
                                sb.Append("(int)");
                                i = close + 1;
                                continue;
                            }
                            bool ignoredNullable;
                            if (IsNumericType(CoreTypeName(castNormalized,
                                    out ignoredNullable)) ||
                                CoreTypeName(castNormalized,
                                    out ignoredNullable) == "char")
                            {
                                sb.Append('(').Append(castNormalized)
                                    .Append(')');
                                i = close + 1;
                                continue;
                            }
                        }
                    }
                    sb.Append(c);
                    i++;
                    continue;
                }
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    int start = i;
                    List<string> segments = new List<string>();
                    List<string> separators = new List<string>();
                    while (true)
                    {
                        if (i < v.Length && v[i] == '@') i++;
                        int segStart = i;
                        while (i < v.Length &&
                               (char.IsLetterOrDigit(v[i]) || v[i] == '_'))
                        {
                            i++;
                        }
                        if (i == segStart) return null;
                        segments.Add(v.Substring(segStart, i - segStart));
                        int save = i;
                        while (i < v.Length &&
                               (v[i] == ' ' || v[i] == '\t')) i++;
                        string separator = null;
                        if (i + 1 < v.Length && v[i] == ':' &&
                            v[i + 1] == ':')
                        {
                            separator = "::";
                            i += 2;
                        }
                        else if (i < v.Length && v[i] == '.')
                        {
                            separator = ".";
                            i++;
                        }
                        if (separator == null)
                        {
                            i = save;
                            break;
                        }
                        while (i < v.Length &&
                               (v[i] == ' ' || v[i] == '\t')) i++;
                        if (i >= v.Length ||
                            !(char.IsLetter(v[i]) || v[i] == '_' ||
                              v[i] == '@'))
                        {
                            i = save;
                            break;
                        }
                        separators.Add(separator);
                    }
                    string originalText = v.Substring(start, i - start);
                    if (segments.Count == 1)
                    {
                        string generated;
                        if (!generatedByOriginal.TryGetValue(segments[0],
                                out generated))
                        {
                            return null;
                        }
                        sb.Append(generated);
                        continue;
                    }
                    bool isGlobal = segments[0] == "global" &&
                        separators[0] == "::";
                    int firstIndex = isGlobal ? 1 : 0;
                    if (segments.Count - firstIndex == 2)
                    {
                        string root = segments[firstIndex];
                        string member = segments[firstIndex + 1];
                        bool matchesEnum =
                            root == (cls.Name ?? "").Trim() ||
                            root == CSharpSyntax.StripAt(
                                CSharpSyntax.SanitizeIdentifier(
                                    cls.Name, "NewClass")) ||
                            root == CSharpSyntax.StripAt(
                                ctx.GeneratedNameOf(cls));
                        if (matchesEnum)
                        {
                            string generated;
                            if (!generatedByOriginal.TryGetValue(member,
                                    out generated))
                            {
                                return null;
                            }
                            sb.Append(generated);
                            continue;
                        }
                        HashSet<FieldDefinition> visiting =
                            new HashSet<FieldDefinition>();
                        ConstValue qualified = ResolveQualifiedConst(ctx,
                            root, member, visiting);
                        if (qualified != null &&
                            (qualified.Type == "int" ||
                             qualified.Type == "char"))
                        {
                            sb.Append(originalText);
                            continue;
                        }
                        return null;
                    }
                    // Namespace.Enum.Member form.
                    List<string> qualifierParts = new List<string>();
                    for (int k = firstIndex; k < segments.Count - 2; k++)
                        qualifierParts.Add(segments[k]);
                    string qualifier = string.Join(".",
                        qualifierParts.ToArray());
                    string typeSegment = segments[segments.Count - 2];
                    bool matchesQualifiedEnum =
                        (typeSegment == (cls.Name ?? "").Trim() ||
                         typeSegment == CSharpSyntax.StripAt(
                             CSharpSyntax.SanitizeIdentifier(
                                 cls.Name, "NewClass")) ||
                         typeSegment == CSharpSyntax.StripAt(
                             ctx.GeneratedNameOf(cls))) &&
                        SanitizeNamespaceText(qualifier) ==
                            SanitizeNamespaceText(cls.Namespace);
                    if (!matchesQualifiedEnum) return null;
                    string generatedMember;
                    if (!generatedByOriginal.TryGetValue(
                            segments[segments.Count - 1],
                            out generatedMember))
                    {
                        return null;
                    }
                    sb.Append(generatedMember);
                    continue;
                }
                if ("()~+-*/%&|^".IndexOf(c) >= 0)
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                if ((c == '<' || c == '>') && i + 1 < v.Length &&
                    v[i + 1] == c)
                {
                    sb.Append(c).Append(c);
                    i += 2;
                    continue;
                }
                return null;
            }

            string rewritten = sb.ToString();
            HashSet<FieldDefinition> visitingFields =
                new HashSet<FieldDefinition>();
            ConstExprParser parser = new ConstExprParser(rewritten,
                delegate (string name)
                {
                    long memberValue;
                    return memberValues.TryGetValue(
                        CSharpSyntax.StripAt(name), out memberValue)
                        ? ConstValue.Int("int", memberValue)
                        : null;
                },
                delegate (string root, string member)
                {
                    return ResolveQualifiedConst(ctx, root, member,
                        visitingFields);
                },
                true);
            ConstValue evaluated = parser.ParseAll();
            if (parser.Status != ConstEvalStatus.Ok || evaluated == null)
                return null;
            if (evaluated.Type != "int" && evaluated.Type != "char" &&
                evaluated.Type != "byte" && evaluated.Type != "sbyte" &&
                evaluated.Type != "short" && evaluated.Type != "ushort")
            {
                return null;
            }
            if (evaluated.IntValue > int.MaxValue ||
                evaluated.IntValue < int.MinValue)
            {
                return null;
            }
            assignedValue = (long)evaluated.IntValue;
            return rewritten;
        }

        private static void MergeMember(List<string> lines, List<string> temp,
            ref bool first)
        {
            if (temp.Count == 0) return;
            if (!first) lines.Add("");
            first = false;
            lines.AddRange(temp);
        }

        // Claims a member name in the output type. Returns false when the
        // member must be skipped (duplicate name/signature). A member
        // named like the enclosing type is renamed instead.
        private static bool ClaimMemberName(Context ctx, ClassDefinition cls,
            string generatedTypeName, MemberState state, string name,
            bool isMethod, string signature, string rawName, out string finalName)
        {
            finalName = name;
            string plain = CSharpSyntax.StripAt(name);
            if (plain == CSharpSyntax.StripAt(generatedTypeName))
            {
                int suffix = 2;
                string renamed;
                do
                {
                    renamed = plain + suffix;
                    suffix++;
                }
                while (state.NonMethodNames.Contains(renamed) ||
                       state.MethodNames.Contains(renamed));
                ctx.Warn("警告 [" + cls.Name + "." + rawName + "] メンバー名が型名 '" +
                    plain + "' と同じため '" + renamed + "' に改名して出力します。");
                plain = renamed;
                finalName = CSharpSyntax.SanitizeIdentifier(renamed, plain);
            }
            if (isMethod)
            {
                // Duplicate detection must use the final (possibly
                // renamed) name: a method named like its type is
                // renamed to Foo2, which can collide with an existing
                // Foo2 method of the same signature.
                if (signature != null)
                {
                    int paren = signature.IndexOf('(');
                    if (paren >= 0)
                        signature = plain + signature.Substring(paren);
                }
                if (state.NonMethodNames.Contains(plain))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + rawName + "] 同名のフィールド/" +
                        "プロパティが既にあるため、このメソッドは出力しません。");
                    return false;
                }
                if (signature != null && state.MethodSignatures.Contains(signature))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + rawName +
                        "] 同一シグネチャのメソッドが重複するため、後続は出力しません。");
                    return false;
                }
                state.MethodNames.Add(plain);
                if (signature != null) state.MethodSignatures.Add(signature);
                return true;
            }
            if (state.NonMethodNames.Contains(plain) ||
                state.MethodNames.Contains(plain))
            {
                ctx.Warn("警告 [" + cls.Name + "." + rawName +
                    "] 同名のメンバーが重複するため、後続は出力しません。");
                return false;
            }
            state.NonMethodNames.Add(plain);
            return true;
        }

        private static void WriteMembers(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, UnityBaseKind effectiveUnityBase,
            bool unityBaseApplied, bool hasBase,
            bool sealedClass, bool staticClass, int level, List<string> lines)
        {
            List<string> order = new List<string>();
            string orderText = ctx.Rules.Get("memberOrder", "fields,properties,methods");
            string[] tokens = (orderText ?? "").Split(',');
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i].Trim();
                if (token.Length == 0) continue;
                if (token != "constants" && token != "fields" &&
                    token != "properties" && token != "methods")
                {
                    ctx.Warn("警告 コード規約 memberOrder の値 '" + token +
                        "' は不正なため適用しません。");
                    continue;
                }
                if (!order.Contains(token)) order.Add(token);
            }
            if (order.Count == 0)
            {
                order.Add("fields");
                order.Add("properties");
                order.Add("methods");
            }
            bool constantsSeparate = order.Contains("constants");
            MemberState state = new MemberState();

            List<FieldDefinition> constants = new List<FieldDefinition>();
            List<FieldDefinition> fields = new List<FieldDefinition>();
            for (int i = 0; i < cls.Fields.Count; i++)
            {
                if (constantsSeparate && cls.Fields[i].IsConst) constants.Add(cls.Fields[i]);
                else fields.Add(cls.Fields[i]);
            }

            bool first = true;
            for (int i = 0; i < order.Count; i++)
            {
                string group = order[i];
                if (group == "constants" || group == "fields")
                {
                    List<FieldDefinition> groupFields =
                        group == "constants" ? constants : fields;
                    for (int j = 0; j < groupFields.Count; j++)
                    {
                        List<string> temp = new List<string>();
                        WriteField(ctx, file, cls, generatedName, unityBaseApplied,
                            staticClass, state, groupFields[j], level, temp);
                        MergeMember(lines, temp, ref first);
                    }
                }
                else if (group == "properties")
                {
                    for (int j = 0; j < cls.Properties.Count; j++)
                    {
                        List<string> temp = new List<string>();
                        WriteProperty(ctx, file, cls, generatedName, hasBase,
                            sealedClass, staticClass, state,
                            cls.Properties[j], level, temp);
                        MergeMember(lines, temp, ref first);
                    }
                }
                else if (group == "methods")
                {
                    first = WriteMethods(ctx, file, cls, generatedName,
                        effectiveUnityBase, unityBaseApplied, hasBase,
                        sealedClass, staticClass, state, level, lines, first);
                }
            }
            // Groups missing from a custom order still get emitted.
            if (!order.Contains("fields"))
            {
                for (int j = 0; j < fields.Count; j++)
                {
                    List<string> temp = new List<string>();
                    WriteField(ctx, file, cls, generatedName, unityBaseApplied,
                        staticClass, state, fields[j], level, temp);
                    MergeMember(lines, temp, ref first);
                }
            }
            if (!order.Contains("properties"))
            {
                for (int j = 0; j < cls.Properties.Count; j++)
                {
                    List<string> temp = new List<string>();
                    WriteProperty(ctx, file, cls, generatedName, hasBase,
                        sealedClass, staticClass, state,
                        cls.Properties[j], level, temp);
                    MergeMember(lines, temp, ref first);
                }
            }
            if (!order.Contains("methods"))
            {
                WriteMethods(ctx, file, cls, generatedName, effectiveUnityBase,
                    unityBaseApplied, hasBase, sealedClass, staticClass,
                    state, level, lines, first);
            }
        }

        private static bool IsNumericType(string type)
        {
            switch (type)
            {
                case "byte":
                case "sbyte":
                case "short":
                case "ushort":
                case "int":
                case "uint":
                case "long":
                case "ulong":
                case "float":
                case "double":
                case "decimal":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsConstAllowedType(Context ctx, string type)
        {
            switch (type)
            {
                case "bool":
                case "byte":
                case "sbyte":
                case "short":
                case "ushort":
                case "int":
                case "uint":
                case "long":
                case "ulong":
                case "float":
                case "double":
                case "decimal":
                case "char":
                case "string":
                    return true;
                default:
                    bool nullable;
                    string core = CoreTypeName(type, out nullable);
                    return !nullable && ctx.EnumNames.Contains(core);
            }
        }

        private static string DefaultLiteral(string type)
        {
            switch (type)
            {
                case "bool": return "false";
                case "string": return "\"\"";
                case "char": return "'\\0'";
                case "float": return "0f";
                case "double": return "0.0";
                case "decimal": return "0m";
                default:
                    return IsNumericType(type) ? "0" : "default";
            }
        }

        private static string CoreTypeName(string type, out bool isNullable)
        {
            string value = (type ?? "").Trim();
            isNullable = false;
            if (value.EndsWith("?") && !value.EndsWith("[]?"))
            {
                isNullable = true;
                value = value.Substring(0, value.Length - 1).Trim();
            }
            string root, qualifier, genericPart;
            RootAndQualifier(value, out root, out qualifier, out genericPart);
            if (genericPart.Length > 0) return value;
            switch (root)
            {
                case "String": return "string";
                case "Boolean": return "bool";
                case "Char": return "char";
                case "Byte": return "byte";
                case "SByte": return "sbyte";
                case "Int16": return "short";
                case "UInt16": return "ushort";
                case "Int32": return "int";
                case "UInt32": return "uint";
                case "Int64": return "long";
                case "UInt64": return "ulong";
                case "Single": return "float";
                case "Double": return "double";
                case "Decimal": return "decimal";
                case "Object": return "object";
                default: return root;
            }
        }

        private static bool IsValidCharLiteral(string value)
        {
            if (value.Length < 3 || value[0] != '\'' ||
                value[value.Length - 1] != '\'') return false;
            string inner = value.Substring(1, value.Length - 2);
            if (inner.Length == 1)
                return inner[0] != '\'' && inner[0] != '\\' &&
                       inner[0] >= 0x20 && inner[0] != '\u0085' &&
                       inner[0] != '\u2028' && inner[0] != '\u2029';
            if (inner.Length < 2 || inner[0] != '\\') return false;
            char esc = inner[1];
            if ("0abfnrtv\\'\"".IndexOf(esc) >= 0) return inner.Length == 2;
            if (esc == 'u') return inner.Length == 6 && IsHex(inner.Substring(2));
            if (esc == 'U')
            {
                if (inner.Length != 10 || !IsHex(inner.Substring(2)))
                    return false;
                int codePoint = Convert.ToInt32(inner.Substring(2), 16);
                return codePoint <= 0xFFFF;
            }
            if (esc == 'x')
                return inner.Length >= 3 && inner.Length <= 6 &&
                       IsHex(inner.Substring(2));
            return false;
        }

        private static bool IsHex(string value)
        {
            if (value.Length == 0) return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') ||
                          (c >= 'A' && c <= 'F');
                if (!ok) return false;
            }
            return true;
        }

        private static bool IsValidStringLiteral(string value, out bool interpolated)
        {
            interpolated = false;
            string v = value.Trim();
            bool verbatim = false;
            if (v.StartsWith("$@\"") || v.StartsWith("@$\""))
            {
                interpolated = true;
                verbatim = true;
                v = v.Substring(2);
            }
            else if (v.StartsWith("@\""))
            {
                verbatim = true;
                v = v.Substring(1);
            }
            else if (v.StartsWith("$\""))
            {
                interpolated = true;
                v = v.Substring(1);
            }
            if (v.Length < 2 || v[0] != '"' || v[v.Length - 1] != '"') return false;
            string inner = v.Substring(1, v.Length - 2);
            if (verbatim)
            {
                // Inside a verbatim string, "" is an escaped quote; a
                // lone quote would have terminated the literal early.
                for (int i = 0; i < inner.Length; i++)
                {
                    if (inner[i] == '"')
                    {
                        if (i + 1 < inner.Length && inner[i + 1] == '"') i++;
                        else return false;
                    }
                }
                return true;
            }
            for (int i = 0; i < inner.Length; i++)
            {
                char c = inner[i];
                if (c == '"' || c == '\n' || c == '\r' || c == '\u0085' ||
                    c == '\u2028' || c == '\u2029') return false;
                if (c != '\\') continue;
                if (i + 1 >= inner.Length) return false;
                char esc = inner[++i];
                if ("0abfnrtv\\'\"".IndexOf(esc) >= 0) continue;
                if (esc == 'u')
                {
                    if (i + 4 >= inner.Length || !IsHex(inner.Substring(i + 1, 4)))
                        return false;
                    i += 4;
                }
                else if (esc == 'U')
                {
                    if (i + 8 >= inner.Length || !IsHex(inner.Substring(i + 1, 8)))
                        return false;
                    int codePoint = Convert.ToInt32(
                        inner.Substring(i + 1, 8), 16);
                    if (codePoint > 0x10FFFF ||
                        (codePoint >= 0xD800 && codePoint <= 0xDFFF))
                    {
                        return false;
                    }
                    i += 8;
                }
                else if (esc == 'x')
                {
                    int digits = 0;
                    while (i + 1 < inner.Length && digits < 4 &&
                           IsHex(inner.Substring(i + 1, 1)))
                    {
                        i++;
                        digits++;
                    }
                    if (digits == 0) return false;
                }
                else return false;
            }
            return true;
        }

        // Returns the value with string/char literal contents blanked,
        // or null when a literal is unterminated.
        private static string StripLiterals(string value)
        {
            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < value.Length)
            {
                char c = value[i];
                bool verbatim = c == '@' && i + 1 < value.Length && value[i + 1] == '"';
                bool interpolated = c == '$' && i + 1 < value.Length &&
                    (value[i + 1] == '"' ||
                     (value[i + 1] == '@' && i + 2 < value.Length && value[i + 2] == '"'));
                if (c == '"' || verbatim || interpolated)
                {
                    bool isVerbatim = verbatim ||
                        (interpolated && value[i + 1] == '@');
                    int quote = value.IndexOf('"', i);
                    int j = quote + 1;
                    bool closed = false;
                    while (j < value.Length)
                    {
                        if (isVerbatim && value[j] == '"' &&
                            j + 1 < value.Length && value[j + 1] == '"')
                        {
                            j += 2;
                            continue;
                        }
                        if (!isVerbatim && value[j] == '\\')
                        {
                            j += 2;
                            continue;
                        }
                        if (value[j] == '"')
                        {
                            closed = true;
                            j++;
                            break;
                        }
                        if (!isVerbatim && (value[j] == '\n' || value[j] == '\r'))
                            break;
                        j++;
                    }
                    if (!closed) return null;
                    sb.Append("\"\"");
                    i = j;
                    continue;
                }
                if (c == '\'')
                {
                    int j = i + 1;
                    bool closed = false;
                    while (j < value.Length)
                    {
                        if (value[j] == '\\') { j += 2; continue; }
                        if (value[j] == '\'') { closed = true; j++; break; }
                        if (value[j] == '\n' || value[j] == '\r') break;
                        j++;
                    }
                    if (!closed) return null;
                    sb.Append("''");
                    i = j;
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static bool IsBalancedExpression(string stripped)
        {
            int paren = 0, bracket = 0;
            for (int i = 0; i < stripped.Length; i++)
            {
                char c = stripped[i];
                if (c == '(') paren++;
                else if (c == ')') { paren--; if (paren < 0) return false; }
                else if (c == '[') bracket++;
                else if (c == ']') { bracket--; if (bracket < 0) return false; }
            }
            return paren == 0 && bracket == 0;
        }

        private static bool TryParseNumericLiteral(string value,
            out string suffix, out bool isReal, out bool isNegative)
        {
            suffix = "";
            isReal = false;
            isNegative = false;
            string v = value.Trim();
            if (v.StartsWith("+") || v.StartsWith("-"))
            {
                isNegative = v[0] == '-';
                v = v.Substring(1).Trim();
            }
            if (v.Length == 0) return false;
            string lower = v.ToLowerInvariant();
            // Digit separators must sit between digits: 1_, 0xFF_ and
            // 1_e10 are invalid, while 1_000 and 1e1_0 are valid.
            bool hexLiteral = lower.StartsWith("0x");
            for (int u = 0; u < v.Length; u++)
            {
                if (v[u] != '_') continue;
                int before = u - 1;
                while (before >= 0 && v[before] == '_') before--;
                int after = u + 1;
                while (after < v.Length && v[after] == '_') after++;
                bool beforeOk = before >= 0 &&
                    (char.IsDigit(v[before]) ||
                     (hexLiteral &&
                      ((v[before] >= 'a' && v[before] <= 'f') ||
                       (v[before] >= 'A' && v[before] <= 'F'))));
                bool afterOk = after < v.Length &&
                    (char.IsDigit(v[after]) ||
                     (hexLiteral &&
                      ((v[after] >= 'a' && v[after] <= 'f') ||
                       (v[after] >= 'A' && v[after] <= 'F'))));
                // The x/b of a 0x/0b prefix is not a digit here.
                if (before == 1 && v[0] == '0' &&
                    (v[1] == 'x' || v[1] == 'X' ||
                     v[1] == 'b' || v[1] == 'B'))
                {
                    beforeOk = false;
                }
                if (!beforeOk || !afterOk) return false;
            }
            if (lower.StartsWith("0x") || lower.StartsWith("0b"))
            {
                bool hex = lower[1] == 'x';
                int i = 2;
                int digits = 0;
                while (i < v.Length && (v[i] == '_' ||
                       (hex ? IsHex(v.Substring(i, 1))
                            : (v[i] == '0' || v[i] == '1'))))
                {
                    if (v[i] != '_') digits++;
                    i++;
                }
                if (digits == 0) return false;
                suffix = v.Substring(i).ToLowerInvariant();
                return suffix == "" || suffix == "u" || suffix == "l" ||
                       suffix == "ul" || suffix == "lu";
            }
            int pos = 0;
            int digitCount = 0;
            while (pos < v.Length && (char.IsDigit(v[pos]) || v[pos] == '_'))
            {
                if (char.IsDigit(v[pos])) digitCount++;
                pos++;
            }
            if (pos < v.Length && v[pos] == '.')
            {
                isReal = true;
                pos++;
                while (pos < v.Length && (char.IsDigit(v[pos]) || v[pos] == '_'))
                {
                    if (char.IsDigit(v[pos])) digitCount++;
                    pos++;
                }
            }
            if (digitCount == 0) return false;
            if (pos < v.Length && (v[pos] == 'e' || v[pos] == 'E'))
            {
                int expPos = pos + 1;
                if (expPos < v.Length && (v[expPos] == '+' || v[expPos] == '-'))
                    expPos++;
                int expDigits = 0;
                while (expPos < v.Length &&
                       (char.IsDigit(v[expPos]) || v[expPos] == '_'))
                {
                    if (char.IsDigit(v[expPos])) expDigits++;
                    expPos++;
                }
                if (expDigits == 0) return false;
                isReal = true;
                pos = expPos;
            }
            suffix = v.Substring(pos).ToLowerInvariant();
            return suffix == "" || suffix == "f" || suffix == "d" ||
                   suffix == "m" || suffix == "u" || suffix == "l" ||
                   suffix == "ul" || suffix == "lu";
        }

        private static bool NumericLiteralFits(string value, string core)
        {
            string suffix;
            bool isReal, isNegative;
            if (!TryParseNumericLiteral(value, out suffix, out isReal, out isNegative))
                return false;
            bool integralType = core == "byte" || core == "sbyte" ||
                core == "short" || core == "ushort" || core == "int" ||
                core == "uint" || core == "long" || core == "ulong" ||
                core == "char";
            if (integralType)
            {
                if (isReal || suffix == "f" || suffix == "d" || suffix == "m")
                    return false;
                if (isNegative && suffix.IndexOf('u') >= 0) return false;
                // Suffix/type compatibility follows the implicit and
                // implicit-constant conversion rules: 1L does not fit
                // int/byte, 1U does not fit int, and no integer literal
                // fits char.
                bool suffixOk;
                switch (core)
                {
                    case "char": suffixOk = false; break;
                    case "byte":
                    case "sbyte":
                    case "short":
                    case "ushort":
                    case "int": suffixOk = suffix == ""; break;
                    case "uint": suffixOk = suffix == "" || suffix == "u"; break;
                    case "long":
                        suffixOk = suffix == "" || suffix == "l" ||
                                   suffix == "u";
                        break;
                    default: suffixOk = true; break; // ulong
                }
                if (!suffixOk) return false;
                string digits = value.Trim().TrimStart('+', '-')
                    .Replace("_", "").ToLowerInvariant();
                foreach (string sfx in new string[] { "ul", "lu", "u", "l" })
                {
                    if (digits.EndsWith(sfx))
                    {
                        digits = digits.Substring(0, digits.Length - sfx.Length);
                        break;
                    }
                }
                decimal magnitude;
                try
                {
                    if (digits.StartsWith("0x"))
                        magnitude = Convert.ToUInt64(digits.Substring(2), 16);
                    else if (digits.StartsWith("0b"))
                        magnitude = Convert.ToUInt64(digits.Substring(2), 2);
                    else
                        magnitude = decimal.Parse(digits,
                            CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    return false;
                }
                decimal signed = isNegative ? -magnitude : magnitude;
                switch (core)
                {
                    case "byte": return signed >= 0 && signed <= 255;
                    case "sbyte": return signed >= -128 && signed <= 127;
                    case "short": return signed >= -32768 && signed <= 32767;
                    case "ushort": return signed >= 0 && signed <= 65535;
                    case "char": return signed >= 0 && signed <= 65535;
                    case "int":
                        return signed >= -2147483648m && signed <= 2147483647m;
                    case "uint": return signed >= 0 && signed <= 4294967295m;
                    case "long":
                        return signed >= -9223372036854775808m &&
                               signed <= 9223372036854775807m;
                    case "ulong":
                        return signed >= 0 &&
                               signed <= 18446744073709551615m;
                    default: return true;
                }
            }
            if (core == "float" || core == "double" || core == "decimal")
            {
                bool integralSuffix = !isReal &&
                    (suffix == "" || suffix == "u" || suffix == "l" ||
                     suffix == "ul" || suffix == "lu");
                bool suffixOk = core == "float"
                    ? suffix == "f" || integralSuffix
                    : core == "double"
                        ? suffix == "" || suffix == "f" || suffix == "d" ||
                          integralSuffix
                        : suffix == "m" || integralSuffix;
                if (!suffixOk) return false;
                string text = value.Trim().Replace("_", "");
                if (suffix.Length > 0)
                    text = text.Substring(0, text.Length - suffix.Length);
                double magnitude;
                string lowerText = text.ToLowerInvariant();
                if (lowerText.StartsWith("0x") || lowerText.StartsWith("0b") ||
                    lowerText.StartsWith("+0x") || lowerText.StartsWith("-0x") ||
                    lowerText.StartsWith("+0b") || lowerText.StartsWith("-0b"))
                {
                    bool negative = text.StartsWith("-");
                    string digits = text.TrimStart('+', '-').Substring(2);
                    try
                    {
                        magnitude = Convert.ToUInt64(digits,
                            lowerText.IndexOf('x') >= 0 ? 16 : 2);
                    }
                    catch (Exception)
                    {
                        return false;
                    }
                    if (negative) magnitude = -magnitude;
                }
                else if (!double.TryParse(text, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out magnitude))
                {
                    return false;
                }
                if (double.IsNaN(magnitude) || double.IsInfinity(magnitude))
                    return false;
                double limit = core == "float" ? (double)float.MaxValue
                    : core == "decimal" ? (double)decimal.MaxValue
                    : double.MaxValue;
                return Math.Abs(magnitude) <= limit;
            }
            return false;
        }

        // Checks every numeric literal inside an expression for range
        // errors such as 1e999 or 3.5e38f.
        private static bool ScanNumericLiterals(string stripped)
        {
            int i = 0;
            while (i < stripped.Length)
            {
                char c = stripped[i];
                if (char.IsDigit(c) &&
                    (i == 0 || !(char.IsLetterOrDigit(stripped[i - 1]) ||
                                 stripped[i - 1] == '_' ||
                                 stripped[i - 1] == '.')))
                {
                    int end = i;
                    bool seenDot = false;
                    bool seenExp = false;
                    while (end < stripped.Length)
                    {
                        char d = stripped[end];
                        if (char.IsLetterOrDigit(d) || d == '_') { end++; continue; }
                        if (d == '.' && !seenDot && !seenExp &&
                            end + 1 < stripped.Length &&
                            char.IsDigit(stripped[end + 1]))
                        {
                            seenDot = true;
                            end++;
                            continue;
                        }
                        if ((d == '+' || d == '-') && end > i &&
                            (stripped[end - 1] == 'e' ||
                             stripped[end - 1] == 'E'))
                        {
                            end++;
                            continue;
                        }
                        break;
                    }
                    string token = stripped.Substring(i, end - i);
                    string suffix;
                    bool isReal, isNegative;
                    if (!TryParseNumericLiteral(token, out suffix,
                            out isReal, out isNegative))
                        return false;
                    if (suffix == "f")
                    {
                        if (!NumericLiteralFits(token, "float")) return false;
                    }
                    else if (suffix == "m")
                    {
                        if (!NumericLiteralFits(token, "decimal")) return false;
                    }
                    else if (isReal)
                    {
                        if (!NumericLiteralFits(token, "double")) return false;
                    }
                    else if (!NumericLiteralFits(token, "ulong") &&
                             !NumericLiteralFits("-" + token, "long"))
                    {
                        return false;
                    }
                    i = end;
                    continue;
                }
                i++;
            }
            return true;
        }

        private static readonly HashSet<string> ExternalStructNames =
            new HashSet<string>
            {
                "Vector2", "Vector3", "Vector4", "Vector2Int", "Vector3Int",
                "Quaternion", "Color", "Color32", "Rect", "Bounds", "Ray",
                "LayerMask", "Matrix4x4", "Plane", "RaycastHit",
                "RaycastHit2D", "KeyValuePair", "DateTime", "DateTimeOffset",
                "TimeSpan", "Guid", "CancellationToken", "Scene",
                "BoundsInt", "RectInt", "Hash128", "JobHandle",
                "IntPtr", "UIntPtr",
                "NativeArray", "NativeList", "NativeHashMap", "RangeInt",
                "Resolution", "Touch", "Entity",
                "float2", "float3", "float4", "int2", "int3", "int4",
                "bool2", "bool3", "bool4", "double2", "double3", "double4",
                "quaternion"
            };

        // ---- Constant expression evaluation ----
        // Evaluates numeric/bool constant expressions so that division
        // by zero, checked overflow and type-incompatible results in
        // const fields / parameter defaults (and constant field
        // initializers) are rejected instead of emitted. Anything the
        // evaluator cannot prove is reported as Unknown and falls back
        // to the plausibility checks.

        private sealed class ConstValue
        {
            public string Type; // int,uint,long,ulong,float,double,decimal,char,bool
            public decimal IntValue;
            public double RealValue;
            public bool IsReal;
            public bool BoolValue;

            public static ConstValue Int(string type, decimal value)
            {
                ConstValue v = new ConstValue();
                v.Type = type;
                v.IntValue = value;
                return v;
            }

            public static ConstValue Real(string type, double value)
            {
                ConstValue v = new ConstValue();
                v.Type = type;
                v.RealValue = value;
                v.IsReal = true;
                return v;
            }

            public static ConstValue Bool(bool value)
            {
                ConstValue v = new ConstValue();
                v.Type = "bool";
                v.BoolValue = value;
                return v;
            }
        }

        private enum ConstEvalStatus
        {
            Ok,
            Unknown,
            Invalid
        }

        private sealed class ConstExprParser
        {
            private readonly string text;
            private int pos;
            private readonly Func<string, ConstValue> resolveIdentifier;
            private readonly Func<string, string, ConstValue> resolveQualified;
            private readonly bool constantOnly;
            public ConstEvalStatus Status = ConstEvalStatus.Ok;

            public ConstExprParser(string text,
                Func<string, ConstValue> resolveIdentifier,
                Func<string, string, ConstValue> resolveQualified,
                bool constantOnly)
            {
                this.text = text ?? "";
                this.resolveIdentifier = resolveIdentifier;
                this.resolveQualified = resolveQualified;
                this.constantOnly = constantOnly;
            }

            public ConstValue ParseAll()
            {
                try
                {
                    ConstValue value = ParseConditional();
                    SkipSpaces();
                    if (Status == ConstEvalStatus.Ok && pos < text.Length)
                        Status = ConstEvalStatus.Unknown;
                    return Status == ConstEvalStatus.Ok ? value : null;
                }
                catch (Exception)
                {
                    // Overflow in huge shifts/multiplications etc. must
                    // reject the expression, never crash generation.
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
            }

            // Conditional operator: the condition must be a bool
            // constant (1 ? 2 : 3 is invalid), and both branches must
            // have a common numeric/bool type.
            private ConstValue ParseConditional()
            {
                ConstValue condition = ParseOr();
                if (Status != ConstEvalStatus.Ok) return null;
                SkipSpaces();
                if (pos >= text.Length || text[pos] != '?' ||
                    (pos + 1 < text.Length &&
                     (text[pos + 1] == '?' || text[pos + 1] == '.')))
                {
                    return condition;
                }
                pos++;
                if (condition.Type != "bool")
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                ConstValue whenTrue = ParseConditional();
                if (Status != ConstEvalStatus.Ok) return null;
                SkipSpaces();
                if (pos >= text.Length || text[pos] != ':')
                {
                    Status = ConstEvalStatus.Unknown;
                    return null;
                }
                pos++;
                ConstValue whenFalse = ParseConditional();
                if (Status != ConstEvalStatus.Ok) return null;
                if (whenTrue.Type == "bool" && whenFalse.Type == "bool")
                {
                    return ConstValue.Bool(condition.BoolValue
                        ? whenTrue.BoolValue : whenFalse.BoolValue);
                }
                if (whenTrue.Type == "bool" || whenFalse.Type == "bool")
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                if ((whenTrue.Type == "decimal" &&
                     whenFalse.IsReal && whenFalse.Type != "decimal") ||
                    (whenFalse.Type == "decimal" &&
                     whenTrue.IsReal && whenTrue.Type != "decimal"))
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                ConstValue chosen = condition.BoolValue
                    ? whenTrue : whenFalse;
                // The result type is the promoted branch type, so a
                // value that only fits the chosen branch may still be
                // rejected by the caller's conversion check.
                if (whenTrue.IsReal || whenFalse.IsReal)
                {
                    string resultType =
                        whenTrue.Type == "decimal" ||
                        whenFalse.Type == "decimal" ? "decimal"
                        : whenTrue.Type == "double" ||
                          whenFalse.Type == "double" ? "double" : "float";
                    return ConstValue.Real(resultType, ToDouble(chosen));
                }
                bool invalid;
                string promoted = PromoteIntegral(whenTrue.Type,
                    whenFalse.Type, out invalid);
                if (invalid)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                return ConstValue.Int(promoted, chosen.IntValue);
            }

            private void SkipSpaces()
            {
                while (pos < text.Length &&
                       (text[pos] == ' ' || text[pos] == '\t')) pos++;
            }

            private bool Consume(string token)
            {
                SkipSpaces();
                if (pos + token.Length <= text.Length &&
                    text.Substring(pos, token.Length) == token)
                {
                    // Avoid consuming a prefix of a longer operator.
                    if (token.Length == 1 && pos + 1 < text.Length)
                    {
                        string two = text.Substring(pos, 2);
                        if (two == "==" || two == "!=" || two == "<=" ||
                            two == ">=" || two == "&&" || two == "||" ||
                            two == "<<" || two == ">>")
                        {
                            return false;
                        }
                    }
                    pos += token.Length;
                    return true;
                }
                return false;
            }

            // Operator precedence follows C#: || < && < | < ^ < &
            // < equality < relational < shift < additive
            // < multiplicative < unary. In particular 1 | 2 == 3
            // parses as 1 | (2 == 3) and is invalid.
            private static bool IsDecimalMixedWithReal(ConstValue a,
                ConstValue b)
            {
                return (a.Type == "decimal" && b.IsReal &&
                        b.Type != "decimal") ||
                       (b.Type == "decimal" && a.IsReal &&
                        a.Type != "decimal");
            }

            private ConstValue ParseOr()
            {
                ConstValue left = ParseAnd();
                while (Status == ConstEvalStatus.Ok && Consume("||"))
                {
                    ConstValue right = ParseAnd();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (left.Type != "bool" || right.Type != "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    left = ConstValue.Bool(left.BoolValue || right.BoolValue);
                }
                return left;
            }

            private ConstValue ParseAnd()
            {
                ConstValue left = ParseBitwiseOr();
                while (Status == ConstEvalStatus.Ok && Consume("&&"))
                {
                    ConstValue right = ParseBitwiseOr();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (left.Type != "bool" || right.Type != "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    left = ConstValue.Bool(left.BoolValue && right.BoolValue);
                }
                return left;
            }

            private ConstValue ParseEquality()
            {
                ConstValue left = ParseRelational();
                while (Status == ConstEvalStatus.Ok)
                {
                    bool equal;
                    if (Consume("==")) equal = true;
                    else if (Consume("!=")) equal = false;
                    else break;
                    ConstValue right = ParseRelational();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (IsDecimalMixedWithReal(left, right))
                    {
                        // No == operator between decimal and float/double.
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    bool result;
                    if (left.Type == "bool" && right.Type == "bool")
                    {
                        result = left.BoolValue == right.BoolValue;
                    }
                    else if (left.Type != "bool" && right.Type != "bool")
                    {
                        result = ToDouble(left) == ToDouble(right);
                    }
                    else
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    left = ConstValue.Bool(equal ? result : !result);
                }
                return left;
            }

            private ConstValue ParseRelational()
            {
                ConstValue left = ParseShift();
                while (Status == ConstEvalStatus.Ok)
                {
                    string op = null;
                    if (Consume("<=")) op = "<=";
                    else if (Consume(">=")) op = ">=";
                    else if (Consume("<")) op = "<";
                    else if (Consume(">")) op = ">";
                    else break;
                    ConstValue right = ParseShift();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (left.Type == "bool" || right.Type == "bool" ||
                        IsDecimalMixedWithReal(left, right))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    double a = ToDouble(left);
                    double b = ToDouble(right);
                    bool result = op == "<" ? a < b
                        : op == ">" ? a > b
                        : op == "<=" ? a <= b
                        : a >= b;
                    left = ConstValue.Bool(result);
                }
                return left;
            }

            private ConstValue ParseBitwiseOr()
            {
                ConstValue left = ParseBitwiseXor();
                while (Status == ConstEvalStatus.Ok && Consume("|"))
                {
                    ConstValue right = ParseBitwiseXor();
                    left = BinaryIntegral(left, right, "|");
                }
                return left;
            }

            private ConstValue ParseBitwiseXor()
            {
                ConstValue left = ParseBitwiseAnd();
                while (Status == ConstEvalStatus.Ok && Consume("^"))
                {
                    ConstValue right = ParseBitwiseAnd();
                    left = BinaryIntegral(left, right, "^");
                }
                return left;
            }

            private ConstValue ParseBitwiseAnd()
            {
                ConstValue left = ParseEquality();
                while (Status == ConstEvalStatus.Ok && Consume("&"))
                {
                    ConstValue right = ParseEquality();
                    left = BinaryIntegral(left, right, "&");
                }
                return left;
            }

            private ConstValue ParseShift()
            {
                ConstValue left = ParseAdditive();
                while (Status == ConstEvalStatus.Ok)
                {
                    string op = null;
                    if (Consume("<<")) op = "<<";
                    else if (Consume(">>")) op = ">>";
                    else break;
                    ConstValue right = ParseAdditive();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (left.IsReal || right.IsReal ||
                        left.Type == "bool" || right.Type == "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    if ((right.Type == "uint" || right.Type == "long" ||
                         right.Type == "ulong") &&
                        (right.IntValue < int.MinValue ||
                         right.IntValue > int.MaxValue))
                    {
                        // The shift count must convert to int; a huge
                        // ulong count is a compile error, not a crash.
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    string resultType = left.Type == "uint" ? "uint"
                        : left.Type == "long" ? "long"
                        : left.Type == "ulong" ? "ulong"
                        : "int";
                    int mask = resultType == "long" || resultType == "ulong"
                        ? 63 : 31;
                    // Mask with decimal arithmetic: casting a huge
                    // ulong shift count to long would overflow.
                    decimal modulo = mask + 1;
                    decimal remainder = right.IntValue % modulo;
                    if (remainder < 0) remainder += modulo;
                    int count = (int)remainder;
                    decimal result;
                    if (resultType == "ulong" || resultType == "uint")
                    {
                        ulong a = (ulong)left.IntValue;
                        ulong r = op == "<<" ? a << count : a >> count;
                        if (resultType == "uint") r = r & 0xFFFFFFFFUL;
                        result = r;
                    }
                    else if (resultType == "long")
                    {
                        long a = (long)left.IntValue;
                        result = op == "<<" ? a << count : a >> count;
                    }
                    else
                    {
                        int a = (int)left.IntValue;
                        result = op == "<<" ? a << count : a >> count;
                    }
                    left = ConstValue.Int(resultType, result);
                }
                return left;
            }

            private ConstValue ParseAdditive()
            {
                ConstValue left = ParseMultiplicative();
                while (Status == ConstEvalStatus.Ok)
                {
                    string op = null;
                    if (Consume("+")) op = "+";
                    else if (Consume("-")) op = "-";
                    else break;
                    ConstValue right = ParseMultiplicative();
                    left = BinaryArithmetic(left, right, op);
                }
                return left;
            }

            private ConstValue ParseMultiplicative()
            {
                ConstValue left = ParseUnary();
                while (Status == ConstEvalStatus.Ok)
                {
                    string op = null;
                    if (Consume("*")) op = "*";
                    else if (Consume("/")) op = "/";
                    else if (Consume("%")) op = "%";
                    else break;
                    ConstValue right = ParseUnary();
                    left = BinaryArithmetic(left, right, op);
                }
                return left;
            }

            private static double ToDouble(ConstValue value)
            {
                return value.IsReal ? value.RealValue : (double)value.IntValue;
            }

            private static string PromoteIntegral(string a, string b,
                out bool invalid)
            {
                invalid = false;
                if (a == "ulong" || b == "ulong")
                {
                    string other = a == "ulong" ? b : a;
                    // Signed types (and char) have no binary operator
                    // with ulong in C#.
                    if (other == "sbyte" || other == "short" ||
                        other == "int" || other == "long" ||
                        other == "char")
                    {
                        invalid = true;
                    }
                    return "ulong";
                }
                if (a == "long" || b == "long") return "long";
                if ((a == "uint" &&
                     (b == "sbyte" || b == "short" || b == "int")) ||
                    (b == "uint" &&
                     (a == "sbyte" || a == "short" || a == "int")))
                {
                    return "long";
                }
                if (a == "uint" || b == "uint") return "uint";
                return "int";
            }

            private static bool FitsIntegral(string type, decimal value)
            {
                switch (type)
                {
                    case "int":
                        return value >= -2147483648m && value <= 2147483647m;
                    case "uint":
                        return value >= 0 && value <= 4294967295m;
                    case "long":
                        return value >= -9223372036854775808m &&
                               value <= 9223372036854775807m;
                    case "ulong":
                        return value >= 0 &&
                               value <= 18446744073709551615m;
                    default:
                        return true;
                }
            }

            private ConstValue BinaryIntegral(ConstValue left,
                ConstValue right, string op)
            {
                if (Status != ConstEvalStatus.Ok) return null;
                if (left.Type == "bool" && right.Type == "bool" &&
                    (op == "&" || op == "|" || op == "^"))
                {
                    bool boolResult = op == "&"
                        ? left.BoolValue & right.BoolValue
                        : op == "|"
                            ? left.BoolValue | right.BoolValue
                            : left.BoolValue ^ right.BoolValue;
                    return ConstValue.Bool(boolResult);
                }
                if (left.IsReal || right.IsReal ||
                    left.Type == "bool" || right.Type == "bool")
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                bool invalid;
                string resultType = PromoteIntegral(left.Type, right.Type,
                    out invalid);
                if (invalid)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                decimal result;
                if (resultType == "ulong" || resultType == "uint")
                {
                    ulong a = (ulong)left.IntValue;
                    ulong b = (ulong)right.IntValue;
                    ulong r = op == "&" ? a & b : op == "|" ? a | b : a ^ b;
                    if (resultType == "uint") r = r & 0xFFFFFFFFUL;
                    result = r;
                }
                else if (resultType == "long")
                {
                    long a = (long)left.IntValue;
                    long b = (long)right.IntValue;
                    result = op == "&" ? a & b : op == "|" ? a | b : a ^ b;
                }
                else
                {
                    int a = (int)left.IntValue;
                    int b = (int)right.IntValue;
                    result = op == "&" ? a & b : op == "|" ? a | b : a ^ b;
                }
                return ConstValue.Int(resultType, result);
            }

            private ConstValue BinaryArithmetic(ConstValue left,
                ConstValue right, string op)
            {
                if (Status != ConstEvalStatus.Ok) return null;
                if (left.Type == "bool" || right.Type == "bool")
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                if (left.Type == "decimal" || right.Type == "decimal")
                {
                    if ((left.IsReal && left.Type != "decimal") ||
                        (right.IsReal && right.Type != "decimal"))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    try
                    {
                        decimal a = left.IsReal
                            ? (decimal)left.RealValue : left.IntValue;
                        decimal b = right.IsReal
                            ? (decimal)right.RealValue : right.IntValue;
                        decimal result;
                        switch (op)
                        {
                            case "+": result = a + b; break;
                            case "-": result = a - b; break;
                            case "*": result = a * b; break;
                            case "/":
                                if (b == 0)
                                {
                                    Status = ConstEvalStatus.Invalid;
                                    return null;
                                }
                                result = a / b;
                                break;
                            default:
                                if (b == 0)
                                {
                                    Status = ConstEvalStatus.Invalid;
                                    return null;
                                }
                                result = a % b;
                                break;
                        }
                        return ConstValue.Real("decimal", (double)result);
                    }
                    catch (OverflowException)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                }
                if (left.IsReal || right.IsReal)
                {
                    string resultType = left.Type == "double" ||
                        right.Type == "double" ? "double" : "float";
                    double a = ToDouble(left);
                    double b = ToDouble(right);
                    double result;
                    switch (op)
                    {
                        case "+": result = a + b; break;
                        case "-": result = a - b; break;
                        case "*": result = a * b; break;
                        case "/": result = a / b; break;
                        default: result = a % b; break;
                    }
                    // Constant float/double division by zero and
                    // overflow to Infinity/NaN are compile errors in
                    // a constant expression, not valid constants.
                    if ((op == "/" || op == "%") && b == 0)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    if (double.IsNaN(result) ||
                        double.IsInfinity(result) ||
                        (resultType == "float" &&
                         Math.Abs(result) > (double)float.MaxValue))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    return ConstValue.Real(resultType, result);
                }
                bool invalid;
                string promoted = PromoteIntegral(left.Type, right.Type,
                    out invalid);
                if (invalid)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                decimal x = left.IntValue;
                decimal y = right.IntValue;
                decimal computed;
                try
                {
                    switch (op)
                    {
                        case "+": computed = x + y; break;
                        case "-": computed = x - y; break;
                        // ulong.MaxValue * ulong.MaxValue overflows
                        // decimal; that is a rejected constant, not
                        // a crash.
                        case "*": computed = x * y; break;
                        case "/":
                            if (y == 0)
                            {
                                Status = ConstEvalStatus.Invalid;
                                return null;
                            }
                            computed = Math.Truncate(x / y);
                            break;
                        default:
                            if (y == 0)
                            {
                                Status = ConstEvalStatus.Invalid;
                                return null;
                            }
                            computed = x - Math.Truncate(x / y) * y;
                            break;
                    }
                }
                catch (OverflowException)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                if (!FitsIntegral(promoted, computed))
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                return ConstValue.Int(promoted, computed);
            }

            private ConstValue ParseUnary()
            {
                SkipSpaces();
                if (Consume("+")) return ParseUnary();
                if (Consume("-"))
                {
                    SkipSpaces();
                    if (pos < text.Length && char.IsDigit(text[pos]))
                    {
                        return ParseNumberLiteral(true);
                    }
                    ConstValue operand = ParseUnary();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (operand.Type == "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    if (operand.IsReal)
                    {
                        return ConstValue.Real(operand.Type,
                            -operand.RealValue);
                    }
                    if (operand.Type == "ulong")
                    {
                        // No unary minus operator for ulong in C#.
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    string resultType = operand.Type == "uint" ? "long"
                        : operand.Type == "char" ||
                          operand.Type == "byte" ||
                          operand.Type == "sbyte" ||
                          operand.Type == "short" ||
                          operand.Type == "ushort" ? "int"
                        : operand.Type;
                    decimal result = -operand.IntValue;
                    if (!FitsIntegral(resultType, result))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    return ConstValue.Int(resultType, result);
                }
                if (Consume("~"))
                {
                    ConstValue operand = ParseUnary();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (operand.IsReal || operand.Type == "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    string resultType = operand.Type == "char"
                        ? "int" : operand.Type;
                    decimal result;
                    if (resultType == "ulong")
                        result = ~(ulong)operand.IntValue;
                    else if (resultType == "uint")
                        result = (~(uint)operand.IntValue) & 0xFFFFFFFFUL;
                    else if (resultType == "long")
                        result = ~(long)operand.IntValue;
                    else
                        result = ~(int)operand.IntValue;
                    return ConstValue.Int(resultType, result);
                }
                if (Consume("!"))
                {
                    ConstValue operand = ParseUnary();
                    if (Status != ConstEvalStatus.Ok) return null;
                    if (operand.Type != "bool")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    return ConstValue.Bool(!operand.BoolValue);
                }
                return ParsePrimary();
            }

            private ConstValue ParseNumberLiteral(bool negative)
            {
                int start = pos;
                while (pos < text.Length &&
                       (char.IsLetterOrDigit(text[pos]) ||
                        text[pos] == '_' ||
                        (text[pos] == '.' && pos + 1 < text.Length &&
                         char.IsDigit(text[pos + 1])) ||
                        ((text[pos] == '+' || text[pos] == '-') &&
                         pos > start &&
                         (text[pos - 1] == 'e' || text[pos - 1] == 'E'))))
                {
                    pos++;
                }
                string token = text.Substring(start, pos - start);
                string suffix;
                bool isReal, isNegative;
                if (!TryParseNumericLiteral(token, out suffix, out isReal,
                        out isNegative))
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                string digits = token.Replace("_", "");
                if (suffix.Length > 0)
                    digits = digits.Substring(0, digits.Length - suffix.Length);
                if (isReal || suffix == "f" || suffix == "d" ||
                    suffix == "m")
                {
                    double magnitude;
                    if (!double.TryParse(digits, NumberStyles.Float,
                            CultureInfo.InvariantCulture, out magnitude) ||
                        double.IsNaN(magnitude) ||
                        double.IsInfinity(magnitude))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    string realType = suffix == "f" ? "float"
                        : suffix == "m" ? "decimal" : "double";
                    if (realType == "float" &&
                        magnitude > (double)float.MaxValue)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    if (realType == "decimal" &&
                        magnitude > (double)decimal.MaxValue)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    return ConstValue.Real(realType,
                        negative ? -magnitude : magnitude);
                }
                decimal magnitudeValue;
                try
                {
                    string lower = digits.ToLowerInvariant();
                    if (lower.StartsWith("0x"))
                        magnitudeValue = Convert.ToUInt64(
                            digits.Substring(2), 16);
                    else if (lower.StartsWith("0b"))
                        magnitudeValue = Convert.ToUInt64(
                            digits.Substring(2), 2);
                    else
                        magnitudeValue = decimal.Parse(digits,
                            CultureInfo.InvariantCulture);
                }
                catch (Exception)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                decimal signed = negative ? -magnitudeValue : magnitudeValue;
                string type;
                if (suffix == "ul" || suffix == "lu")
                {
                    if (negative)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    type = "ulong";
                }
                else if (suffix == "l")
                {
                    type = FitsIntegral("long", signed) ? "long" : "ulong";
                    if (negative && type == "ulong")
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                }
                else if (suffix == "u")
                {
                    if (negative)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    type = FitsIntegral("uint", signed) ? "uint" : "ulong";
                }
                else if (FitsIntegral("int", signed)) type = "int";
                else if (!negative && FitsIntegral("uint", signed))
                    type = "uint";
                else if (FitsIntegral("long", signed)) type = "long";
                else if (!negative) type = "ulong";
                else
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                if (!FitsIntegral(type, signed))
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                return ConstValue.Int(type, signed);
            }

            private bool TryParseIdentifier(out string name)
            {
                name = null;
                SkipSpaces();
                if (pos < text.Length && text[pos] == '@') pos++;
                if (pos >= text.Length ||
                    (!char.IsLetter(text[pos]) && text[pos] != '_'))
                {
                    return false;
                }
                int start = pos;
                pos++;
                while (pos < text.Length &&
                       (char.IsLetterOrDigit(text[pos]) || text[pos] == '_'))
                    pos++;
                name = text.Substring(start, pos - start);
                return true;
            }

            private ConstValue ParsePrimary()
            {
                SkipSpaces();
                if (pos >= text.Length)
                {
                    Status = ConstEvalStatus.Unknown;
                    return null;
                }
                char c = text[pos];
                if (char.IsDigit(c)) return ParseNumberLiteral(false);
                if (c == '(')
                {
                    int save = pos;
                    pos++;
                    string castName;
                    if (TryParseIdentifier(out castName))
                    {
                        // Qualified cast type, e.g. (global::Ns.Color)1.
                        string lastSegment = castName;
                        while (true)
                        {
                            int segmentSave = pos;
                            SkipSpaces();
                            if (pos < text.Length && text[pos] == '.')
                            {
                                pos++;
                                string segment;
                                if (!TryParseIdentifier(out segment)) break;
                                lastSegment = segment;
                                continue;
                            }
                            if (pos + 1 < text.Length &&
                                text[pos] == ':' && text[pos + 1] == ':')
                            {
                                pos += 2;
                                string segment;
                                if (!TryParseIdentifier(out segment)) break;
                                lastSegment = segment;
                                continue;
                            }
                            pos = segmentSave;
                            break;
                        }
                        SkipSpaces();
                        if (pos < text.Length && text[pos] == ')' &&
                            IsCastTypeName(lastSegment))
                        {
                            pos++;
                            ConstValue operand = ParseUnary();
                            if (Status != ConstEvalStatus.Ok) return null;
                            return ApplyCast(lastSegment, operand);
                        }
                    }
                    pos = save + 1;
                    ConstValue inner = ParseConditional();
                    if (Status != ConstEvalStatus.Ok) return null;
                    SkipSpaces();
                    if (pos >= text.Length || text[pos] != ')')
                    {
                        Status = ConstEvalStatus.Unknown;
                        return null;
                    }
                    pos++;
                    return inner;
                }
                string name;
                if (TryParseIdentifier(out name))
                {
                    if (name == "true") return ConstValue.Bool(true);
                    if (name == "false") return ConstValue.Bool(false);
                    if (name == "new" || name == "typeof" ||
                        name == "nameof" || name == "sizeof" ||
                        name == "default" || name == "checked" ||
                        name == "unchecked")
                    {
                        Status = constantOnly && name == "new"
                            ? ConstEvalStatus.Invalid
                            : ConstEvalStatus.Unknown;
                        return null;
                    }
                    SkipSpaces();
                    if (pos < text.Length && text[pos] == '.')
                    {
                        pos++;
                        string member;
                        if (!TryParseIdentifier(out member))
                        {
                            Status = ConstEvalStatus.Unknown;
                            return null;
                        }
                        // Longer chains are not evaluated.
                        int save = pos;
                        SkipSpaces();
                        if (pos < text.Length &&
                            (text[pos] == '.' || text[pos] == '('))
                        {
                            Status = constantOnly && text[pos] == '('
                                ? ConstEvalStatus.Invalid
                                : ConstEvalStatus.Unknown;
                            return null;
                        }
                        pos = save;
                        ConstValue qualified = resolveQualified != null
                            ? resolveQualified(name, member) : null;
                        if (qualified == null)
                            Status = ConstEvalStatus.Unknown;
                        return qualified;
                    }
                    if (pos < text.Length && text[pos] == '(')
                    {
                        Status = constantOnly
                            ? ConstEvalStatus.Invalid
                            : ConstEvalStatus.Unknown;
                        return null;
                    }
                    ConstValue resolved = resolveIdentifier != null
                        ? resolveIdentifier(name) : null;
                    if (resolved == null)
                        Status = ConstEvalStatus.Unknown;
                    return resolved;
                }
                Status = ConstEvalStatus.Unknown;
                return null;
            }

            private static bool IsCastTypeName(string name)
            {
                switch (name)
                {
                    case "byte":
                    case "sbyte":
                    case "short":
                    case "ushort":
                    case "int":
                    case "uint":
                    case "long":
                    case "ulong":
                    case "char":
                    case "float":
                    case "double":
                    case "decimal":
                    case "Byte":
                    case "SByte":
                    case "Int16":
                    case "UInt16":
                    case "Int32":
                    case "UInt32":
                    case "Int64":
                    case "UInt64":
                    case "Char":
                    case "Single":
                    case "Double":
                    case "Decimal":
                        return true;
                    default:
                        return false;
                }
            }

            private ConstValue ApplyCast(string castName, ConstValue operand)
            {
                if (operand.Type == "bool")
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                string target = TypeAliasName(castName) ?? castName;
                if (target == "float" || target == "double" ||
                    target == "decimal")
                {
                    double value = ToDouble(operand);
                    if (target == "float" && !double.IsNaN(value) &&
                        !double.IsInfinity(value) &&
                        Math.Abs(value) > (double)float.MaxValue)
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    if (target == "decimal" &&
                        (double.IsNaN(value) || double.IsInfinity(value) ||
                         Math.Abs(value) > (double)decimal.MaxValue))
                    {
                        Status = ConstEvalStatus.Invalid;
                        return null;
                    }
                    return ConstValue.Real(target, value);
                }
                if (operand.IsReal &&
                    (double.IsNaN(operand.RealValue) ||
                     double.IsInfinity(operand.RealValue) ||
                     Math.Abs(operand.RealValue) > (double)decimal.MaxValue))
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                decimal truncated = operand.IsReal
                    ? Math.Truncate((decimal)operand.RealValue)
                    : operand.IntValue;
                bool fits;
                switch (target)
                {
                    case "byte": fits = truncated >= 0 && truncated <= 255; break;
                    case "sbyte": fits = truncated >= -128 && truncated <= 127; break;
                    case "short": fits = truncated >= -32768 && truncated <= 32767; break;
                    case "ushort": fits = truncated >= 0 && truncated <= 65535; break;
                    case "char": fits = truncated >= 0 && truncated <= 65535; break;
                    default: fits = FitsIntegral(target, truncated); break;
                }
                if (!fits)
                {
                    Status = ConstEvalStatus.Invalid;
                    return null;
                }
                return ConstValue.Int(target, truncated);
            }
        }

        // Whether a constant value can be implicitly converted to the
        // target core type (implicit + implicit constant conversions).
        private static bool ConstValueFitsCore(ConstValue value, string core)
        {
            if (core == "object" || core == "dynamic") return true;
            if (value.Type == "bool") return core == "bool";
            if (core == "bool" || core == "string") return false;
            if (core == "float")
                return value.Type == "float" || !value.IsReal;
            if (core == "double")
                return value.Type == "double" || value.Type == "float" ||
                       !value.IsReal;
            if (core == "decimal")
                return value.Type == "decimal" || !value.IsReal;
            if (value.IsReal) return false;
            if (core == "char") return value.Type == "char";
            if (value.Type == core) return true;
            switch (core)
            {
                case "byte":
                case "sbyte":
                case "short":
                case "ushort":
                    return value.Type == "int" &&
                           InIntegralRange(core, value.IntValue);
                case "int":
                    return value.Type == "sbyte" || value.Type == "byte" ||
                           value.Type == "short" ||
                           value.Type == "ushort" || value.Type == "char";
                case "uint":
                    return value.Type == "byte" ||
                           value.Type == "ushort" || value.Type == "char" ||
                           (value.Type == "int" && value.IntValue >= 0);
                case "long":
                    return value.Type == "sbyte" || value.Type == "byte" ||
                           value.Type == "short" ||
                           value.Type == "ushort" || value.Type == "char" ||
                           value.Type == "int" || value.Type == "uint";
                case "ulong":
                    return value.Type == "byte" ||
                           value.Type == "ushort" || value.Type == "char" ||
                           value.Type == "uint" ||
                           ((value.Type == "int" || value.Type == "long") &&
                            value.IntValue >= 0);
                default:
                    return false;
            }
        }

        private static bool InIntegralRange(string core, decimal value)
        {
            switch (core)
            {
                case "byte": return value >= 0 && value <= 255;
                case "sbyte": return value >= -128 && value <= 127;
                case "short": return value >= -32768 && value <= 32767;
                case "ushort": return value >= 0 && value <= 65535;
                case "char": return value >= 0 && value <= 65535;
                default: return true;
            }
        }

        // ---- Member reference resolution for initializers ----

        private static List<ClassDefinition> AncestorChain(Context ctx,
            ClassDefinition cls)
        {
            List<ClassDefinition> chain = new List<ClassDefinition>();
            HashSet<ClassDefinition> visited = new HashSet<ClassDefinition>();
            List<ClassDefinition> stack = new List<ClassDefinition>();
            if (cls != null) stack.Add(cls);
            while (stack.Count > 0)
            {
                ClassDefinition node = stack[stack.Count - 1];
                stack.RemoveAt(stack.Count - 1);
                if (!visited.Add(node)) continue;
                chain.Add(node);
                List<ClassDefinition> parents = RawEdgeTargets(ctx, node, false);
                for (int i = 0; i < parents.Count; i++) stack.Add(parents[i]);
            }
            return chain;
        }

        private static string GeneratedFieldPlainName(Context ctx,
            ClassDefinition owner, FieldDefinition field)
        {
            string name = CSharpSyntax.SanitizeIdentifier(field.Name, "field");
            string access = DiagramSerializer.NormalizeAccess(
                field.Access, "private");
            string ruleAccess = ValidRuleValue(ctx, "fieldAccess", null,
                new string[]
                {
                    "public", "private", "protected", "internal",
                    "protected internal", "private protected"
                });
            if (!field.IsConst && !string.IsNullOrEmpty(ruleAccess))
                access = ruleAccess;
            string key = field.IsConst ? "naming.constant"
                : access == "private" && ctx.Rules.Has("naming.privateField")
                    ? "naming.privateField"
                    : "naming.field";
            name = ApplyNaming(ctx, key, name, owner.Name, field.Name);
            string plain = CSharpSyntax.StripAt(name);
            if (plain == CSharpSyntax.StripAt(ctx.GeneratedNameOf(owner)))
                plain = plain + "2";
            return plain;
        }

        private static string GeneratedPropertyPlainName(Context ctx,
            ClassDefinition owner, PropertyDefinition property)
        {
            string name = CSharpSyntax.SanitizeIdentifier(
                property.Name, "Property");
            name = ApplyNaming(ctx, "naming.property", name,
                owner.Name, property.Name);
            string plain = CSharpSyntax.StripAt(name);
            if (plain == CSharpSyntax.StripAt(ctx.GeneratedNameOf(owner)))
                plain = plain + "2";
            return plain;
        }

        private static FieldDefinition FindMemberField(Context ctx,
            ClassDefinition owner, string name, out ClassDefinition foundOwner)
        {
            foundOwner = null;
            if (owner == null || string.IsNullOrEmpty(name)) return null;
            string plain = CSharpSyntax.StripAt(name);
            List<ClassDefinition> chain = AncestorChain(ctx, owner);
            for (int i = 0; i < chain.Count; i++)
            {
                for (int j = 0; j < chain[i].Fields.Count; j++)
                {
                    FieldDefinition field = chain[i].Fields[j];
                    string originalPlain = CSharpSyntax.StripAt(
                        CSharpSyntax.SanitizeIdentifier(field.Name, "field"));
                    if (originalPlain == plain ||
                        GeneratedFieldPlainName(ctx, chain[i], field) == plain)
                    {
                        foundOwner = chain[i];
                        return field;
                    }
                }
            }
            return null;
        }

        private static PropertyDefinition FindMemberProperty(Context ctx,
            ClassDefinition owner, string name, out ClassDefinition foundOwner)
        {
            foundOwner = null;
            if (owner == null || string.IsNullOrEmpty(name)) return null;
            string plain = CSharpSyntax.StripAt(name);
            List<ClassDefinition> chain = AncestorChain(ctx, owner);
            for (int i = 0; i < chain.Count; i++)
            {
                for (int j = 0; j < chain[i].Properties.Count; j++)
                {
                    PropertyDefinition property = chain[i].Properties[j];
                    string originalPlain = CSharpSyntax.StripAt(
                        CSharpSyntax.SanitizeIdentifier(
                            property.Name, "Property"));
                    if (originalPlain == plain ||
                        GeneratedPropertyPlainName(ctx, chain[i], property) ==
                            plain)
                    {
                        foundOwner = chain[i];
                        return property;
                    }
                }
            }
            return null;
        }

        private static string GeneratedEnumMemberName(Context ctx,
            ClassDefinition enumClass, string memberName)
        {
            if (enumClass == null || string.IsNullOrEmpty(memberName))
                return null;
            Dictionary<string, string> map;
            if (!ctx.EnumMemberNames.TryGetValue(enumClass, out map))
                return null;
            string generated;
            return map.TryGetValue(CSharpSyntax.StripAt(memberName),
                out generated) ? generated : null;
        }

        private static ClassDefinition FindEnumClass(Context ctx, string root,
            string qualifier)
        {
            ClassDefinition candidate = FindTypeClass(ctx, root,
                ctx.CurrentNamespace,
                string.IsNullOrEmpty(qualifier) ? null : qualifier);
            if (candidate != null && candidate.Kind == ClassKind.Enum)
                return candidate;
            // Same-named non-enum may have won the generic lookup; scan
            // specifically for an enum with this name.
            string plain = CSharpSyntax.StripAt(root ?? "");
            ClassDefinition first = null;
            for (int i = 0; i < ctx.Diagram.Classes.Count; i++)
            {
                ClassDefinition cls = ctx.Diagram.Classes[i];
                if (cls.Kind != ClassKind.Enum) continue;
                string original = (cls.Name ?? "").Trim();
                string sanitizedPlain = CSharpSyntax.StripAt(
                    CSharpSyntax.SanitizeIdentifier(cls.Name, "NewClass"));
                string generatedPlain = CSharpSyntax.StripAt(
                    ctx.GeneratedNameOf(cls));
                if (original != plain && sanitizedPlain != plain &&
                    generatedPlain != plain)
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(qualifier))
                {
                    if (SanitizeNamespaceText(cls.Namespace) ==
                        SanitizeNamespaceText(qualifier))
                    {
                        return cls;
                    }
                    continue;
                }
                if (first == null) first = cls;
                if (SanitizeNamespaceText(cls.Namespace) ==
                    ctx.CurrentNamespace)
                {
                    return cls;
                }
            }
            return string.IsNullOrEmpty(qualifier) ? first : null;
        }

        // Last-resort validation for arbitrary initializer expressions.
        // Anything that cannot be verified is rejected by the caller.
        private static bool IsPlausibleExpression(Context ctx, string value,
            string stripped, string core, bool constantOnly)
        {
            string v = stripped.Trim();
            if (v.Length == 0) return false;
            if (!ScanNumericLiterals(v)) return false;
            if (v.IndexOf("//", StringComparison.Ordinal) >= 0 ||
                v.IndexOf("/*", StringComparison.Ordinal) >= 0 ||
                v.IndexOf("**", StringComparison.Ordinal) >= 0)
                return false;
            char last = v[v.Length - 1];
            if ("+-*/%&|^<>=!?:.,".IndexOf(last) >= 0) return false;
            char first = v[0];
            if ("*/%&|^<>=?:.,)".IndexOf(first) >= 0) return false;
            // Operator sequences that cannot start an operand.
            string compact = v.Replace(" ", "").Replace("\t", "");
            string[] badCompact = new string[]
            {
                "+*", "+/", "-*", "*/", "/*", "==", "!=", "&&", "||",
                "??", ":::", "..", ",,", "(,", ",)", "[,", ",]",
                "=>=>", "+++", "---"
            };
            for (int i = 0; i < badCompact.Length; i++)
            {
                // ==, !=, &&, ||, ?? are valid operators.
                if (badCompact[i] == "==" || badCompact[i] == "!=" ||
                    badCompact[i] == "&&" || badCompact[i] == "||" ||
                    badCompact[i] == "??")
                {
                    continue;
                }
                if (compact.IndexOf(badCompact[i], StringComparison.Ordinal) >= 0)
                    return false;
            }
            // A single bare identifier must resolve to a member of the
            // current type (including inherited members). In a constant
            // context only const fields qualify; a static field or
            // property is not a constant. Bare text is not an expression.
            if (IsBareIdentifier(v))
            {
                string name = CSharpSyntax.StripAt(v);
                if (CSharpSyntax.IsKeyword(name)) return false;
                ClassDefinition owner;
                FieldDefinition field = FindMemberField(ctx,
                    ctx.CurrentClass, name, out owner);
                if (field != null)
                {
                    return constantOnly
                        ? field.IsConst
                        : field.IsConst || field.IsStatic;
                }
                PropertyDefinition property = FindMemberProperty(ctx,
                    ctx.CurrentClass, name, out owner);
                if (property != null)
                {
                    return !constantOnly && property.IsStatic;
                }
                return false;
            }
            // A dotted chain whose root is a lowercase unknown name is
            // most likely bare text, not a member reference.
            int dot = v.IndexOf('.');
            if (dot > 0 && v.IndexOf('(') < 0 &&
                IsBareIdentifier(v.Substring(0, dot).Trim()))
            {
                string root = CSharpSyntax.StripAt(
                    v.Substring(0, dot).Trim());
                if (root.Length > 0 && char.IsLower(root[0]) &&
                    FindTypeClass(ctx, root, ctx.CurrentNamespace, null) == null &&
                    root != "string" && root != "int" && root != "float" &&
                    root != "double" && root != "decimal" && root != "bool" &&
                    root != "char" && root != "long" && root != "uint" &&
                    root != "ulong" && root != "byte" && root != "object")
                {
                    return false;
                }
            }
            return true;
        }

        private static bool IsBareIdentifier(string value)
        {
            string v = value.Trim();
            if (v.StartsWith("@")) v = v.Substring(1);
            if (v.Length == 0) return false;
            if (!char.IsLetter(v[0]) && v[0] != '_') return false;
            for (int i = 1; i < v.Length; i++)
            {
                if (!char.IsLetterOrDigit(v[i]) && v[i] != '_') return false;
            }
            return true;
        }

        // Resolves a bare identifier in a constant expression to the
        // value of a const field of the current type (or an ancestor).
        private static ConstValue ResolveConstIdentifier(Context ctx,
            string name, HashSet<FieldDefinition> visiting)
        {
            ClassDefinition owner;
            FieldDefinition field = FindMemberField(ctx, ctx.CurrentClass,
                name, out owner);
            if (field == null || !field.IsConst) return null;
            return ConstFieldValue(ctx, owner, field, visiting);
        }

        private static ConstValue ConstFieldValue(Context ctx,
            ClassDefinition owner, FieldDefinition field,
            HashSet<FieldDefinition> visiting)
        {
            if (field == null || !field.IsConst) return null;
            if (!visiting.Add(field)) return null;
            try
            {
                string raw = (field.DefaultValue ?? "").Trim();
                if (raw.Length == 0) return null;
                string stripped = StripLiterals(raw);
                if (stripped == null) return null;
                ClassDefinition saved = ctx.CurrentClass;
                string savedNs = ctx.CurrentNamespace;
                ctx.CurrentClass = owner;
                ctx.CurrentNamespace = SanitizeNamespaceText(owner.Namespace);
                try
                {
                    ConstExprParser parser = new ConstExprParser(stripped,
                        delegate (string n)
                        {
                            return ResolveConstIdentifier(ctx, n, visiting);
                        },
                        delegate (string root, string member)
                        {
                            return ResolveQualifiedConst(ctx, root, member,
                                visiting);
                        },
                        true);
                    ConstValue value = parser.ParseAll();
                    if (parser.Status != ConstEvalStatus.Ok || value == null)
                        return null;
                    bool nullable;
                    string core = CoreTypeName(
                        CSharpSyntax.NormalizeType(field.Type, false) ??
                            field.Type,
                        out nullable);
                    if (IsNumericType(core) || core == "char")
                    {
                        if (!ConstValueFitsCore(value, core)) return null;
                        if (!value.IsReal)
                            return ConstValue.Int(core, value.IntValue);
                        return ConstValue.Real(core, value.RealValue);
                    }
                    if (core == "bool" && value.Type == "bool") return value;
                    return null;
                }
                finally
                {
                    ctx.CurrentClass = saved;
                    ctx.CurrentNamespace = savedNs;
                }
            }
            finally
            {
                visiting.Remove(field);
            }
        }

        private static ConstValue ResolveQualifiedConst(Context ctx,
            string root, string member, HashSet<FieldDefinition> visiting)
        {
            switch (root)
            {
                case "Math":
                    if (member == "PI") return ConstValue.Real("double", Math.PI);
                    if (member == "E") return ConstValue.Real("double", Math.E);
                    return null;
                case "Mathf":
                    if (member == "PI")
                        return ConstValue.Real("float", (double)(float)Math.PI);
                    if (member == "Infinity")
                        return ConstValue.Real("float", double.PositiveInfinity);
                    if (member == "NegativeInfinity")
                        return ConstValue.Real("float", double.NegativeInfinity);
                    if (member == "Deg2Rad")
                        return ConstValue.Real("float", Math.PI / 180.0);
                    if (member == "Rad2Deg")
                        return ConstValue.Real("float", 180.0 / Math.PI);
                    if (member == "Epsilon")
                        return ConstValue.Real("float", 1.17549435E-38);
                    return null;
                case "float":
                case "Single":
                    if (member == "PositiveInfinity")
                        return ConstValue.Real("float", double.PositiveInfinity);
                    if (member == "NegativeInfinity")
                        return ConstValue.Real("float", double.NegativeInfinity);
                    if (member == "NaN")
                        return ConstValue.Real("float", double.NaN);
                    if (member == "MaxValue")
                        return ConstValue.Real("float", (double)float.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Real("float", (double)float.MinValue);
                    if (member == "Epsilon")
                        return ConstValue.Real("float", 1.401298464324817E-45);
                    return null;
                case "double":
                case "Double":
                    if (member == "PositiveInfinity")
                        return ConstValue.Real("double", double.PositiveInfinity);
                    if (member == "NegativeInfinity")
                        return ConstValue.Real("double", double.NegativeInfinity);
                    if (member == "NaN")
                        return ConstValue.Real("double", double.NaN);
                    if (member == "MaxValue")
                        return ConstValue.Real("double", double.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Real("double", double.MinValue);
                    if (member == "Epsilon")
                        return ConstValue.Real("double", 4.94065645841247E-324);
                    return null;
                case "int":
                case "Int32":
                    if (member == "MaxValue")
                        return ConstValue.Int("int", int.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Int("int", int.MinValue);
                    return null;
                case "uint":
                case "UInt32":
                    if (member == "MaxValue")
                        return ConstValue.Int("uint", uint.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Int("uint", 0);
                    return null;
                case "long":
                case "Int64":
                    if (member == "MaxValue")
                        return ConstValue.Int("long", long.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Int("long", long.MinValue);
                    return null;
                case "ulong":
                case "UInt64":
                    if (member == "MaxValue")
                        return ConstValue.Int("ulong",
                            18446744073709551615m);
                    if (member == "MinValue")
                        return ConstValue.Int("ulong", 0);
                    return null;
                case "byte":
                case "Byte":
                    if (member == "MaxValue") return ConstValue.Int("int", 255);
                    if (member == "MinValue") return ConstValue.Int("int", 0);
                    return null;
                case "sbyte":
                case "SByte":
                    if (member == "MaxValue") return ConstValue.Int("int", 127);
                    if (member == "MinValue") return ConstValue.Int("int", -128);
                    return null;
                case "short":
                case "Int16":
                    if (member == "MaxValue")
                        return ConstValue.Int("int", short.MaxValue);
                    if (member == "MinValue")
                        return ConstValue.Int("int", short.MinValue);
                    return null;
                case "ushort":
                case "UInt16":
                    if (member == "MaxValue")
                        return ConstValue.Int("int", ushort.MaxValue);
                    if (member == "MinValue") return ConstValue.Int("int", 0);
                    return null;
                case "char":
                case "Char":
                    if (member == "MaxValue")
                        return ConstValue.Int("char", 65535);
                    if (member == "MinValue")
                        return ConstValue.Int("char", 0);
                    return null;
            }
            ClassDefinition ownerClass = FindTypeClass(ctx, root,
                ctx.CurrentNamespace, null);
            if (ownerClass == null) return null;
            ClassDefinition foundOwner;
            FieldDefinition field = FindMemberField(ctx, ownerClass, member,
                out foundOwner);
            if (field == null || !field.IsConst) return null;
            return ConstFieldValue(ctx, foundOwner, field, visiting);
        }

        private static bool ContainsWord(string text, string word)
        {
            int i = 0;
            while (i < text.Length)
            {
                if (char.IsLetter(text[i]) || text[i] == '_')
                {
                    int start = i;
                    while (i < text.Length &&
                           (char.IsLetterOrDigit(text[i]) || text[i] == '_'))
                        i++;
                    if (text.Substring(start, i - start) == word) return true;
                }
                else
                {
                    i++;
                }
            }
            return false;
        }

        private static bool ContainsAssignment(string stripped)
        {
            for (int i = 0; i < stripped.Length; i++)
            {
                if (stripped[i] != '=') continue;
                char prev = i > 0 ? stripped[i - 1] : '\0';
                char next = i + 1 < stripped.Length ? stripped[i + 1] : '\0';
                if (next == '=' || next == '>') continue;
                if (prev == '=' || prev == '!' || prev == '<' ||
                    prev == '>' || prev == '+' || prev == '-' ||
                    prev == '*' || prev == '/' || prev == '%' ||
                    prev == '&' || prev == '|' || prev == '^')
                {
                    // Compound assignment (+= etc.) is still assignment.
                    if (prev == '=' || prev == '!' || prev == '<' ||
                        prev == '>')
                    {
                        continue;
                    }
                    return true;
                }
                return true;
            }
            return false;
        }

        // Rewrites diagram-type and member references inside an
        // initializer expression so they follow renames/qualification.
        // Sets invalid when a reference is provably not usable here
        // (instance member, or non-const member in a constant context).
        private static string RewriteInitializerReferences(Context ctx,
            string value, bool constantOnly, out bool invalid)
        {
            invalid = false;
            StringBuilder sb = new StringBuilder();
            int i = 0;
            while (i < value.Length)
            {
                char c = value[i];
                // Skip string/char literals verbatim.
                if (c == '"' || c == '\'' ||
                    (c == '@' && i + 1 < value.Length && value[i + 1] == '"') ||
                    (c == '$' && i + 1 < value.Length &&
                     (value[i + 1] == '"' ||
                      (value[i + 1] == '@' && i + 2 < value.Length &&
                       value[i + 2] == '"'))))
                {
                    int start = i;
                    bool verbatim = c == '@' ||
                        (c == '$' && i + 1 < value.Length &&
                         value[i + 1] == '@');
                    int quote = value.IndexOf(c == '\'' ? '\'' : '"', i);
                    if (quote < 0)
                    {
                        sb.Append(value.Substring(start));
                        i = value.Length;
                        break;
                    }
                    char quoteChar = value[quote];
                    int j = quote + 1;
                    while (j < value.Length)
                    {
                        if (verbatim && value[j] == '"' &&
                            j + 1 < value.Length && value[j + 1] == '"')
                        {
                            j += 2;
                            continue;
                        }
                        if (!verbatim && value[j] == '\\')
                        {
                            j += 2;
                            continue;
                        }
                        if (value[j] == quoteChar)
                        {
                            j++;
                            break;
                        }
                        j++;
                    }
                    sb.Append(value.Substring(start, j - start));
                    i = j;
                    continue;
                }
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    int start = i;
                    List<string> segments = new List<string>();
                    List<string> separators = new List<string>();
                    while (true)
                    {
                        if (i < value.Length && value[i] == '@') i++;
                        int segStart = i;
                        while (i < value.Length &&
                               (char.IsLetterOrDigit(value[i]) ||
                                value[i] == '_'))
                        {
                            i++;
                        }
                        if (i == segStart) break;
                        segments.Add(value.Substring(segStart, i - segStart));
                        int save = i;
                        while (i < value.Length &&
                               (value[i] == ' ' || value[i] == '\t')) i++;
                        string separator = null;
                        if (i + 1 < value.Length && value[i] == ':' &&
                            value[i + 1] == ':')
                        {
                            separator = "::";
                            i += 2;
                        }
                        else if (i < value.Length && value[i] == '.')
                        {
                            separator = ".";
                            i++;
                        }
                        if (separator == null)
                        {
                            i = save;
                            break;
                        }
                        while (i < value.Length &&
                               (value[i] == ' ' || value[i] == '\t')) i++;
                        if (i >= value.Length ||
                            !(char.IsLetter(value[i]) || value[i] == '_' ||
                              value[i] == '@'))
                        {
                            i = save;
                            break;
                        }
                        separators.Add(separator);
                    }
                    string originalText = value.Substring(start, i - start);
                    if (segments.Count == 0)
                    {
                        sb.Append(c);
                        i = start + 1;
                        continue;
                    }
                    string replacement = RewriteReferenceChain(ctx, segments,
                        separators, constantOnly, ref invalid);
                    sb.Append(replacement ?? originalText);
                    continue;
                }
                sb.Append(c);
                i++;
            }
            return sb.ToString();
        }

        private static string RewriteReferenceChain(Context ctx,
            List<string> segments, List<string> separators,
            bool constantOnly, ref bool invalid)
        {
            if (segments.Count == 1)
            {
                string name = segments[0];
                if (CSharpSyntax.IsKeyword(name) || name == "true" ||
                    name == "false" || name == "null" || name == "default" ||
                    name == "nameof" || name == "sizeof" ||
                    name == "typeof" || name == "new" ||
                    name == "checked" || name == "unchecked")
                {
                    return null;
                }
                ClassDefinition owner;
                FieldDefinition field = FindMemberField(ctx,
                    ctx.CurrentClass, name, out owner);
                if (field != null)
                {
                    if (constantOnly && !field.IsConst) invalid = true;
                    if (!field.IsConst && !field.IsStatic) invalid = true;
                    return CSharpSyntax.SanitizeIdentifier(
                        GeneratedFieldPlainName(ctx, owner, field), name);
                }
                PropertyDefinition property = FindMemberProperty(ctx,
                    ctx.CurrentClass, name, out owner);
                if (property != null)
                {
                    if (constantOnly || !property.IsStatic) invalid = true;
                    return CSharpSyntax.SanitizeIdentifier(
                        GeneratedPropertyPlainName(ctx, owner, property),
                        name);
                }
                ClassDefinition typeClass = FindTypeClass(ctx, name,
                    ctx.CurrentNamespace, null);
                if (typeClass != null)
                    return QualifiedGeneratedName(ctx, typeClass);
                if (name == "Random" &&
                    FindReferenceClass(ctx, name) == null)
                {
                    return ctx.UnityMode
                        ? "global::UnityEngine.Random"
                        : "global::System.Random";
                }
                return null;
            }

            bool isGlobal = segments[0] == "global" && separators[0] == "::";
            int firstIndex = isGlobal ? 1 : 0;
            // Namespace.Type.Member form.
            if (segments.Count - firstIndex >= 3)
            {
                List<string> qualifierParts = new List<string>();
                for (int k = firstIndex; k < segments.Count - 2; k++)
                    qualifierParts.Add(segments[k]);
                string qualifier = string.Join(".", qualifierParts.ToArray());
                ClassDefinition qualifiedClass = FindTypeClass(ctx,
                    segments[segments.Count - 2], ctx.CurrentNamespace,
                    qualifier);
                if (qualifiedClass != null)
                {
                    return RewriteQualifiedMember(ctx, qualifiedClass,
                        segments[segments.Count - 1], constantOnly,
                        ref invalid);
                }
                if (isGlobal) return null;
            }
            // Type.Member form.
            ClassDefinition rootClass = FindTypeClass(ctx, segments[firstIndex],
                ctx.CurrentNamespace, null);
            if (rootClass != null && segments.Count - firstIndex == 2)
            {
                return RewriteQualifiedMember(ctx, rootClass,
                    segments[firstIndex + 1], constantOnly, ref invalid);
            }
            if (rootClass != null && segments.Count - firstIndex > 2)
            {
                // Type.Nested.Member: qualify the root type, keep rest.
                StringBuilder sb = new StringBuilder();
                sb.Append(QualifiedGeneratedName(ctx, rootClass));
                for (int k = firstIndex + 1; k < segments.Count; k++)
                    sb.Append('.').Append(segments[k]);
                return sb.ToString();
            }
            if (segments[firstIndex] == "Random" &&
                FindReferenceClass(ctx, "Random") == null)
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(ctx.UnityMode
                    ? "global::UnityEngine.Random"
                    : "global::System.Random");
                for (int k = firstIndex + 1; k < segments.Count; k++)
                    sb.Append('.').Append(segments[k]);
                return sb.ToString();
            }
            return null;
        }

        private static string RewriteQualifiedMember(Context ctx,
            ClassDefinition ownerClass, string memberName,
            bool constantOnly, ref bool invalid)
        {
            string qualified = QualifiedGeneratedName(ctx, ownerClass);
            if (ownerClass.Kind == ClassKind.Enum)
            {
                string generatedMember = GeneratedEnumMemberName(ctx,
                    ownerClass, memberName);
                if (generatedMember == null)
                {
                    invalid = true;
                    return qualified + "." + memberName;
                }
                return qualified + "." + generatedMember;
            }
            ClassDefinition foundOwner;
            FieldDefinition field = FindMemberField(ctx, ownerClass,
                memberName, out foundOwner);
            if (field != null)
            {
                if (constantOnly && !field.IsConst) invalid = true;
                if (!field.IsConst && !field.IsStatic) invalid = true;
                return qualified + "." + CSharpSyntax.SanitizeIdentifier(
                    GeneratedFieldPlainName(ctx, foundOwner, field),
                    memberName);
            }
            PropertyDefinition property = FindMemberProperty(ctx, ownerClass,
                memberName, out foundOwner);
            if (property != null)
            {
                if (constantOnly || !property.IsStatic) invalid = true;
                return qualified + "." + CSharpSyntax.SanitizeIdentifier(
                    GeneratedPropertyPlainName(ctx, foundOwner, property),
                    memberName);
            }
            // Unknown member of a known type (nested type etc.): qualify
            // the type and keep the member name as written.
            return qualified + "." + memberName;
        }

        private static bool IsDefaultCompatible(Context ctx,
            string innerNormalized, string core, bool isNullable, string type)
        {
            if (core == "object" || core == "dynamic") return true;
            bool innerNullable;
            string innerCore = CoreTypeName(innerNormalized,
                out innerNullable);
            string innerRoot, innerQualifier, innerGeneric;
            RootAndQualifier(innerNormalized,
                out innerRoot, out innerQualifier, out innerGeneric);
            // Enum types may be written by original or generated name.
            ClassDefinition innerEnum = FindEnumClass(ctx, innerRoot,
                innerQualifier);
            if (innerEnum != null)
            {
                string generatedPlain = CSharpSyntax.StripAt(
                    ctx.GeneratedNameOf(innerEnum));
                if (generatedPlain != core) return false;
                return !innerNullable || isNullable;
            }
            if (innerCore == core)
            {
                return !innerNullable || isNullable;
            }
            if (innerNullable) return false;
            // Numeric implicit conversions.
            string[] order = new string[]
            {
                "sbyte", "byte", "short", "ushort", "char", "int",
                "uint", "long", "ulong", "float", "double", "decimal"
            };
            int innerIndex = Array.IndexOf(order, innerCore);
            int coreIndex = Array.IndexOf(order, core);
            if (innerIndex >= 0 && coreIndex >= 0)
            {
                if (core == "char") return false;
                if (core == "decimal")
                    return innerCore != "float" && innerCore != "double";
                if (innerCore == "decimal") return false;
                // Widening only, with the usual signed/unsigned rules.
                switch (innerCore)
                {
                    case "sbyte":
                        return core == "short" || core == "int" ||
                               core == "long" || core == "float" ||
                               core == "double";
                    case "byte":
                        return core != "sbyte" && core != "char";
                    case "short":
                        return core == "int" || core == "long" ||
                               core == "float" || core == "double";
                    case "ushort":
                    case "char":
                        return core == "int" || core == "uint" ||
                               core == "long" || core == "ulong" ||
                               core == "float" || core == "double";
                    case "int":
                        return core == "long" || core == "float" ||
                               core == "double";
                    case "uint":
                        return core == "long" || core == "ulong" ||
                               core == "float" || core == "double";
                    case "long":
                    case "ulong":
                        return core == "float" || core == "double";
                    case "float":
                        return core == "double";
                    default:
                        return false;
                }
            }
            return false;
        }

        // Rebuilds an enum initializer (member reference, flag
        // combination, cast) following renames and qualification,
        // tracking whether each sub-expression is enum-typed or
        // int-typed. A bare int expression (1 | 2, -1,
        // (int)Color.Red, Color.Red - Color.Blue) does not convert
        // implicitly to an enum and is rejected; only an enum-typed
        // expression or the constant 0 is accepted. Returns null
        // when the expression cannot be verified.
        private sealed class EnumExprNode
        {
            public string Text;
            public string Kind; // "enum", "int" or "real"
            public bool HasValue;
            public decimal Value;
        }

        private sealed class EnumExprRewriter
        {
            private readonly Context ctx;
            private readonly ClassDefinition enumClass;
            private readonly string externalRoot;
            private readonly string text;
            private int pos;
            public bool Failed;

            public EnumExprRewriter(Context ctx,
                ClassDefinition enumClass, string externalRoot,
                string text)
            {
                this.ctx = ctx;
                this.enumClass = enumClass;
                this.externalRoot = externalRoot;
                this.text = text ?? "";
            }

            public string Parse()
            {
                EnumExprNode node = ParseBitwiseOr();
                SkipSpaces();
                if (Failed || node == null || pos < text.Length)
                    return null;
                if (node.Kind != "enum" &&
                    !(node.Kind == "int" && node.HasValue &&
                      node.Value == 0))
                {
                    return null;
                }
                string result = node.Text.Trim();
                return result.Length > 0 ? result : null;
            }

            private void SkipSpaces()
            {
                while (pos < text.Length &&
                       (text[pos] == ' ' || text[pos] == '\t')) pos++;
            }

            private bool Consume(string token)
            {
                SkipSpaces();
                if (pos + token.Length <= text.Length &&
                    text.Substring(pos, token.Length) == token)
                {
                    if (token.Length == 1 && pos + 1 < text.Length)
                    {
                        string two = text.Substring(pos, 2);
                        if (two == "<<" || two == ">>" || two == "==" ||
                            two == "!=" || two == "<=" || two == ">=")
                        {
                            return false;
                        }
                    }
                    pos += token.Length;
                    return true;
                }
                return false;
            }

            private EnumExprNode Combine(EnumExprNode left,
                EnumExprNode right, string op, string kind)
            {
                EnumExprNode node = new EnumExprNode();
                node.Text = left.Text + " " + op + " " + right.Text;
                node.Kind = kind;
                if (left.HasValue && right.HasValue && kind == "int")
                {
                    try
                    {
                        decimal value;
                        switch (op)
                        {
                            case "|":
                                value = (long)left.Value |
                                        (long)right.Value;
                                break;
                            case "&":
                                value = (long)left.Value &
                                        (long)right.Value;
                                break;
                            case "^":
                                value = (long)left.Value ^
                                        (long)right.Value;
                                break;
                            case "+": value = left.Value + right.Value; break;
                            case "-": value = left.Value - right.Value; break;
                            case "*": value = left.Value * right.Value; break;
                            case "/":
                                if (right.Value == 0)
                                {
                                    Failed = true;
                                    return null;
                                }
                                value = Math.Truncate(
                                    left.Value / right.Value);
                                break;
                            case "%":
                                if (right.Value == 0)
                                {
                                    Failed = true;
                                    return null;
                                }
                                value = left.Value -
                                    Math.Truncate(left.Value /
                                                  right.Value) *
                                    right.Value;
                                break;
                            case "<<":
                                value = (long)left.Value <<
                                    (int)(right.Value % 32);
                                break;
                            case ">>":
                                value = (long)left.Value >>
                                    (int)(right.Value % 32);
                                break;
                            default: value = 0; break;
                        }
                        if (value >= int.MinValue &&
                            value <= int.MaxValue)
                        {
                            node.HasValue = true;
                            node.Value = value;
                        }
                    }
                    catch (Exception)
                    {
                        Failed = true;
                        return null;
                    }
                }
                return node;
            }

            private EnumExprNode ParseBitwiseOr()
            {
                EnumExprNode left = ParseBitwiseXor();
                while (!Failed && Consume("|"))
                {
                    EnumExprNode right = ParseBitwiseXor();
                    if (Failed || left == null || right == null)
                        return null;
                    if (left.Kind == "enum" && right.Kind == "enum")
                        left = Combine(left, right, "|", "enum");
                    else if (left.Kind == "int" && right.Kind == "int")
                        left = Combine(left, right, "|", "int");
                    else
                    {
                        Failed = true;
                        return null;
                    }
                }
                return left;
            }

            private EnumExprNode ParseBitwiseXor()
            {
                EnumExprNode left = ParseBitwiseAnd();
                while (!Failed && Consume("^"))
                {
                    EnumExprNode right = ParseBitwiseAnd();
                    if (Failed || left == null || right == null)
                        return null;
                    if (left.Kind == "enum" && right.Kind == "enum")
                        left = Combine(left, right, "^", "enum");
                    else if (left.Kind == "int" && right.Kind == "int")
                        left = Combine(left, right, "^", "int");
                    else
                    {
                        Failed = true;
                        return null;
                    }
                }
                return left;
            }

            private EnumExprNode ParseBitwiseAnd()
            {
                EnumExprNode left = ParseAdditive();
                while (!Failed && Consume("&"))
                {
                    EnumExprNode right = ParseAdditive();
                    if (Failed || left == null || right == null)
                        return null;
                    if (left.Kind == "enum" && right.Kind == "enum")
                        left = Combine(left, right, "&", "enum");
                    else if (left.Kind == "int" && right.Kind == "int")
                        left = Combine(left, right, "&", "int");
                    else
                    {
                        Failed = true;
                        return null;
                    }
                }
                return left;
            }

            private EnumExprNode ParseAdditive()
            {
                EnumExprNode left = ParseMultiplicative();
                while (!Failed)
                {
                    string op = null;
                    if (Consume("+")) op = "+";
                    else if (Consume("-")) op = "-";
                    else break;
                    EnumExprNode right = ParseMultiplicative();
                    if (Failed || left == null || right == null)
                        return null;
                    string kind;
                    if (left.Kind == "enum" && right.Kind == "int")
                        kind = "enum";
                    else if (left.Kind == "int" && right.Kind == "enum" &&
                             op == "+")
                        kind = "enum";
                    else if (left.Kind == "enum" &&
                             right.Kind == "enum" && op == "-")
                        kind = "int";
                    else if (left.Kind == "int" && right.Kind == "int")
                        kind = "int";
                    else if ((left.Kind == "real" ||
                              right.Kind == "real") &&
                             left.Kind != "enum" && right.Kind != "enum")
                        kind = "real";
                    else
                    {
                        Failed = true;
                        return null;
                    }
                    left = Combine(left, right, op, kind);
                }
                return left;
            }

            private EnumExprNode ParseMultiplicative()
            {
                EnumExprNode left = ParseUnary();
                while (!Failed)
                {
                    string op = null;
                    if (Consume("<<")) op = "<<";
                    else if (Consume(">>")) op = ">>";
                    else if (Consume("*")) op = "*";
                    else if (Consume("/")) op = "/";
                    else if (Consume("%")) op = "%";
                    else break;
                    EnumExprNode right = ParseUnary();
                    if (Failed || left == null || right == null)
                        return null;
                    if (left.Kind == "enum" || right.Kind == "enum")
                    {
                        Failed = true;
                        return null;
                    }
                    string kind = left.Kind == "real" ||
                        right.Kind == "real" ? "real" : "int";
                    if ((op == "<<" || op == ">>") && kind != "int")
                    {
                        Failed = true;
                        return null;
                    }
                    left = Combine(left, right, op, kind);
                }
                return left;
            }

            private bool TryParseChain(out List<string> segments,
                out List<string> separators, out string originalText)
            {
                segments = new List<string>();
                separators = new List<string>();
                originalText = null;
                SkipSpaces();
                int start = pos;
                while (true)
                {
                    if (pos < text.Length && text[pos] == '@') pos++;
                    int segStart = pos;
                    while (pos < text.Length &&
                           (char.IsLetterOrDigit(text[pos]) ||
                            text[pos] == '_'))
                    {
                        pos++;
                    }
                    if (pos == segStart) return false;
                    segments.Add(text.Substring(segStart, pos - segStart));
                    int save = pos;
                    while (pos < text.Length &&
                           (text[pos] == ' ' || text[pos] == '\t')) pos++;
                    string separator = null;
                    if (pos + 1 < text.Length && text[pos] == ':' &&
                        text[pos + 1] == ':')
                    {
                        separator = "::";
                        pos += 2;
                    }
                    else if (pos < text.Length && text[pos] == '.')
                    {
                        separator = ".";
                        pos++;
                    }
                    if (separator == null)
                    {
                        pos = save;
                        break;
                    }
                    while (pos < text.Length &&
                           (text[pos] == ' ' || text[pos] == '\t')) pos++;
                    if (pos >= text.Length ||
                        !(char.IsLetter(text[pos]) || text[pos] == '_' ||
                          text[pos] == '@'))
                    {
                        pos = save;
                        break;
                    }
                    separators.Add(separator);
                }
                originalText = text.Substring(start, pos - start);
                return segments.Count > 0;
            }

            private EnumExprNode ParseUnary()
            {
                SkipSpaces();
                if (Consume("~"))
                {
                    EnumExprNode operand = ParseUnary();
                    if (Failed || operand == null) return null;
                    if (operand.Kind == "real")
                    {
                        Failed = true;
                        return null;
                    }
                    EnumExprNode node = new EnumExprNode();
                    node.Text = "~" + operand.Text;
                    node.Kind = operand.Kind;
                    if (operand.HasValue && operand.Kind == "int")
                    {
                        node.HasValue = true;
                        node.Value = ~(long)operand.Value;
                    }
                    return node;
                }
                if (Consume("+") || Consume("-"))
                {
                    bool negative = text[pos - 1] == '-';
                    EnumExprNode operand = ParseUnary();
                    if (Failed || operand == null) return null;
                    if (operand.Kind == "enum")
                    {
                        Failed = true;
                        return null;
                    }
                    EnumExprNode node = new EnumExprNode();
                    node.Text = (negative ? "-" : "+") + operand.Text;
                    node.Kind = operand.Kind;
                    if (operand.HasValue)
                    {
                        node.HasValue = true;
                        node.Value = negative
                            ? -operand.Value : operand.Value;
                    }
                    return node;
                }
                if (pos < text.Length && text[pos] == '(')
                {
                    int save = pos;
                    pos++;
                    List<string> segments;
                    List<string> separators;
                    string chainText;
                    if (TryParseChain(out segments, out separators,
                            out chainText))
                    {
                        SkipSpaces();
                        if (pos < text.Length && text[pos] == ')')
                        {
                            string castRoot = segments[segments.Count - 1];
                            bool isGlobal = segments.Count > 1 &&
                                segments[0] == "global" &&
                                separators[0] == "::";
                            int firstIndex = isGlobal ? 1 : 0;
                            List<string> qualifierParts =
                                new List<string>();
                            for (int k = firstIndex;
                                 k < segments.Count - 1; k++)
                            {
                                qualifierParts.Add(segments[k]);
                            }
                            string qualifier = string.Join(".",
                                qualifierParts.ToArray());
                            ClassDefinition castEnum = enumClass != null
                                ? FindEnumClass(ctx, castRoot, qualifier)
                                : null;
                            bool matchesEnum = enumClass != null
                                ? castEnum != null &&
                                  object.ReferenceEquals(castEnum,
                                      enumClass)
                                : castRoot == externalRoot;
                            bool numericCast =
                                IsNumericType(CoreTypeName(chainText,
                                    out bool ignoredNullable)) ||
                                CoreTypeName(chainText,
                                    out ignoredNullable) == "char";
                            if (matchesEnum || numericCast)
                            {
                                pos++;
                                EnumExprNode operand = ParseUnary();
                                if (Failed || operand == null)
                                    return null;
                                EnumExprNode node = new EnumExprNode();
                                if (matchesEnum)
                                {
                                    string castText = enumClass != null
                                        ? QualifiedGeneratedName(ctx,
                                            enumClass)
                                        : chainText;
                                    node.Text = "(" + castText + ")" +
                                        operand.Text;
                                    node.Kind = "enum";
                                }
                                else
                                {
                                    node.Text = "(" + chainText + ")" +
                                        operand.Text;
                                    string core = CoreTypeName(chainText,
                                        out ignoredNullable);
                                    node.Kind = core == "float" ||
                                        core == "double" ||
                                        core == "decimal"
                                        ? "real" : "int";
                                    if (operand.HasValue &&
                                        node.Kind == "int" &&
                                        operand.Value >= int.MinValue &&
                                        operand.Value <= int.MaxValue)
                                    {
                                        node.HasValue = true;
                                        node.Value = Math.Truncate(
                                            operand.Value);
                                    }
                                }
                                return node;
                            }
                        }
                    }
                    pos = save + 1;
                    EnumExprNode inner = ParseBitwiseOr();
                    if (Failed || inner == null) return null;
                    SkipSpaces();
                    if (pos >= text.Length || text[pos] != ')')
                    {
                        Failed = true;
                        return null;
                    }
                    pos++;
                    EnumExprNode paren = new EnumExprNode();
                    paren.Text = "(" + inner.Text + ")";
                    paren.Kind = inner.Kind;
                    paren.HasValue = inner.HasValue;
                    paren.Value = inner.Value;
                    return paren;
                }
                return ParsePrimary();
            }

            private EnumExprNode ParsePrimary()
            {
                SkipSpaces();
                if (pos >= text.Length)
                {
                    Failed = true;
                    return null;
                }
                char c = text[pos];
                if (char.IsDigit(c))
                {
                    int start = pos;
                    while (pos < text.Length &&
                           (char.IsLetterOrDigit(text[pos]) ||
                            text[pos] == '_' ||
                            (text[pos] == '.' &&
                             pos + 1 < text.Length &&
                             char.IsDigit(text[pos + 1]))))
                    {
                        pos++;
                    }
                    string token = text.Substring(start, pos - start);
                    string suffix;
                    bool isReal, isNegative;
                    if (!TryParseNumericLiteral(token, out suffix,
                            out isReal, out isNegative) ||
                        suffix.Length > 0)
                    {
                        Failed = true;
                        return null;
                    }
                    EnumExprNode node = new EnumExprNode();
                    node.Text = token;
                    node.Kind = isReal ? "real" : "int";
                    if (!isReal && NumericLiteralFits(token, "int"))
                    {
                        string digits = token.Replace("_", "")
                            .ToLowerInvariant();
                        try
                        {
                            node.Value = digits.StartsWith("0x")
                                ? Convert.ToUInt64(
                                    digits.Substring(2), 16)
                                : digits.StartsWith("0b")
                                    ? Convert.ToUInt64(
                                        digits.Substring(2), 2)
                                    : decimal.Parse(digits,
                                        CultureInfo.InvariantCulture);
                            node.HasValue = true;
                        }
                        catch (Exception)
                        {
                            Failed = true;
                            return null;
                        }
                    }
                    return node;
                }
                if (char.IsLetter(c) || c == '_' || c == '@')
                {
                    List<string> segments;
                    List<string> separators;
                    string originalText;
                    if (!TryParseChain(out segments, out separators,
                            out originalText))
                    {
                        Failed = true;
                        return null;
                    }
                    if (segments.Count == 1)
                    {
                        // A const field of this enum type is usable.
                        ClassDefinition owner;
                        FieldDefinition field = FindMemberField(ctx,
                            ctx.CurrentClass, segments[0], out owner);
                        if (field != null && field.IsConst)
                        {
                            bool nullable;
                            string fieldCore = CoreTypeName(
                                CSharpSyntax.NormalizeType(field.Type,
                                    false) ?? field.Type, out nullable);
                            string enumPlain = enumClass != null
                                ? CSharpSyntax.StripAt(
                                    ctx.GeneratedNameOf(enumClass))
                                : externalRoot;
                            if (!nullable && fieldCore == enumPlain)
                            {
                                EnumExprNode node = new EnumExprNode();
                                node.Text = CSharpSyntax
                                    .SanitizeIdentifier(
                                        GeneratedFieldPlainName(ctx,
                                            owner, field), segments[0]);
                                node.Kind = "enum";
                                return node;
                            }
                        }
                        Failed = true;
                        return null;
                    }
                    string memberName = segments[segments.Count - 1];
                    bool isGlobal = segments[0] == "global" &&
                        separators[0] == "::";
                    int firstIndex = isGlobal ? 1 : 0;
                    List<string> qualifierParts = new List<string>();
                    for (int k = firstIndex; k < segments.Count - 2; k++)
                        qualifierParts.Add(segments[k]);
                    string qualifier = string.Join(".",
                        qualifierParts.ToArray());
                    if (enumClass != null)
                    {
                        ClassDefinition referenced = FindEnumClass(ctx,
                            segments[segments.Count - 2], qualifier);
                        if (referenced == null ||
                            !object.ReferenceEquals(referenced,
                                enumClass))
                        {
                            Failed = true;
                            return null;
                        }
                        string generatedMember =
                            GeneratedEnumMemberName(ctx, enumClass,
                                memberName);
                        if (generatedMember == null)
                        {
                            Failed = true;
                            return null;
                        }
                        EnumExprNode node = new EnumExprNode();
                        node.Text = QualifiedGeneratedName(ctx,
                            enumClass) + "." + generatedMember;
                        node.Kind = "enum";
                        return node;
                    }
                    if (segments[segments.Count - 2] != externalRoot)
                    {
                        Failed = true;
                        return null;
                    }
                    EnumExprNode externalNode = new EnumExprNode();
                    externalNode.Text = originalText;
                    externalNode.Kind = "enum";
                    return externalNode;
                }
                Failed = true;
                return null;
            }
        }

        private static string RewriteEnumInitializer(Context ctx,
            ClassDefinition enumClass, string value)
        {
            return RewriteEnumInitializer(ctx, enumClass, null, value);
        }

        private static string RewriteEnumInitializer(Context ctx,
            ClassDefinition enumClass, string externalRoot, string value)
        {
            EnumExprRewriter rewriter = new EnumExprRewriter(ctx,
                enumClass, externalRoot, value);
            return rewriter.Parse();
        }

        // Splits on a delimiter at nesting depth zero, skipping
        // string/char literals. Returns null on unbalanced input.
        private static List<string> SplitTopLevel(string value,
            char delimiter)
        {
            List<string> parts = new List<string>();
            int depth = 0;
            int start = 0;
            int i = 0;
            while (i < value.Length)
            {
                char c = value[i];
                if (c == '"' || c == '\'' ||
                    (c == '@' && i + 1 < value.Length &&
                     value[i + 1] == '"') ||
                    (c == '$' && i + 1 < value.Length &&
                     (value[i + 1] == '"' ||
                      (value[i + 1] == '@' && i + 2 < value.Length &&
                       value[i + 2] == '"'))))
                {
                    bool verbatim = c == '@' ||
                        (c == '$' && i + 1 < value.Length &&
                         value[i + 1] == '@');
                    int quote = value.IndexOf(c == '\'' ? '\'' : '"', i);
                    if (quote < 0) return null;
                    char quoteChar = value[quote];
                    int j = quote + 1;
                    bool closed = false;
                    while (j < value.Length)
                    {
                        if (verbatim && value[j] == '"' &&
                            j + 1 < value.Length && value[j + 1] == '"')
                        {
                            j += 2;
                            continue;
                        }
                        if (!verbatim && value[j] == '\\')
                        {
                            j += 2;
                            continue;
                        }
                        if (value[j] == quoteChar)
                        {
                            closed = true;
                            j++;
                            break;
                        }
                        j++;
                    }
                    if (!closed) return null;
                    i = j;
                    continue;
                }
                if (c == '(' || c == '[' || c == '{') depth++;
                else if (c == ')' || c == ']' || c == '}')
                {
                    depth--;
                    if (depth < 0) return null;
                }
                else if (c == delimiter && depth == 0)
                {
                    if (delimiter == '+' &&
                        ((i + 1 < value.Length && value[i + 1] == '+') ||
                         (i > 0 && value[i - 1] == '+')))
                    {
                        return null;
                    }
                    parts.Add(value.Substring(start, i - start));
                    start = i + 1;
                }
                i++;
            }
            if (depth != 0) return null;
            parts.Add(value.Substring(start));
            return parts;
        }

        private static int IndexOfTopLevel(string value, char target)
        {
            List<string> parts = SplitTopLevel(value, target);
            if (parts == null || parts.Count < 2) return -1;
            return parts[0].Length;
        }

        // Validates a string concatenation such as "a" + "b" or
        // "a" + ConstString, which is a valid constant expression.
        private static string TryValidateStringConcat(Context ctx,
            string value, bool constantOnly)
        {
            List<string> parts = SplitTopLevel(value, '+');
            if (parts == null || parts.Count < 2) return null;
            for (int i = 0; i < parts.Count; i++)
            {
                string part = parts[i].Trim();
                if (part.Length == 0) return null;
                if (part.StartsWith("(") && part.EndsWith(")"))
                {
                    string inner = part.Substring(1, part.Length - 2);
                    if (TryValidateStringConcat(ctx, inner,
                            constantOnly) == null &&
                        !IsStringConcatOperand(ctx, inner.Trim(),
                            constantOnly))
                    {
                        return null;
                    }
                    continue;
                }
                if (!IsStringConcatOperand(ctx, part, constantOnly))
                    return null;
            }
            bool invalid;
            string rewritten = RewriteInitializerReferences(ctx, value,
                constantOnly, out invalid);
            return invalid ? null : rewritten;
        }

        private static bool IsStringConcatOperand(Context ctx,
            string part, bool constantOnly)
        {
            bool interpolated;
            if (part.StartsWith("\"") || part.StartsWith("@\"") ||
                part.StartsWith("$\"") || part.StartsWith("$@\"") ||
                part.StartsWith("@$\""))
            {
                if (!IsValidStringLiteral(part, out interpolated))
                    return false;
                if (interpolated &&
                    (constantOnly || part.IndexOf('{') >= 0))
                {
                    return false;
                }
                return true;
            }
            if (part.StartsWith("'"))
                return IsValidCharLiteral(part);
            if (part == "true" || part == "false") return true;
            string numSuffix;
            bool numReal, numNegative;
            if (TryParseNumericLiteral(part, out numSuffix, out numReal,
                    out numNegative))
            {
                return true;
            }
            if (part.StartsWith("nameof(") && part.EndsWith(")"))
                return true;
            if (IsBareIdentifier(part))
            {
                ClassDefinition owner;
                FieldDefinition field = FindMemberField(ctx,
                    ctx.CurrentClass, part, out owner);
                if (field == null) return false;
                bool nullable;
                string fieldCore = CoreTypeName(
                    CSharpSyntax.NormalizeType(field.Type, false) ??
                        field.Type, out nullable);
                if (fieldCore != "string" && fieldCore != "char" &&
                    fieldCore != "bool" && !IsNumericType(fieldCore))
                {
                    return false;
                }
                return constantOnly
                    ? field.IsConst
                    : field.IsConst || field.IsStatic;
            }
            int dot = part.LastIndexOf('.');
            if (dot > 0 && IsBareIdentifier(part.Substring(dot + 1).Trim()))
            {
                string rootPart = part.Substring(0, dot).Trim();
                string memberPart = part.Substring(dot + 1).Trim();
                if (!constantOnly &&
                    (rootPart == "string" || rootPart == "String") &&
                    memberPart == "Empty")
                {
                    return true;
                }
                ClassDefinition ownerClass = FindTypeClass(ctx, rootPart,
                    ctx.CurrentNamespace, null);
                if (ownerClass == null) return false;
                ClassDefinition foundOwner;
                FieldDefinition field = FindMemberField(ctx, ownerClass,
                    memberPart, out foundOwner);
                if (field == null) return false;
                bool nullable;
                string fieldCore = CoreTypeName(
                    CSharpSyntax.NormalizeType(field.Type, false) ??
                        field.Type, out nullable);
                if (fieldCore != "string" && fieldCore != "char" &&
                    fieldCore != "bool" && !IsNumericType(fieldCore))
                {
                    return false;
                }
                return constantOnly
                    ? field.IsConst
                    : field.IsConst || field.IsStatic;
            }
            return false;
        }

        private static string ArrayElementType(string type)
        {
            string value = (type ?? "").Trim();
            if (value.EndsWith("[]?"))
                return value.Substring(0, value.Length - 3).Trim();
            if (value.EndsWith("[]"))
                return value.Substring(0, value.Length - 2).Trim();
            int bracket = value.LastIndexOf('[');
            if (bracket > 0 && value.EndsWith("]"))
            {
                string rank = value.Substring(bracket + 1,
                    value.Length - bracket - 2);
                bool rankOnly = true;
                for (int i = 0; i < rank.Length; i++)
                {
                    if (rank[i] != ',' && rank[i] != ' ' &&
                        rank[i] != '\t')
                    {
                        rankOnly = false;
                    }
                }
                if (rankOnly)
                    return value.Substring(0, bracket).Trim();
            }
            return null;
        }

        private static string CollectionElementType(string type)
        {
            string element = ArrayElementType(type);
            if (element != null) return element;
            string root, qualifier, genericPart;
            RootAndQualifier((type ?? "").Trim(),
                out root, out qualifier, out genericPart);
            if (genericPart.Length < 2) return null;
            List<string> args = SplitNames(genericPart.Substring(
                1, genericPart.Length - 2));
            switch (root)
            {
                case "List":
                case "HashSet":
                case "Queue":
                case "Stack":
                case "LinkedList":
                case "SortedSet":
                case "IList":
                case "ICollection":
                case "IEnumerable":
                case "IReadOnlyList":
                case "IReadOnlyCollection":
                case "ISet":
                    return args.Count == 1 ? args[0] : null;
                case "Dictionary":
                case "SortedDictionary":
                case "SortedList":
                case "IDictionary":
                case "IReadOnlyDictionary":
                    return args.Count == 2
                        ? "KeyValuePair<" + args[0] + ", " + args[1] + ">"
                        : null;
                default:
                    return null;
            }
        }

        // Validates brace initializers: new int[] { 1, 2 },
        // new List<int> { 1, 2 }, { 1, 2 } for an array field,
        // new Foo { X = 1 } and dictionary { { k, v } } forms.
        // Elements are validated recursively against the element /
        // member type. Returns the text to emit, or null to reject.
        private static string TryValidateBraceInitializer(Context ctx,
            FileContext file, string value, string type,
            string className, string memberName)
        {
            string stripped = StripLiterals(value);
            if (stripped == null || stripped.IndexOf(';') >= 0)
                return null;
            int brace = stripped.IndexOf('{');
            if (brace < 0) return null;
            int depth = 0;
            int close = -1;
            for (int i = brace; i < stripped.Length; i++)
            {
                if (stripped[i] == '{') depth++;
                else if (stripped[i] == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        close = i;
                        break;
                    }
                }
            }
            if (close < 0 ||
                stripped.Substring(close + 1).Trim().Length > 0)
            {
                return null;
            }
            string prefix = value.Substring(0, brace).Trim();
            string content = value.Substring(brace + 1, close - brace - 1);
            string trimmedType = (type ?? "").Trim();
            string core = CoreTypeName(trimmedType, out _);
            string elementType = CollectionElementType(trimmedType);
            ClassDefinition knownType = null;
            bool objectInitializer = false;
            bool anonymous = false;

            if (prefix.Length == 0)
            {
                // { 1, 2 } is only valid for an array field.
                if (ArrayElementType(trimmedType) == null) return null;
            }
            else if (prefix == "new")
            {
                anonymous = true;
                if (core != "object" && core != "dynamic") return null;
                objectInitializer = true;
            }
            else if (prefix.StartsWith("new ") ||
                     prefix.StartsWith("new\t") ||
                     prefix.StartsWith("new[") ||
                     prefix.StartsWith("new []") ||
                     prefix.StartsWith("new[]"))
            {
                string rest = prefix.Substring(3).Trim();
                if (rest.StartsWith("["))
                {
                    // Implicitly typed array: new[] { 1, 2 }.
                    if (elementType == null && core != "object" &&
                        core != "dynamic" &&
                        ArrayElementType(trimmedType) == null)
                    {
                        return null;
                    }
                    if (elementType == null) elementType = "object";
                }
                else
                {
                    string newType = rest;
                    int bracket = rest.IndexOf('[');
                    bool arrayCreation = false;
                    if (bracket > 0 && rest.EndsWith("]"))
                    {
                        string inside = rest.Substring(bracket + 1,
                            rest.Length - bracket - 2).Trim();
                        bool sizeOrRank = inside.Length == 0;
                        for (int i = 0; i < inside.Length; i++)
                        {
                            if (char.IsDigit(inside[i]) ||
                                inside[i] == ',' || inside[i] == ' ')
                            {
                                sizeOrRank = true;
                            }
                            else
                            {
                                sizeOrRank = false;
                                break;
                            }
                        }
                        if (sizeOrRank)
                        {
                            arrayCreation = true;
                            newType = rest.Substring(0, bracket).Trim();
                            if (elementType == null)
                                elementType = newType;
                        }
                    }
                    string normalizedNew =
                        CSharpSyntax.NormalizeType(newType, false);
                    if (normalizedNew == null) return null;
                    string newRoot, newQualifier, newGeneric;
                    RootAndQualifier(normalizedNew,
                        out newRoot, out newQualifier, out newGeneric);
                    knownType = FindTypeClass(ctx, newRoot,
                        ctx.CurrentNamespace,
                        newQualifier.Length == 0 ? null : newQualifier);
                    if (!arrayCreation && elementType == null)
                    {
                        objectInitializer = true;
                        elementType = CollectionElementType(normalizedNew);
                        if (elementType != null)
                            objectInitializer = false;
                    }
                    // Compatibility with the field type, as far as it
                    // can be proven from the diagram.
                    string typeRoot, typeQualifier, typeGeneric;
                    RootAndQualifier(trimmedType,
                        out typeRoot, out typeQualifier, out typeGeneric);
                    ClassDefinition fieldKnown = FindTypeClass(ctx,
                        typeRoot, ctx.CurrentNamespace,
                        typeQualifier.Length == 0 ? null : typeQualifier);
                    if (core != "object" && core != "dynamic" &&
                        ArrayElementType(trimmedType) == null)
                    {
                        if (knownType != null && fieldKnown != null &&
                            !object.ReferenceEquals(knownType,
                                fieldKnown) &&
                            !AncestorChain(ctx, knownType)
                                .Contains(fieldKnown) &&
                            fieldKnown.Kind != ClassKind.Interface)
                        {
                            return null;
                        }
                        if (knownType == null && fieldKnown != null &&
                            newRoot != typeRoot)
                        {
                            return null;
                        }
                        if (knownType != null && fieldKnown == null &&
                            !IsKnownExternalInterfaceName(typeRoot) &&
                            typeRoot != newRoot &&
                            CollectionElementType(trimmedType) == null)
                        {
                            return null;
                        }
                    }
                    if (arrayCreation &&
                        ArrayElementType(trimmedType) == null &&
                        core != "object" && core != "dynamic" &&
                        CollectionElementType(trimmedType) == null)
                    {
                        return null;
                    }
                }
            }
            else
            {
                return null;
            }

            List<string> elements = content.Trim().Length == 0
                ? new List<string>()
                : SplitTopLevel(content, ',');
            if (elements == null) return null;
            List<string> validated = new List<string>();
            for (int i = 0; i < elements.Count; i++)
            {
                string element = elements[i].Trim();
                if (element.Length == 0)
                {
                    // A single trailing comma is allowed.
                    if (i == elements.Count - 1 && elements.Count > 1)
                        continue;
                    return null;
                }
                int equals = IndexOfTopLevel(element, '=');
                bool isAssignment = equals > 0 &&
                    (equals + 1 >= element.Length ||
                     element[equals + 1] != '=') &&
                    element[equals - 1] != '=' &&
                    element[equals - 1] != '!' &&
                    element[equals - 1] != '<' &&
                    element[equals - 1] != '>';
                if (objectInitializer || anonymous)
                {
                    if (isAssignment)
                    {
                        string member = element.Substring(0, equals)
                            .Trim();
                        string right = element.Substring(equals + 1)
                            .Trim();
                        if (member.StartsWith("["))
                        {
                            // Index initializer: ["key"] = value.
                            if (!member.EndsWith("]")) return null;
                            string keyText = member.Substring(1,
                                member.Length - 2).Trim();
                            if (ValidateInitializer(ctx, file, keyText,
                                    "object", className, memberName,
                                    false) == null)
                            {
                                return null;
                            }
                            string validatedRight =
                                ValidateInitializer(ctx, file, right,
                                    "object", className, memberName,
                                    false);
                            if (validatedRight == null) return null;
                            validated.Add(member + " = " +
                                validatedRight);
                            continue;
                        }
                        if (!IsBareIdentifier(member)) return null;
                        string memberType = "object";
                        if (knownType != null)
                        {
                            ClassDefinition foundOwner;
                            FieldDefinition field = FindMemberField(ctx,
                                knownType, member, out foundOwner);
                            PropertyDefinition property = field == null
                                ? FindMemberProperty(ctx, knownType,
                                    member, out foundOwner)
                                : null;
                            if (field == null && property == null)
                                return null;
                            memberType = field != null
                                ? field.Type : property.Type;
                            string normalizedMemberType =
                                CSharpSyntax.NormalizeType(memberType,
                                    false);
                            if (normalizedMemberType != null)
                                memberType = MapTypeReferences(ctx,
                                    normalizedMemberType);
                        }
                        string validatedValue = ValidateInitializer(ctx,
                            file, right, memberType, className,
                            memberName, false);
                        if (validatedValue == null) return null;
                        validated.Add(member + " = " + validatedValue);
                        continue;
                    }
                    if (anonymous && IsBareIdentifier(element))
                    {
                        validated.Add(element);
                        continue;
                    }
                    return null;
                }
                if (element.StartsWith("{") && element.EndsWith("}") &&
                    elementType != null &&
                    elementType.StartsWith("KeyValuePair<"))
                {
                    // Dictionary entry: { key, value }.
                    List<string> pair = SplitTopLevel(
                        element.Substring(1, element.Length - 2), ',');
                    if (pair == null || pair.Count != 2) return null;
                    List<string> args = SplitNames(elementType.Substring(
                        "KeyValuePair<".Length,
                        elementType.Length - "KeyValuePair<".Length - 1));
                    if (args.Count != 2) return null;
                    string key = ValidateInitializer(ctx, file,
                        pair[0].Trim(), args[0], className, memberName,
                        false);
                    string val = ValidateInitializer(ctx, file,
                        pair[1].Trim(), args[1], className, memberName,
                        false);
                    if (key == null || val == null) return null;
                    validated.Add("{ " + key + ", " + val + " }");
                    continue;
                }
                string validatedElement = ValidateInitializer(ctx, file,
                    element, elementType ?? "object", className,
                    memberName, false);
                if (validatedElement == null) return null;
                validated.Add(validatedElement);
            }

            string mappedPrefix = prefix.Length == 0
                ? ""
                : MapTypeReferences(ctx, prefix);
            if (file != null) CollectUsings(ctx, file, mappedPrefix);
            if (validated.Count == 0)
                return mappedPrefix.Length > 0
                    ? mappedPrefix + " { }"
                    : "{ }";
            return (mappedPrefix.Length > 0 ? mappedPrefix + " " : "") +
                "{ " + string.Join(", ", validated.ToArray()) + " }";
        }

        // Validates a field initializer / parameter default value.
        // Returns the text to emit, or null to omit it (with a warning).
        private static string ValidateInitializer(Context ctx, FileContext file,
            string rawValue, string type, string className, string memberName,
            bool constantOnly, bool parameterDefault = false)
        {
            string value = (rawValue ?? "").Trim();
            if (value.Length == 0) return null;
            System.Func<string> reject = delegate
            {
                ctx.Warn("警告 [" + className + "." + memberName + "] 初期値 '" + value +
                    "' は型 '" + type + "' に合わないか不正なため省略しました。");
                return null;
            };
            string stripped = StripLiterals(value);
            if (stripped == null) return reject();
            if (stripped.IndexOf(';') >= 0 ||
                stripped.IndexOf('\n') >= 0 ||
                stripped.IndexOf('\r') >= 0 || !IsBalancedExpression(stripped))
            {
                return reject();
            }
            // Usings needed by types referenced inside the expression
            // (Math.PI, Mathf.PI, Vector3.zero, ...).
            if (file != null) CollectUsings(ctx, file, stripped);

            bool isNullable;
            string core = CoreTypeName(type, out isNullable);
            string typeRoot, typeQualifier, typeGeneric;
            RootAndQualifier(type.Trim(),
                out typeRoot, out typeQualifier, out typeGeneric);
            string trimmedType = type.Trim();
            bool isArray = trimmedType.EndsWith("]") ||
                trimmedType.EndsWith("]?");
            if (typeRoot == "Nullable" && typeGeneric.Length >= 2 &&
                typeGeneric.StartsWith("<") && typeGeneric.EndsWith(">"))
            {
                // Nullable<int> behaves like int? for initializers:
                // a plain value and null are both valid.
                string innerType = typeGeneric.Substring(
                    1, typeGeneric.Length - 2).Trim();
                core = CoreTypeName(innerType, out isNullable);
                isNullable = true;
                RootAndQualifier(innerType,
                    out typeRoot, out typeQualifier, out typeGeneric);
                isArray = false;
            }
            ClassDefinition enumClass = isArray
                ? null : FindEnumClass(ctx, typeRoot, typeQualifier);
            bool isEnum = !isArray &&
                (enumClass != null || ctx.EnumNames.Contains(core));
            ClassDefinition knownType = FindTypeClass(ctx, typeRoot,
                ctx.CurrentNamespace,
                typeQualifier.Length == 0 ? null : typeQualifier);
            bool knownValueType = !isArray && (isEnum ||
                (knownType != null && knownType.Kind == ClassKind.Struct) ||
                ExternalStructNames.Contains(core) ||
                ExternalStructNames.Contains(typeRoot) ||
                core.StartsWith("("));
            bool isNumeric = !isArray &&
                (IsNumericType(core) || core == "char");

            if (stripped.IndexOf('{') >= 0 || stripped.IndexOf('}') >= 0)
            {
                // Brace initializers are never constant expressions.
                if (constantOnly || parameterDefault) return reject();
                string braceResult = TryValidateBraceInitializer(ctx,
                    file, value, type, className, memberName);
                return braceResult ?? reject();
            }

            if (value == "null")
            {
                if (isArray || isNullable ||
                    (!knownValueType && !isNumeric &&
                     core != "bool" && core != "char"))
                {
                    return value;
                }
                return reject();
            }
            if (value == "default")
            {
                return value;
            }
            if (value.StartsWith("default", StringComparison.Ordinal))
            {
                string rest = value.Substring("default".Length).Trim();
                if (rest.StartsWith("(") && rest.EndsWith(")"))
                {
                    string inner = rest.Substring(1, rest.Length - 2).Trim();
                    string normalizedInner =
                        CSharpSyntax.NormalizeType(inner, false);
                    if (normalizedInner == null) return reject();
                    if (!IsDefaultCompatible(ctx, normalizedInner, core,
                            isNullable, type))
                    {
                        return reject();
                    }
                    // Rewrite a diagram type inside default(...) so it
                    // follows renames/qualification.
                    string mappedInner = MapTypeReferences(ctx,
                        normalizedInner);
                    return "default(" + mappedInner + ")";
                }
            }
            if (parameterDefault)
            {
                // A parameter default must be a compile-time constant
                // of a built-in/enum/string type, or null/default
                // (handled above). object x = 1, a tuple default
                // (1, 2), an array/List/DateTime default etc. are
                // not valid, unlike a const/static readonly field.
                bool paramConstantType = isNumeric || isEnum ||
                    core == "bool" || core == "string";
                if (!paramConstantType) return reject();
            }
            if (core == "string" ||
                (!parameterDefault &&
                 (core == "object" || core == "dynamic")))
            {
                // String concatenation: const string S = "a" + "b";
                string concat = TryValidateStringConcat(ctx, value,
                    constantOnly);
                if (concat != null) return concat;
                if (IndexOfTopLevel(value, '+') > 0 &&
                    (constantOnly || value.StartsWith("\"")))
                {
                    return reject();
                }
            }
            bool interpolated;
            if (value.StartsWith("\"") || value.StartsWith("@\"") ||
                value.StartsWith("$\"") || value.StartsWith("$@\"") ||
                value.StartsWith("@$\""))
            {
                if (!IsValidStringLiteral(value, out interpolated))
                    return reject();
                if (constantOnly && interpolated) return reject();
                if (core == "string" || core == "object" ||
                    core == "dynamic")
                {
                    return value;
                }
                return reject();
            }
            if (value.StartsWith("'"))
            {
                if (!IsValidCharLiteral(value)) return reject();
                if (core == "char" || IsNumericType(core) ||
                    core == "object" || core == "dynamic")
                {
                    return value;
                }
                return reject();
            }
            string lower = value.ToLowerInvariant();
            if (lower == "true" || lower == "false")
            {
                if (core == "bool" || core == "object" ||
                    core == "dynamic")
                {
                    return lower;
                }
                return reject();
            }
            string suffix;
            bool isReal, isNegative;
            if (TryParseNumericLiteral(value, out suffix, out isReal,
                    out isNegative))
            {
                if (core == "object" || core == "dynamic")
                {
                    // Even boxed, an out-of-range literal does not compile.
                    bool fits = suffix == "f"
                        ? NumericLiteralFits(value, "float")
                        : suffix == "m"
                            ? NumericLiteralFits(value, "decimal")
                            : isReal
                                ? NumericLiteralFits(value, "double")
                                : NumericLiteralFits(value, "ulong") ||
                                  NumericLiteralFits(value, "long");
                    return fits ? value : reject();
                }
                if (isEnum)
                {
                    // Only the literal 0 converts implicitly to an enum.
                    string digits = value.TrimStart('+', '-')
                        .Replace("_", "").ToLowerInvariant();
                    if (!isReal && suffix.Length == 0 &&
                        (digits == "0" || digits == "0x0" ||
                         digits == "0b0"))
                    {
                        return value;
                    }
                    return reject();
                }
                if (isNumeric && NumericLiteralFits(value, core))
                    return value;
                return reject();
            }
            if (core == "string" && value.IndexOf('(') < 0 &&
                value.IndexOf('+') < 0)
            {
                // Bare text for a string field is emitted as a string
                // literal, unless it resolves to a known member
                // reference (const string field, string.Empty, ...).
                bool looksLikeReference = false;
                if (IsBareIdentifier(value))
                {
                    ClassDefinition memberOwner;
                    looksLikeReference =
                        FindMemberField(ctx, ctx.CurrentClass, value,
                            out memberOwner) != null ||
                        FindMemberProperty(ctx, ctx.CurrentClass, value,
                            out memberOwner) != null;
                }
                else if (value.IndexOf('.') > 0)
                {
                    string rootPart = value.Substring(
                        0, value.IndexOf('.')).Trim();
                    looksLikeReference =
                        FindTypeClass(ctx, rootPart, ctx.CurrentNamespace,
                            null) != null ||
                        rootPart == "string" || rootPart == "String" ||
                        (rootPart.Length > 0 && char.IsUpper(rootPart[0]));
                }
                if (!looksLikeReference)
                    return "\"" + EscapeString(value) + "\"";
            }
            if (core == "char" && value.Length == 1)
            {
                char c = value[0];
                if (c == '\'') return "'\\''";
                if (c == '\\') return "'\\\\'";
                if (c < 0x20 || c == '\u0085' || c == '\u2028' ||
                    c == '\u2029')
                {
                    return "'\\u" + ((int)c).ToString("x4",
                        CultureInfo.InvariantCulture) + "'";
                }
                return "'" + c + "'";
            }
            if (isEnum && enumClass != null)
            {
                string rewritten = RewriteEnumInitializer(ctx, enumClass,
                    value);
                if (rewritten != null) return rewritten;
                return reject();
            }
            if (isEnum)
            {
                // Enum type not in the diagram: members cannot be
                // verified, but the expression must still be
                // enum-typed (a bare int expression is rejected).
                string rewrittenExternal = RewriteEnumInitializer(ctx,
                    null, typeRoot, value);
                return rewrittenExternal ?? reject();
            }

            if (constantOnly)
            {
                string compactInit = stripped.Replace(" ", "")
                    .Replace("\t", "");
                string[] knownNonConst = new string[]
                {
                    "string.Empty", "String.Empty", "DateTime.Now",
                    "DateTime.UtcNow", "DateTime.Today", "Guid.Empty",
                    "TimeSpan.Zero", "Vector2.zero", "Vector3.zero",
                    "Vector4.zero", "Quaternion.identity", "Color.red",
                    "Color.green", "Color.blue", "Color.white",
                    "Color.black", "Color.clear"
                };
                for (int i = 0; i < knownNonConst.Length; i++)
                {
                    if (compactInit.IndexOf(knownNonConst[i],
                            StringComparison.Ordinal) >= 0)
                    {
                        return reject();
                    }
                }
                if (ContainsWord(stripped, "new") ||
                    stripped.IndexOf("=>", StringComparison.Ordinal) >= 0 ||
                    ContainsAssignment(stripped) ||
                    stripped.IndexOf("++", StringComparison.Ordinal) >= 0 ||
                    stripped.IndexOf("--", StringComparison.Ordinal) >= 0)
                {
                    return reject();
                }
                // Method/constructor calls are not constant expressions
                // (nameof/sizeof/default/checked are allowed).
                for (int i = 0; i < stripped.Length; i++)
                {
                    if (stripped[i] != '(') continue;
                    int j = i - 1;
                    while (j >= 0 &&
                           (stripped[j] == ' ' || stripped[j] == '\t')) j--;
                    int end = j;
                    while (j >= 0 &&
                           (char.IsLetterOrDigit(stripped[j]) ||
                            stripped[j] == '_'))
                    {
                        j--;
                    }
                    string word = end > j
                        ? stripped.Substring(j + 1, end - j)
                        : "";
                    if (word.Length > 0 && word != "nameof" &&
                        word != "sizeof" && word != "default" &&
                        word != "checked" && word != "unchecked")
                    {
                        return reject();
                    }
                }
            }

            // Constant evaluation: division by zero, checked overflow
            // and result-type incompatibility are compile errors even
            // in non-const field initializers when the expression is
            // constant.
            HashSet<FieldDefinition> visiting =
                new HashSet<FieldDefinition>();
            ConstExprParser parser = new ConstExprParser(stripped,
                delegate (string n)
                {
                    return ResolveConstIdentifier(ctx, n, visiting);
                },
                delegate (string root, string member)
                {
                    return ResolveQualifiedConst(ctx, root, member,
                        visiting);
                },
                constantOnly);
            ConstValue evaluated = parser.ParseAll();
            if (parser.Status == ConstEvalStatus.Invalid) return reject();
            if (parser.Status == ConstEvalStatus.Ok && evaluated != null)
            {
                if (isNumeric || core == "bool" || core == "string" ||
                    core == "object" || core == "dynamic")
                {
                    if (!ConstValueFitsCore(evaluated, core))
                        return reject();
                }
                else if (constantOnly)
                {
                    // A numeric/bool constant cannot initialize a
                    // non-numeric const/default.
                    return reject();
                }
            }

            if (!IsPlausibleExpression(ctx, value, stripped, core,
                    constantOnly))
            {
                return reject();
            }
            bool invalidReference;
            string rewrittenValue = RewriteInitializerReferences(ctx, value,
                constantOnly, out invalidReference);
            if (invalidReference) return reject();
            return rewrittenValue;
        }

        private static void WriteField(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, bool unityBaseApplied, bool staticClass,
            MemberState state, FieldDefinition field, int level, List<string> lines)
        {
            if (cls.Kind == ClassKind.Interface)
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                    "] interfaceにはフィールドを宣言できないため出力しません。プロパティを使用してください。");
                return;
            }

            string access = ValidAccess(ctx, field.Access, "private", cls.Name, field.Name);
            string fieldAccessRule = ValidRuleValue(ctx, "fieldAccess", null,
                new string[]
                {
                    "public", "private", "protected", "internal",
                    "protected internal", "private protected"
                });
            if (!field.IsConst && !string.IsNullOrEmpty(fieldAccessRule) &&
                access != fieldAccessRule)
            {
                ctx.Warn("規約違反 [" + cls.Name + "." + field.Name + "] フィールドのアクセス修飾子は " +
                    fieldAccessRule + " とする規約に違反しています。修正提案: '" + access +
                    "' を '" + fieldAccessRule + "' に変更しました（生成コードに反映済み）。");
                access = fieldAccessRule;
            }
            if (cls.Kind == ClassKind.Struct)
            {
                access = FixStructAccess(ctx, access, cls.Name, field.Name);
            }
            if (staticClass) access = FixStaticClassAccess(access);

            string type = ValidType(ctx, file, field.Type, false, "object", cls.Name, field.Name);
            string name = CSharpSyntax.SanitizeIdentifier(field.Name, "field");
            string namingKey = field.IsConst ? "naming.constant"
                : access == "private" && ctx.Rules.Has("naming.privateField")
                    ? "naming.privateField"
                    : "naming.field";
            name = ApplyNaming(ctx, namingKey, name, cls.Name, field.Name);
            string claimedName;
            if (!ClaimMemberName(ctx, cls, generatedName, state, name,
                    false, null, field.Name, out claimedName))
            {
                return;
            }
            name = claimedName;

            bool isConst = field.IsConst;
            // const is implicitly static; only force static on the rest
            // so the const/static combination warning stays meaningful.
            bool isStatic = field.IsStatic || (staticClass && !field.IsConst);
            bool isReadonly = field.IsReadonly;
            if (isConst && !IsConstAllowedType(ctx, type))
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name + "] 型 '" + type +
                    "' はconstにできないため static readonly に修正しました。");
                isConst = false;
                isStatic = true;
                isReadonly = true;
            }
            if (isConst && isStatic)
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                    "] constにstaticは併記できないためstaticを省略しました。");
                isStatic = false;
            }
            if (isConst && isReadonly)
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                    "] constにreadonlyは併記できないためreadonlyを省略しました。");
                isReadonly = false;
            }

            if (ctx.UnityMode)
            {
                WriteFieldAttributes(ctx, file, cls, field, type, isStatic, isConst,
                    isReadonly, unityBaseApplied, level, lines);
            }

            WriteXmlDoc(ctx, lines, level, name);
            StringBuilder sb = new StringBuilder();
            sb.Append(access).Append(' ');
            if (isConst) sb.Append("const ");
            else
            {
                if (isStatic) sb.Append("static ");
                if (isReadonly) sb.Append("readonly ");
            }
            sb.Append(type).Append(' ').Append(name);
            string defaultValue = null;
            if (!string.IsNullOrEmpty((field.DefaultValue ?? "").Trim()))
            {
                if (cls.Kind == ClassKind.Struct && !isStatic && !isConst)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] structのインスタンスフィールド初期化子はC# 9では" +
                        "使用できないため初期値を省略しました。");
                }
                else
                {
                    defaultValue = ValidateInitializer(ctx, file,
                        field.DefaultValue, type, cls.Name, field.Name,
                        isConst);
                }
            }
            if (isConst && defaultValue == null) defaultValue = DefaultLiteral(type);
            if (defaultValue != null) sb.Append(" = ").Append(defaultValue);
            sb.Append(';');
            AddLine(ctx, lines, level, sb.ToString());
        }

        private static void WriteFieldAttributes(Context ctx, FileContext file,
            ClassDefinition cls, FieldDefinition field, string type,
            bool isStatic, bool isConst, bool isReadonly, bool unityBaseApplied,
            int level, List<string> lines)
        {
            bool any = field.SerializeField || field.SerializeReference ||
                       !string.IsNullOrEmpty(field.Header) ||
                       !string.IsNullOrEmpty(field.Tooltip) ||
                       field.RangeEnabled || field.MinEnabled || field.HideInInspector;
            if (!any) return;
            if (!unityBaseApplied)
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                    "] Unity属性はMonoBehaviour/ScriptableObjectが適用された" +
                    "クラスでのみ出力するため省略しました。");
                return;
            }
            file.Usings.Add("UnityEngine");

            if (!string.IsNullOrEmpty(field.Header))
            {
                AddLine(ctx, lines, level, "[Header(\"" + EscapeString(field.Header) + "\")]");
            }
            if (!string.IsNullOrEmpty(field.Tooltip))
            {
                AddLine(ctx, lines, level, "[Tooltip(\"" + EscapeString(field.Tooltip) + "\")]");
            }
            if (field.SerializeField && field.SerializeReference)
            {
                ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                    "] SerializeFieldとSerializeReferenceは併記できないためSerializeReferenceのみ出力します。");
            }
            if (field.SerializeReference)
            {
                if (isStatic || isConst)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] static/constフィールドはシリアライズできないためSerializeReferenceを省略しました。");
                }
                else
                {
                    AddLine(ctx, lines, level, "[SerializeReference]");
                }
            }
            else if (field.SerializeField)
            {
                if (isStatic || isConst)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] static/constフィールドはシリアライズできないためSerializeFieldを省略しました。");
                }
                else if (isReadonly)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] readonlyフィールドはUnityにシリアライズされないためSerializeFieldを省略しました。");
                }
                else
                {
                    AddLine(ctx, lines, level, "[SerializeField]");
                }
            }
            if (field.RangeEnabled)
            {
                float rangeMin, rangeMax;
                if (!IsNumericType(type))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] Range属性は数値型でのみ使用できるため省略しました。");
                }
                else if (!TryParseAttributeNumber(field.RangeMin, out rangeMin) ||
                         !TryParseAttributeNumber(field.RangeMax, out rangeMax) ||
                         rangeMin > rangeMax)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] Range属性の値（" + field.RangeMin + ", " + field.RangeMax +
                        "）が不正なため省略しました。");
                }
                else
                {
                    AddLine(ctx, lines, level, "[Range(" + FormatNumber(rangeMin) +
                        ", " + FormatNumber(rangeMax) + ")]");
                }
            }
            if (field.MinEnabled)
            {
                float minValue;
                if (!IsNumericType(type))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] Min属性は数値型でのみ使用できるため省略しました。");
                }
                else if (!TryParseAttributeNumber(field.MinValue, out minValue))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + field.Name +
                        "] Min属性の値（" + field.MinValue + "）が不正なため省略しました。");
                }
                else
                {
                    AddLine(ctx, lines, level, "[Min(" + FormatNumber(minValue) + ")]");
                }
            }
            if (field.HideInInspector)
            {
                AddLine(ctx, lines, level, "[HideInInspector]");
            }
        }

        private static bool TryParseAttributeNumber(string value, out float parsed)
        {
            parsed = 0f;
            string text = (value ?? "").Trim();
            if (text.EndsWith("f") || text.EndsWith("F"))
                text = text.Substring(0, text.Length - 1);
            if (!float.TryParse(text, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out parsed))
            {
                return false;
            }
            return !float.IsNaN(parsed) && !float.IsInfinity(parsed);
        }

        private static string FormatNumber(float parsed)
        {
            // Round-trip format so small values such as 0.0001 survive.
            return parsed.ToString("R", CultureInfo.InvariantCulture) + "f";
        }

        private static bool IsMoreRestrictiveAccess(string accessor, string property)
        {
            switch (property)
            {
                case "public":
                    return accessor == "private" || accessor == "protected" ||
                           accessor == "internal" ||
                           accessor == "protected internal" ||
                           accessor == "private protected";
                case "protected internal":
                    return accessor == "private" || accessor == "protected" ||
                           accessor == "internal" ||
                           accessor == "private protected";
                case "internal":
                    return accessor == "private" ||
                           accessor == "private protected";
                case "protected":
                    return accessor == "private" ||
                           accessor == "private protected";
                case "private protected":
                    return accessor == "private";
                default:
                    return false;
            }
        }

        private static void WriteProperty(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, bool hasBase, bool sealedClass, bool staticClass,
            MemberState state, PropertyDefinition property,
            int level, List<string> lines)
        {
            string type = ValidType(ctx, file, property.Type, false, "object", cls.Name, property.Name);
            string name = CSharpSyntax.SanitizeIdentifier(property.Name, "Property");
            name = ApplyNaming(ctx, "naming.property", name, cls.Name, property.Name);
            string claimedName;
            if (!ClaimMemberName(ctx, cls, generatedName, state, name,
                    false, null, property.Name, out claimedName))
            {
                return;
            }
            name = claimedName;

            bool isStatic = property.IsStatic;
            bool isVirtual = property.IsVirtual;
            bool isOverride = property.IsOverride;
            bool isAbstract = property.IsAbstract;
            string access = ValidAccess(ctx, property.Access, "public", cls.Name, property.Name);

            if (cls.Kind == ClassKind.Struct)
            {
                if (isAbstract || isVirtual || isOverride)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                        "] structのプロパティにはabstract/virtual/overrideを指定できないため除去しました。");
                    isAbstract = isVirtual = isOverride = false;
                }
                access = FixStructAccess(ctx, access, cls.Name, property.Name);
            }
            if (staticClass)
            {
                isStatic = true;
                isAbstract = isVirtual = isOverride = false;
                access = FixStaticClassAccess(access);
            }
            if (sealedClass && isVirtual && !isOverride) isVirtual = false;
            if (isStatic && (isAbstract || isVirtual || isOverride))
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                    "] staticとabstract/virtual/overrideは併記できないためstaticを除去しました。");
                isStatic = false;
            }
            if (isAbstract && isVirtual)
            {
                isVirtual = false;
            }
            if (isAbstract && access == "private")
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                    "] private abstractは宣言できないためprotected abstractに修正しました。");
                access = "protected";
            }
            if (isAbstract && cls.Kind != ClassKind.AbstractClass &&
                cls.Kind != ClassKind.Class)
            {
                if (cls.Kind != ClassKind.Interface)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                        "] abstractプロパティは抽象クラスでのみ宣言できるためabstractを除去しました。");
                }
                isAbstract = false;
            }
            if (cls.Kind == ClassKind.Interface)
            {
                isStatic = isVirtual = isOverride = isAbstract = false;
            }
            if (isOverride && !hasBase)
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                    "] 基底クラスがないためoverrideを除去しました。");
                isOverride = false;
            }
            if (isOverride && access == "private")
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                    "] private overrideは宣言できないためprotectedに修正しました。");
                access = "protected";
            }

            string setter = (property.Setter ?? "").Trim().ToLowerInvariant();
            setter = string.Join(" ", setter.Split(
                new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries));
            string[] validSetters = new string[]
            {
                "", "set", "private set", "protected set", "internal set",
                "protected internal set", "private protected set"
            };
            bool setterValid = false;
            for (int i = 0; i < validSetters.Length; i++)
            {
                if (setter == validSetters[i]) setterValid = true;
            }
            if (!setterValid)
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name + "] setter '" +
                    property.Setter + "' は不正なため 'set' に修正しました。");
                setter = "set";
            }
            if (setter.Length > 0 && setter != "set")
            {
                string setterAccess = setter.Substring(0, setter.Length - 4);
                bool modifierAllowed =
                    cls.Kind != ClassKind.Interface && property.HasGetter &&
                    !isAbstract && IsMoreRestrictiveAccess(setterAccess, access);
                if (!modifierAllowed)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + property.Name + "] setterの" +
                        "アクセス修飾子 '" + setterAccess + "' はこのプロパティでは" +
                        "使用できないため除去しました。");
                    setter = "set";
                }
            }
            if (staticClass && setter.Length > 0 && setter != "set")
            {
                string setterAccess = setter.Substring(0, setter.Length - 4);
                setter = FixStaticClassAccess(setterAccess) + " set";
            }
            if (!property.HasGetter && setter.Length == 0)
            {
                ctx.Warn("警告 [" + cls.Name + "." + property.Name +
                    "] get/setの両方が無効なためgetを追加しました。");
            }

            WriteXmlDoc(ctx, lines, level, name);
            StringBuilder sb = new StringBuilder();
            if (cls.Kind != ClassKind.Interface)
            {
                sb.Append(access).Append(' ');
                if (isStatic) sb.Append("static ");
                if (isAbstract) sb.Append("abstract ");
                else if (isOverride) sb.Append("override ");
                else if (isVirtual) sb.Append("virtual ");
            }
            sb.Append(type).Append(' ').Append(name).Append(" { ");
            if (property.HasGetter || setter.Length == 0) sb.Append("get; ");
            if (setter.Length > 0)
            {
                if (cls.Kind == ClassKind.Interface) sb.Append("set; ");
                else sb.Append(setter).Append("; ");
            }
            sb.Append('}');
            AddLine(ctx, lines, level, sb.ToString());
        }

        private static bool WriteMethods(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, UnityBaseKind effectiveUnityBase,
            bool unityBaseApplied, bool hasBase,
            bool sealedClass, bool staticClass, MemberState state,
            int level, List<string> lines, bool first)
        {
            HashSet<string> userMethodNames = new HashSet<string>();
            for (int i = 0; i < cls.Methods.Count; i++)
            {
                userMethodNames.Add(cls.Methods[i].Name ?? "");
                userMethodNames.Add(GeneratedMemberPlainName(ctx, cls,
                    cls.Methods[i].Name, "naming.method", "Method"));
            }

            if (ctx.UnityMode && cls.LifecycleMethods.Count > 0)
            {
                if (!unityBaseApplied)
                {
                    ctx.Warn("警告 [" + cls.Name + "] ライフサイクル関数はMonoBehaviour/" +
                        "ScriptableObjectが適用されたクラスでのみ使用できるため出力しません。");
                }
                else
                {
                    for (int i = 0; i < UnityLifecycle.All.Length; i++)
                    {
                        LifecycleDefinition lifecycle = UnityLifecycle.All[i];
                        if (!cls.LifecycleMethods.Contains(lifecycle.Name)) continue;
                        if (!lifecycle.AllowedFor(effectiveUnityBase))
                        {
                            ctx.Warn("警告 [" + cls.Name + "." + lifecycle.Name + "] " +
                                lifecycle.Name + " は " + effectiveUnityBase +
                                " では使用できないため出力しません。");
                            continue;
                        }
                        if (userMethodNames.Contains(lifecycle.Name) ||
                            state.NonMethodNames.Contains(lifecycle.Name) ||
                            state.MethodNames.Contains(lifecycle.Name))
                        {
                            ctx.Warn("警告 [" + cls.Name + "." + lifecycle.Name +
                                "] 同名のメンバーが既に定義されているため、ライフサイクル関数の自動生成を省略しました。");
                            continue;
                        }
                        state.MethodNames.Add(lifecycle.Name);
                        List<string> temp = new List<string>();
                        file.Usings.Add("UnityEngine");
                        WriteXmlDoc(ctx, temp, level, lifecycle.Name);
                        OpenBlock(ctx, temp, level,
                            "private void " + lifecycle.Name + "(" + lifecycle.Parameters + ")");
                        AddLine(ctx, temp, level, "}");
                        MergeMember(lines, temp, ref first);
                    }
                    for (int i = 0; i < cls.LifecycleMethods.Count; i++)
                    {
                        if (UnityLifecycle.Find(cls.LifecycleMethods[i]) == null)
                        {
                            ctx.Warn("警告 [" + cls.Name + "] 不明なライフサイクル関数 '" +
                                cls.LifecycleMethods[i] + "' は出力しません。");
                        }
                    }
                }
            }

            for (int i = 0; i < cls.Methods.Count; i++)
            {
                List<string> temp = new List<string>();
                WriteMethod(ctx, file, cls, generatedName, effectiveUnityBase,
                    unityBaseApplied, hasBase, sealedClass, staticClass,
                    state, cls.Methods[i], level, temp);
                MergeMember(lines, temp, ref first);
            }
            return first;
        }

        // System.Object virtuals may be overridden without an explicit
        // base class in the diagram. Judged by the generated name and
        // normalized types, so naming-rule renames are followed.
        private static bool IsObjectVirtualMethod(Context ctx,
            string generatedPlainName, MethodDefinition method)
        {
            string name = generatedPlainName;
            int count = method.Parameters != null ? method.Parameters.Count : 0;
            if (name == "ToString" || name == "GetHashCode")
                return count == 0 &&
                    SilentTypeKey(ctx, method.ReturnType, true) ==
                        (name == "ToString" ? "string" : "int");
            if (name == "Equals")
                return count == 1 &&
                    SilentTypeKey(ctx, method.ReturnType, true) == "bool" &&
                    SilentTypeKey(ctx, method.Parameters[0].Type, false) ==
                        "object";
            return false;
        }

        private static void WriteMethod(Context ctx, FileContext file, ClassDefinition cls,
            string generatedName, UnityBaseKind effectiveUnityBase,
            bool unityBaseApplied, bool hasBase,
            bool sealedClass, bool staticClass, MemberState state,
            MethodDefinition method, int level, List<string> lines)
        {
            string name = CSharpSyntax.SanitizeIdentifier(method.Name, "Method");
            name = ApplyNaming(ctx, "naming.method", name, cls.Name, method.Name);

            bool isStatic = method.IsStatic;
            bool isVirtual = method.IsVirtual;
            bool isOverride = method.IsOverride;
            bool isAbstract = method.IsAbstract;
            string access = ValidAccess(ctx, method.Access, "public", cls.Name, method.Name);

            bool isObjectVirtual = IsObjectVirtualMethod(ctx,
                CSharpSyntax.StripAt(name), method);
            if (staticClass)
            {
                // Even an Object-virtual override is an instance member
                // and cannot exist in a static class.
                isStatic = true;
                isAbstract = isVirtual = isOverride = false;
                access = FixStaticClassAccess(access);
            }
            if (sealedClass && isVirtual && !isOverride) isVirtual = false;
            if (cls.Kind == ClassKind.Struct)
            {
                if (isAbstract || isVirtual ||
                    (isOverride && !isObjectVirtual))
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] structのメソッドにはabstract/virtual/overrideを指定できないため除去しました" +
                        "（ToString/GetHashCode/Equalsのoverrideは維持します）。");
                    isAbstract = isVirtual = false;
                    if (!isObjectVirtual) isOverride = false;
                }
                access = FixStructAccess(ctx, access, cls.Name, method.Name);
            }
            if (isStatic && (isAbstract || isVirtual || isOverride))
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] staticとabstract/virtual/overrideは併記できないためstaticを除去しました。");
                isStatic = false;
            }
            if (isAbstract && isVirtual) isVirtual = false;
            if (isVirtual && isOverride)
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] virtualとoverrideは併記できないためoverrideのみ出力します。");
                isVirtual = false;
            }
            if (isAbstract && access == "private")
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] private abstractは宣言できないためprotected abstractに修正しました。");
                access = "protected";
            }
            if (isAbstract && cls.Kind != ClassKind.AbstractClass &&
                cls.Kind != ClassKind.Class)
            {
                if (cls.Kind != ClassKind.Interface)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] abstractメソッドは抽象クラスでのみ宣言できるためabstractを除去しました。");
                }
                isAbstract = false;
            }
            if (cls.Kind == ClassKind.Interface)
            {
                isStatic = isVirtual = isOverride = isAbstract = false;
            }
            if (isOverride && !hasBase && !isObjectVirtual)
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] 基底クラスがないためoverrideを除去しました。");
                isOverride = false;
            }
            if (isOverride && isObjectVirtual && access != "public")
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] System.Objectの仮想メソッドのoverrideはpublicである" +
                    "必要があるためアクセス修飾子を修正しました。");
                access = "public";
            }
            else if (isOverride && access == "private")
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] private overrideは宣言できないためprotectedに修正しました。");
                access = "protected";
            }

            bool coroutine = ctx.UnityMode && method.IsCoroutine && unityBaseApplied;
            if (ctx.UnityMode && method.IsCoroutine && !unityBaseApplied)
            {
                ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                    "] CoroutineはMonoBehaviour/ScriptableObjectが適用された" +
                    "クラスでのみ使用できるため通常のメソッドとして出力します。");
            }
            string returnType;
            if (coroutine)
            {
                if (!string.IsNullOrEmpty(method.ReturnType) &&
                    method.ReturnType.Trim() != "IEnumerator" &&
                    method.ReturnType.Trim() != "void")
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] Coroutineの戻り値はIEnumeratorである必要があるため修正しました。");
                }
                returnType = "IEnumerator";
                file.Usings.Add("System.Collections");
                if (isAbstract)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] abstractメソッドはCoroutineにできないためabstractを除去しました。");
                    isAbstract = false;
                }
            }
            else
            {
                returnType = ValidType(ctx, file, method.ReturnType, true, "void",
                    cls.Name, method.Name);
            }

            // Lifecycle signature check for hand-authored methods.
            if (ctx.UnityMode && unityBaseApplied)
            {
                LifecycleDefinition lifecycle = UnityLifecycle.Find(method.Name);
                if (lifecycle != null && lifecycle.AllowedFor(effectiveUnityBase))
                {
                    string authored = DiagramSerializer.ParameterText(method.Parameters);
                    if (authored != lifecycle.Parameters || returnType != "void")
                    {
                        ctx.Warn("警告 [" + cls.Name + "." + method.Name + "] Unityの" +
                            lifecycle.Name + " は 'void " + lifecycle.Name + "(" +
                            lifecycle.Parameters + ")' である必要があります。現在のシグネチャではUnityから呼ばれません。");
                    }
                }
            }

            int paramCount = method.Parameters != null ? method.Parameters.Count : 0;
            List<string> paramTypes = new List<string>();
            List<string> paramModifiers = new List<string>();
            List<string> paramNames = new List<string>();
            List<string> paramDefaults = new List<string>();
            HashSet<string> usedNames = new HashSet<string>();
            for (int i = 0; i < paramCount; i++)
            {
                ParameterDefinition param = method.Parameters[i];
                string modifier;
                string paramType = ValidParameterType(ctx, file, param.Type,
                    cls.Name, method.Name, out modifier);
                if (modifier == "params" && i != paramCount - 1)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] params引数は最後の引数でなければならないためparamsを除去しました。");
                    paramType = paramType.Substring("params ".Length);
                    modifier = "";
                }
                string paramName = CSharpSyntax.SanitizeIdentifier(param.Name, "value" + i);
                paramName = ApplyNaming(ctx, "naming.parameter", paramName,
                    cls.Name, method.Name + "(" + param.Name + ")");
                string unique = paramName;
                int suffix = 2;
                while (usedNames.Contains(unique))
                {
                    unique = paramName + suffix;
                    suffix++;
                }
                if (unique != paramName)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name + "] 引数名 '" +
                        paramName + "' が重複するため '" + unique + "' に修正しました。");
                }
                usedNames.Add(unique);
                paramTypes.Add(paramType);
                paramModifiers.Add(modifier);
                paramNames.Add(unique);

                string defaultValue = null;
                string rawDefault = param.DefaultValue;
                if (!string.IsNullOrEmpty((rawDefault ?? "").Trim()))
                {
                    if (modifier.Length > 0)
                    {
                        ctx.Warn("警告 [" + cls.Name + "." + method.Name + "(" +
                            param.Name + ")] " + modifier +
                            "引数には既定値を指定できないため省略しました。");
                    }
                    else
                    {
                        defaultValue = ValidateInitializer(ctx, file,
                            rawDefault, paramType, cls.Name,
                            method.Name + "(" + param.Name + ")", true,
                            true);
                    }
                }
                paramDefaults.Add(defaultValue);
            }
            // Optional parameters must come after required ones
            // (a trailing params parameter does not count as required).
            bool seenRequired = false;
            for (int i = paramCount - 1; i >= 0; i--)
            {
                if (paramModifiers[i] == "params") continue;
                if (paramDefaults[i] != null && seenRequired)
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name + "(" +
                        method.Parameters[i].Name +
                        ")] 必須引数の前に既定値を指定できないため既定値を省略しました。");
                    paramDefaults[i] = null;
                }
                if (paramDefaults[i] == null) seenRequired = true;
            }

            List<string> parameters = new List<string>();
            StringBuilder signature = new StringBuilder();
            signature.Append(CSharpSyntax.StripAt(name)).Append('(');
            for (int i = 0; i < paramCount; i++)
            {
                if (i > 0) signature.Append(',');
                string typeOnly = paramModifiers[i].Length > 0
                    ? paramTypes[i].Substring(paramModifiers[i].Length + 1)
                    : paramTypes[i];
                if (paramModifiers[i] == "ref" || paramModifiers[i] == "out" ||
                    paramModifiers[i] == "in" || paramModifiers[i] == "ref readonly")
                {
                    signature.Append("byref ");
                }
                signature.Append(typeOnly.Replace(" ", ""));
                string text = paramTypes[i] + " " + paramNames[i];
                if (paramDefaults[i] != null) text += " = " + paramDefaults[i];
                parameters.Add(text);
            }
            signature.Append(')');

            string claimedName;
            if (!ClaimMemberName(ctx, cls, generatedName, state, name,
                    true, signature.ToString(), method.Name, out claimedName))
            {
                return;
            }
            name = claimedName;

            if (ctx.UnityMode && !string.IsNullOrEmpty(method.ContextMenu) &&
                method.ContextMenu.Trim().Length > 0)
            {
                if (unityBaseApplied &&
                    effectiveUnityBase == UnityBaseKind.MonoBehaviour)
                {
                    file.Usings.Add("UnityEngine");
                    AddLine(ctx, lines, level,
                        "[ContextMenu(\"" + EscapeString(method.ContextMenu.Trim()) + "\")]");
                }
                else
                {
                    ctx.Warn("警告 [" + cls.Name + "." + method.Name +
                        "] ContextMenuはMonoBehaviourが適用されたクラスでのみ使用できるため出力しません。");
                }
            }

            WriteXmlDoc(ctx, lines, level, name);
            StringBuilder sb = new StringBuilder();
            if (cls.Kind != ClassKind.Interface)
            {
                sb.Append(access).Append(' ');
                if (isStatic) sb.Append("static ");
                if (isAbstract) sb.Append("abstract ");
                else if (isOverride) sb.Append("override ");
                else if (isVirtual) sb.Append("virtual ");
            }
            sb.Append(returnType).Append(' ').Append(name)
                .Append('(').Append(string.Join(", ", parameters.ToArray())).Append(')');

            if (cls.Kind == ClassKind.Interface || isAbstract)
            {
                sb.Append(';');
                AddLine(ctx, lines, level, sb.ToString());
                return;
            }

            OpenBlock(ctx, lines, level, sb.ToString());
            if (coroutine)
            {
                AddLine(ctx, lines, level + 1, "yield break;");
            }
            else if (returnType != "void")
            {
                AddLine(ctx, lines, level + 1,
                    "throw new global::System.NotImplementedException();");
            }
            AddLine(ctx, lines, level, "}");
        }
    }
}
