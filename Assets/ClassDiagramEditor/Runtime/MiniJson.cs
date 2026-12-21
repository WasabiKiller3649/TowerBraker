using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ClassDiagramEditor.Core
{
    /// <summary>
    /// Minimal JSON parser/writer with no external dependencies.
    /// Values are Dictionary&lt;string, object&gt;, List&lt;object&gt;, string,
    /// double, bool or null.
    /// </summary>
    public static class MiniJson
    {
        public const int MaxDepth = 200;

        public static object Parse(string text)
        {
            if (text == null) throw new FormatException("JSON text is null.");
            // Accept a UTF-8 BOM decoded into the string.
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            Parser parser = new Parser(text);
            parser.SkipWhitespace();
            object value = parser.ParseValue(0);
            parser.SkipWhitespace();
            if (!parser.AtEnd)
            {
                throw new FormatException("Unexpected trailing characters at position " + parser.Position + ".");
            }
            return value;
        }

        public static string Write(object value)
        {
            StringBuilder sb = new StringBuilder();
            WriteValue(sb, value, 0);
            sb.Append('\n');
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value, int depth)
        {
            if (depth > MaxDepth)
            {
                throw new FormatException(
                    "JSON nesting exceeds the maximum depth of " + MaxDepth + ".");
            }
            if (value == null)
            {
                sb.Append("null");
                return;
            }
            string s = value as string;
            if (s != null)
            {
                WriteString(sb, s);
                return;
            }
            if (value is bool)
            {
                sb.Append((bool)value ? "true" : "false");
                return;
            }
            if (value is double || value is float || value is int || value is long)
            {
                double d = Convert.ToDouble(value, CultureInfo.InvariantCulture);
                if (double.IsNaN(d) || double.IsInfinity(d))
                {
                    // Never emit invalid JSON tokens for non-finite numbers.
                    sb.Append('0');
                    return;
                }
                if (d == Math.Floor(d) && Math.Abs(d) < 1000000000000000.0)
                {
                    sb.Append(((long)d).ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                }
                return;
            }
            Dictionary<string, object> dict = value as Dictionary<string, object>;
            if (dict != null)
            {
                if (dict.Count == 0)
                {
                    sb.Append("{}");
                    return;
                }
                sb.Append("{\n");
                bool first = true;
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    if (!first) sb.Append(",\n");
                    first = false;
                    Indent(sb, depth + 1);
                    WriteString(sb, pair.Key);
                    sb.Append(": ");
                    WriteValue(sb, pair.Value, depth + 1);
                }
                sb.Append('\n');
                Indent(sb, depth);
                sb.Append('}');
                return;
            }
            List<object> list = value as List<object>;
            if (list != null)
            {
                if (list.Count == 0)
                {
                    sb.Append("[]");
                    return;
                }
                // Keep short lists of primitives on one line.
                bool primitive = true;
                for (int i = 0; i < list.Count; i++)
                {
                    if (list[i] is Dictionary<string, object> || list[i] is List<object>)
                    {
                        primitive = false;
                        break;
                    }
                }
                if (primitive)
                {
                    sb.Append('[');
                    for (int i = 0; i < list.Count; i++)
                    {
                        if (i > 0) sb.Append(", ");
                        WriteValue(sb, list[i], depth + 1);
                    }
                    sb.Append(']');
                    return;
                }
                sb.Append("[\n");
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0) sb.Append(",\n");
                    Indent(sb, depth + 1);
                    WriteValue(sb, list[i], depth + 1);
                }
                sb.Append('\n');
                Indent(sb, depth);
                sb.Append(']');
                return;
            }
            WriteString(sb, value.ToString());
        }

        private static void Indent(StringBuilder sb, int depth)
        {
            for (int i = 0; i < depth; i++) sb.Append("  ");
        }

        private static void WriteString(StringBuilder sb, string value)
        {
            sb.Append('"');
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            sb.Append('"');
        }

        private sealed class Parser
        {
            private readonly string text;
            private int pos;

            public Parser(string text)
            {
                this.text = text;
            }

            public int Position { get { return pos; } }
            public bool AtEnd { get { return pos >= text.Length; } }

            public void SkipWhitespace()
            {
                while (pos < text.Length)
                {
                    char c = text[pos];
                    if (c == ' ' || c == '\t' || c == '\n' || c == '\r') pos++;
                    else break;
                }
            }

            public object ParseValue(int depth)
            {
                if (depth > MaxDepth)
                {
                    throw Error("JSON nesting exceeds the maximum depth of " +
                        MaxDepth + ".");
                }
                if (AtEnd) throw Error("Unexpected end of JSON.");
                char c = text[pos];
                if (c == '{') return ParseObject(depth);
                if (c == '[') return ParseArray(depth);
                if (c == '"') return ParseString();
                if (c == 't') { Expect("true"); return true; }
                if (c == 'f') { Expect("false"); return false; }
                if (c == 'n') { Expect("null"); return null; }
                return ParseNumber();
            }

            private FormatException Error(string message)
            {
                return new FormatException(message + " (position " + pos + ")");
            }

            private void Expect(string literal)
            {
                if (pos + literal.Length > text.Length ||
                    string.Compare(text, pos, literal, 0, literal.Length, StringComparison.Ordinal) != 0)
                {
                    throw Error("Expected '" + literal + "'.");
                }
                pos += literal.Length;
            }

            private Dictionary<string, object> ParseObject(int depth)
            {
                Dictionary<string, object> dict = new Dictionary<string, object>();
                pos++; // {
                SkipWhitespace();
                if (!AtEnd && text[pos] == '}')
                {
                    pos++;
                    return dict;
                }
                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || text[pos] != '"') throw Error("Expected object key.");
                    string key = ParseString();
                    SkipWhitespace();
                    if (AtEnd || text[pos] != ':') throw Error("Expected ':' after object key.");
                    pos++;
                    SkipWhitespace();
                    dict[key] = ParseValue(depth + 1);
                    SkipWhitespace();
                    if (AtEnd) throw Error("Unterminated object.");
                    if (text[pos] == ',')
                    {
                        pos++;
                        continue;
                    }
                    if (text[pos] == '}')
                    {
                        pos++;
                        return dict;
                    }
                    throw Error("Expected ',' or '}' in object.");
                }
            }

            private List<object> ParseArray(int depth)
            {
                List<object> list = new List<object>();
                pos++; // [
                SkipWhitespace();
                if (!AtEnd && text[pos] == ']')
                {
                    pos++;
                    return list;
                }
                while (true)
                {
                    SkipWhitespace();
                    list.Add(ParseValue(depth + 1));
                    SkipWhitespace();
                    if (AtEnd) throw Error("Unterminated array.");
                    if (text[pos] == ',')
                    {
                        pos++;
                        continue;
                    }
                    if (text[pos] == ']')
                    {
                        pos++;
                        return list;
                    }
                    throw Error("Expected ',' or ']' in array.");
                }
            }

            private string ParseString()
            {
                StringBuilder sb = new StringBuilder();
                pos++; // opening quote
                while (true)
                {
                    if (AtEnd) throw Error("Unterminated string.");
                    char c = text[pos++];
                    if (c == '"') return sb.ToString();
                    if (c != '\\')
                    {
                        sb.Append(c);
                        continue;
                    }
                    if (AtEnd) throw Error("Unterminated escape sequence.");
                    char esc = text[pos++];
                    switch (esc)
                    {
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        case '/': sb.Append('/'); break;
                        case 'b': sb.Append('\b'); break;
                        case 'f': sb.Append('\f'); break;
                        case 'n': sb.Append('\n'); break;
                        case 'r': sb.Append('\r'); break;
                        case 't': sb.Append('\t'); break;
                        case 'u':
                            if (pos + 4 > text.Length) throw Error("Invalid unicode escape.");
                            string hex = text.Substring(pos, 4);
                            pos += 4;
                            int code;
                            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                throw Error("Invalid unicode escape.");
                            }
                            sb.Append((char)code);
                            break;
                        default:
                            throw Error("Invalid escape sequence '\\" + esc + "'.");
                    }
                }
            }

            private double ParseNumber()
            {
                int start = pos;
                if (!AtEnd && text[pos] == '-') pos++;
                while (!AtEnd && char.IsDigit(text[pos])) pos++;
                if (!AtEnd && text[pos] == '.')
                {
                    pos++;
                    while (!AtEnd && char.IsDigit(text[pos])) pos++;
                }
                if (!AtEnd && (text[pos] == 'e' || text[pos] == 'E'))
                {
                    pos++;
                    if (!AtEnd && (text[pos] == '+' || text[pos] == '-')) pos++;
                    while (!AtEnd && char.IsDigit(text[pos])) pos++;
                }
                if (start == pos) throw Error("Unexpected character '" + text[pos] + "'.");
                string number = text.Substring(start, pos - start);
                double value;
                if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    throw Error("Invalid number '" + number + "'.");
                }
                return value;
            }
        }
    }

    /// <summary>Tolerant accessors used by the importers to absorb format differences.</summary>
    public static class JsonUtil
    {
        public static Dictionary<string, object> AsDict(object value)
        {
            return value as Dictionary<string, object>;
        }

        public static List<object> AsList(object value)
        {
            List<object> list = value as List<object>;
            if (list != null) return list;
            if (value == null) return null;
            return new List<object> { value };
        }

        public static object Get(Dictionary<string, object> dict, params string[] keys)
        {
            if (dict == null || keys == null) return null;
            // Canonical-key priority, matching the list lookup: for
            // each key in order, an exact spelling wins first, then a
            // case variant of that same key, before any alias key is
            // considered. So {"IsStatic":false,"static":true} reads
            // the canonical false instead of reviving the legacy
            // true, and {"FromId":"","sourceId":"a"} keeps the
            // deliberate empty canonical value. A null value means
            // "not specified" and falls through; empty string and
            // empty array are real values.
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                object value;
                if (dict.TryGetValue(keys[i], out value) && value != null)
                    return value;
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    if (pair.Value != null &&
                        string.Equals(pair.Key, keys[i], StringComparison.OrdinalIgnoreCase))
                    {
                        return pair.Value;
                    }
                }
            }
            return null;
        }

        public static bool Has(Dictionary<string, object> dict, params string[] keys)
        {
            if (dict == null || keys == null) return false;
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] != null && dict.ContainsKey(keys[i])) return true;
            }
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                foreach (KeyValuePair<string, object> pair in dict)
                {
                    if (string.Equals(pair.Key, keys[i], StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static string GetString(Dictionary<string, object> dict, string fallback, params string[] keys)
        {
            object value = Get(dict, keys);
            if (value == null) return fallback;
            string s = value as string;
            if (s != null) return s;
            if (value is bool) return (bool)value ? "true" : "false";
            if (value is double) return ((double)value).ToString(CultureInfo.InvariantCulture);
            return fallback;
        }

        public static bool GetBool(Dictionary<string, object> dict, bool fallback, params string[] keys)
        {
            object value = Get(dict, keys);
            if (value is bool) return (bool)value;
            string s = value as string;
            if (s != null)
            {
                string trimmed = s.Trim().ToLowerInvariant();
                if (trimmed == "none" || trimmed == "no" ||
                    trimmed == "off" || trimmed == "disabled" ||
                    trimmed == "disable" || trimmed == "inactive" ||
                    trimmed == "0" || trimmed.Length == 0)
                {
                    return false;
                }
                if (trimmed == "yes" || trimmed == "on" ||
                    trimmed == "enabled" || trimmed == "enable" ||
                    trimmed == "active" || trimmed == "1")
                {
                    return true;
                }
                bool parsed;
                if (bool.TryParse(s, out parsed)) return parsed;
            }
            if (value is double) return (double)value != 0.0;
            return fallback;
        }

        public static double GetDouble(Dictionary<string, object> dict, double fallback, params string[] keys)
        {
            object value = Get(dict, keys);
            if (value is double) return (double)value;
            string s = value as string;
            if (s != null)
            {
                double parsed;
                if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                {
                    return parsed;
                }
            }
            return fallback;
        }

        public static List<string> GetStringList(Dictionary<string, object> dict, params string[] keys)
        {
            List<string> result = new List<string>();
            object value = Get(dict, keys);
            string single = value as string;
            if (single != null)
            {
                AddSplitTopLevel(result, single);
                return result;
            }
            List<object> list = AsList(value);
            if (list == null) return result;
            for (int i = 0; i < list.Count; i++)
            {
                string item = list[i] as string;
                if (item != null)
                {
                    // A single element may itself be a comma separated
                    // list, e.g. "IFoo<int, string>, IDisposable".
                    AddSplitTopLevel(result, item);
                }
                else if (list[i] is Dictionary<string, object>)
                {
                    // Object form, e.g. {"name":"A","value":1} -> "A = 1".
                    Dictionary<string, object> entry =
                        (Dictionary<string, object>)list[i];
                    string name = GetString(entry, "", "name", "label", "key");
                    if (name.Trim().Length > 0)
                    {
                        object entryValue = Get(entry, "value", "val", "initialValue");
                        if (entryValue != null)
                        {
                            string valueText = entryValue as string;
                            if (valueText == null && entryValue is double)
                            {
                                double d = (double)entryValue;
                                valueText = d == Math.Floor(d) &&
                                    !double.IsNaN(d) && !double.IsInfinity(d)
                                    ? ((long)d).ToString(CultureInfo.InvariantCulture)
                                    : d.ToString(CultureInfo.InvariantCulture);
                            }
                            else if (valueText == null && entryValue is bool)
                            {
                                valueText = (bool)entryValue ? "true" : "false";
                            }
                            if (valueText != null && valueText.Trim().Length > 0)
                            {
                                result.Add(name.Trim() + " = " + valueText.Trim());
                                continue;
                            }
                        }
                        result.Add(name.Trim());
                    }
                }
                else if (list[i] is double)
                {
                    result.Add(((double)list[i]).ToString(
                        CultureInfo.InvariantCulture));
                }
                else if (list[i] is bool)
                {
                    result.Add((bool)list[i] ? "true" : "false");
                }
                // Nested lists and other shapes are skipped, never
                // stringified into type names.
            }
            return result;
        }

        // Canonical-key lookup for string lists: the first key that is
        // present with a non-null value wins, even when it is empty.
        // An empty canonical list/string is a deliberate deletion and
        // must not revive stale alias content; alias keys are only
        // read when the canonical key is absent or null. (The name is
        // kept for API compatibility.)
        public static List<string> GetStringListFirstNonEmpty(
            Dictionary<string, object> dict, params string[] keys)
        {
            if (dict == null || keys == null) return new List<string>();
            for (int i = 0; i < keys.Length; i++)
            {
                if (keys[i] == null) continue;
                if (Has(dict, keys[i]) && Get(dict, keys[i]) != null)
                {
                    return GetStringList(dict, keys[i]);
                }
            }
            return new List<string>();
        }

        private static void AddSplitTopLevel(List<string> result, string text)
        {
            if (text == null) return;
            int angleDepth = 0;
            int parenDepth = 0;
            int bracketDepth = 0;
            int braceDepth = 0;
            bool inString = false;
            bool inChar = false;
            int start = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (inString || inChar)
                {
                    if (c == '\\') i++;
                    else if (inString && c == '"') inString = false;
                    else if (inChar && c == '\'') inChar = false;
                    continue;
                }
                if (c == '"') inString = true;
                else if (c == '\'') inChar = true;
                else if (c == '<') angleDepth++;
                else if (c == '>') { if (angleDepth > 0) angleDepth--; }
                else if (c == '(') parenDepth++;
                else if (c == ')') { if (parenDepth > 0) parenDepth--; }
                else if (c == '[') bracketDepth++;
                else if (c == ']') { if (bracketDepth > 0) bracketDepth--; }
                else if (c == '{') braceDepth++;
                else if (c == '}') { if (braceDepth > 0) braceDepth--; }
                else if (c == ',' && angleDepth == 0 && parenDepth == 0 &&
                         bracketDepth == 0 && braceDepth == 0)
                {
                    string part = text.Substring(start, i - start).Trim();
                    if (part.Length > 0) result.Add(part);
                    start = i + 1;
                }
            }
            string last = text.Substring(start).Trim();
            if (last.Length > 0) result.Add(last);
        }
    }
}
