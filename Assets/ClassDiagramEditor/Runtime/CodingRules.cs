using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ClassDiagramEditor.Core
{
    /// <summary>One structured coding rule extracted from a document.</summary>
    public sealed class CodingRuleItem
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Category = "その他";
        // Machine key, e.g. "naming.field". "note" items are never applied
        // automatically because their meaning could not be structured.
        public string Key = "note";
        public string Value = "";
        public string Description = "";
        public string OriginalText = "";
        public bool Enabled = true;
    }

    public sealed class CodingRuleSet
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name = "コード規約";
        public string SourceFile = "";
        public string OriginalText = "";
        public bool Enabled = true;
        // 0 means unset. Smaller numbers win when rule sets conflict.
        public int Priority = 0;
        public List<CodingRuleItem> Items = new List<CodingRuleItem>();
        // Notes dropped because the parser note cap was reached.
        // Surfaced to the user as a summary note; never silent.
        public int DroppedNoteCount = 0;
    }

    /// <summary>Effective rules after conflict resolution.</summary>
    public sealed class ResolvedRules
    {
        public Dictionary<string, string> Values = new Dictionary<string, string>();
        public List<string> Conflicts = new List<string>();

        public string Get(string key, string fallback)
        {
            string value;
            return Values.TryGetValue(key, out value) ? value : fallback;
        }

        public bool Has(string key)
        {
            return Values.ContainsKey(key);
        }

        private sealed class Candidate
        {
            public string Value;
            public string SetId;
            public string SetName;
            public int Priority;
        }

        public static ResolvedRules Build(List<CodingRuleSet> sets)
        {
            return Build(sets, null);
        }

        // conflictResolutions maps a rule key to the id of the rule set the
        // user explicitly chose for that key (the HTML tool's per-item
        // resolution). It is honoured before priorities; without it, a
        // conflict is resolved only when every candidate set has an
        // explicit priority and the smallest one is unique. Otherwise the
        // rule stays unapplied: never guess.
        public static ResolvedRules Build(List<CodingRuleSet> sets,
            Dictionary<string, string> conflictResolutions)
        {
            ResolvedRules resolved = new ResolvedRules();
            if (sets == null) return resolved;

            // Normalise resolution keys (trim) once.
            Dictionary<string, string> resolutions =
                new Dictionary<string, string>();
            if (conflictResolutions != null)
            {
                foreach (KeyValuePair<string, string> pair in conflictResolutions)
                {
                    if (string.IsNullOrEmpty(pair.Key)) continue;
                    resolutions[pair.Key.Trim()] =
                        pair.Value == null ? "" : pair.Value.Trim();
                }
            }

            Dictionary<string, List<Candidate>> byKey = new Dictionary<string, List<Candidate>>();
            for (int i = 0; i < sets.Count; i++)
            {
                CodingRuleSet set = sets[i];
                if (set == null || !set.Enabled || set.Items == null) continue;
                for (int j = 0; j < set.Items.Count; j++)
                {
                    CodingRuleItem item = set.Items[j];
                    if (item == null || !item.Enabled) continue;
                    string key = item.Key == null ? "" : item.Key.Trim();
                    if (key.Length == 0 || key == "note") continue;
                    string value = item.Value == null ? "" : item.Value.Trim();
                    string setName = set.Name ?? "";
                    if (value.Length == 0)
                    {
                        resolved.Conflicts.Add("規約警告 [" + key + "]: 「" +
                            setName + "」の値が空白のため、この規約は適用していません。");
                        continue;
                    }
                    if (!IsKnownKey(key))
                    {
                        resolved.Conflicts.Add("規約警告 [" + key + "]: 「" +
                            setName + "」のキーは未知のため、この規約は適用していません。確認してください。");
                        continue;
                    }
                    if (key.StartsWith("naming.") && !IsKnownNamingStyle(value))
                    {
                        resolved.Conflicts.Add("規約警告 [" + key + "]: 「" +
                            setName + "」の命名スタイル '" + value +
                            "' は未知のため、この規約は適用していません。確認してください。");
                        continue;
                    }
                    if (!IsValidValue(key, value))
                    {
                        resolved.Conflicts.Add("規約警告 [" + key + "]: 「" +
                            setName + "」の値 '" + value +
                            "' は不正なため、この規約は適用していません。確認してください。");
                        continue;
                    }
                    List<Candidate> list;
                    if (!byKey.TryGetValue(key, out list))
                    {
                        list = new List<Candidate>();
                        byKey[key] = list;
                    }
                    Candidate candidate = new Candidate();
                    candidate.Value = value;
                    candidate.SetId = set.Id ?? "";
                    candidate.SetName = setName;
                    candidate.Priority = set.Priority;
                    list.Add(candidate);
                }
            }

            foreach (KeyValuePair<string, List<Candidate>> pair in byKey)
            {
                List<Candidate> candidates = pair.Value;
                List<string> distinct = new List<string>();
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (!distinct.Contains(candidates[i].Value)) distinct.Add(candidates[i].Value);
                }
                if (distinct.Count == 1)
                {
                    resolved.Values[pair.Key] = distinct[0];
                    continue;
                }
                string chosenSetId;
                if (resolutions.TryGetValue(pair.Key, out chosenSetId) &&
                    chosenSetId.Length > 0)
                {
                    List<string> chosenValues = new List<string>();
                    string chosenSetName = "";
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].SetId == chosenSetId)
                        {
                            if (!chosenValues.Contains(candidates[i].Value))
                                chosenValues.Add(candidates[i].Value);
                            chosenSetName = candidates[i].SetName;
                        }
                    }
                    if (chosenValues.Count == 1)
                    {
                        resolved.Values[pair.Key] = chosenValues[0];
                        resolved.Conflicts.Add("規約競合 [" + pair.Key +
                            "]: 項目ごとの指定により「" + chosenSetName +
                            "」の値 '" + chosenValues[0] + "' を採用しました。");
                        continue;
                    }
                    if (chosenValues.Count > 1)
                    {
                        // The chosen set itself contains conflicting
                        // values for this key: never silently take the
                        // last one.
                        resolved.Conflicts.Add("規約競合 [" + pair.Key + "]: 指定された「" +
                            chosenSetName + "」の中でも値が競合しています (" +
                            string.Join(" / ", chosenValues.ToArray()) +
                            ")。未解決のため、この規約は適用していません。確認してください。");
                        continue;
                    }
                }
                bool allPrioritiesSet = true;
                int bestPriority = int.MaxValue;
                for (int i = 0; i < candidates.Count; i++)
                {
                    if (candidates[i].Priority <= 0) allPrioritiesSet = false;
                    else if (candidates[i].Priority < bestPriority)
                        bestPriority = candidates[i].Priority;
                }
                List<string> bestValues = new List<string>();
                string bestSet = "";
                if (allPrioritiesSet)
                {
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        if (candidates[i].Priority == bestPriority &&
                            !bestValues.Contains(candidates[i].Value))
                        {
                            bestValues.Add(candidates[i].Value);
                            bestSet = candidates[i].SetName;
                        }
                    }
                }
                if (allPrioritiesSet && bestValues.Count == 1)
                {
                    resolved.Values[pair.Key] = bestValues[0];
                    resolved.Conflicts.Add("規約競合 [" + pair.Key + "]: 優先順位により「" +
                        bestSet + "」の値 '" + bestValues[0] + "' を採用しました。");
                }
                else
                {
                    // Never guess: leave the rule unapplied until the user
                    // assigns priorities to every conflicting set or picks
                    // one set for this item.
                    resolved.Conflicts.Add("規約競合 [" + pair.Key + "]: 値が競合しています (" +
                        string.Join(" / ", distinct.ToArray()) +
                        ")。優先順位が未設定、同順位、または同一セット内で競合しているため、この規約は適用していません。");
                }
            }
            return resolved;
        }

        private static bool IsKnownKey(string key)
        {
            switch (key)
            {
                case "naming.class":
                case "naming.method":
                case "naming.field":
                case "naming.privateField":
                case "naming.property":
                case "naming.parameter":
                case "naming.constant":
                case "naming.interface":
                case "naming.enum":
                case "naming.struct":
                case "fieldAccess":
                case "indent":
                case "xmlDoc":
                case "memberOrder":
                case "usingOrder":
                case "namespaceStyle":
                case "braceStyle":
                    return true;
                default:
                    return false;
            }
        }

        // Values for non-naming keys are validated too: an imported
        // or hand-edited bundle must not silently enable nonsense
        // such as indent="abc", indent="100", fieldAccess="public",
        // braceStyle="foo" or a duplicated memberOrder.
        private static bool IsValidValue(string key, string value)
        {
            switch (key)
            {
                case "fieldAccess":
                    return value == "private";
                case "indent":
                    if (value == "tab") return true;
                    int indent;
                    return int.TryParse(value, out indent) &&
                        indent >= 1 && indent <= 16 &&
                        value == indent.ToString();
                case "braceStyle":
                    return value == "allman" || value == "kr";
                case "namespaceStyle":
                    return value == "fileScoped" || value == "block";
                case "usingOrder":
                    return value == "alphabetical" ||
                        value == "systemFirst";
                case "xmlDoc":
                    return value == "required" || value == "none" ||
                        value == "optional";
                case "memberOrder":
                    string[] tokens = value.Split(',');
                    if (tokens.Length == 0) return false;
                    List<string> seen = new List<string>();
                    for (int i = 0; i < tokens.Length; i++)
                    {
                        string token = tokens[i].Trim();
                        if (token != "constants" && token != "fields" &&
                            token != "properties" && token != "methods")
                            return false;
                        if (seen.Contains(token)) return false;
                        seen.Add(token);
                    }
                    return seen.Count > 0;
                default:
                    return true;
            }
        }

        private static bool IsKnownNamingStyle(string value)
        {
            switch (value)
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
                    return true;
                default:
                    return false;
            }
        }
    }

    public static class NamingUtil
    {
        public static List<string> SplitWords(string name)
        {
            List<string> words = new List<string>();
            if (string.IsNullOrEmpty(name)) return words;
            StringBuilder current = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (c == '_' || c == '-' || c == ' ')
                {
                    if (current.Length > 0)
                    {
                        words.Add(current.ToString());
                        current.Length = 0;
                    }
                    continue;
                }
                if (char.IsUpper(c) && current.Length > 0)
                {
                    char prev = current[current.Length - 1];
                    bool nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                    if (char.IsLower(prev) || char.IsDigit(prev) || (char.IsUpper(prev) && nextIsLower))
                    {
                        words.Add(current.ToString());
                        current.Length = 0;
                    }
                }
                current.Append(c);
            }
            if (current.Length > 0) words.Add(current.ToString());
            return words;
        }

        private static string Capitalize(string word)
        {
            if (word.Length == 0) return word;
            if (word.Length <= 2 && word == word.ToUpperInvariant()) return word;
            return char.ToUpperInvariant(word[0]) + word.Substring(1).ToLowerInvariant();
        }

        // Strip an existing m_ / s_ / _ prefix so re-applying a style
        // never doubles it (m_value must not become m_mValue).
        private static string StripPrefix(string name)
        {
            if (name.Length > 2 && name[1] == '_' &&
                (name[0] == 'm' || name[0] == 's') &&
                (char.IsLetter(name[2]) || name[2] == '_'))
            {
                return name.Substring(2);
            }
            int start = 0;
            while (start < name.Length && name[start] == '_') start++;
            return start > 0 && start < name.Length ? name.Substring(start) : name;
        }

        public static string Apply(string style, string name)
        {
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(style)) return name;
            style = style.Trim();
            List<string> words = SplitWords(StripPrefix(name));
            if (words.Count == 0) return name;
            StringBuilder pascal = new StringBuilder();
            for (int i = 0; i < words.Count; i++) pascal.Append(Capitalize(words[i]));
            string pascalText = pascal.ToString();
            string camelText = char.ToLowerInvariant(pascalText[0]) + pascalText.Substring(1);

            switch (style)
            {
                case "PascalCase": return pascalText;
                case "camelCase": return camelText;
                case "_camelCase": return "_" + camelText;
                case "m_camelCase": return "m_" + camelText;
                case "s_camelCase": return "s_" + camelText;
                case "UPPER_SNAKE_CASE":
                case "UPPER_SNAKE":
                    List<string> upper = new List<string>();
                    for (int i = 0; i < words.Count; i++) upper.Add(words[i].ToUpperInvariant());
                    return string.Join("_", upper.ToArray());
                case "snake_case":
                    List<string> lower = new List<string>();
                    for (int i = 0; i < words.Count; i++) lower.Add(words[i].ToLowerInvariant());
                    return string.Join("_", lower.ToArray());
                case "IPascalCase":
                case "I+PascalCase":
                    string baseName = pascalText;
                    if (baseName.Length > 1 && baseName[0] == 'I' && char.IsUpper(baseName[1]))
                    {
                        return baseName;
                    }
                    return "I" + baseName;
                default: return name;
            }
        }

        public static bool Matches(string style, string name)
        {
            if (string.IsNullOrEmpty(style) || string.IsNullOrEmpty(name)) return true;
            // Same basis as Apply: prefixes are stripped before conversion,
            // so Matches("m_camelCase", "m_value") is true and
            // Matches("camelCase", "m_value") is false.
            return Apply(style.Trim(), name) == name;
        }
    }

    /// <summary>
    /// Extracts structured rules from Markdown / plain text (including text
    /// extracted from a PDF). Lines whose meaning cannot be determined are
    /// kept as disabled "note" items for the user to review; they are never
    /// applied by guessing.
    /// </summary>
    public static class CodingRuleParser
    {
        private const int MaxNotes = 500;

        public static CodingRuleSet ParseText(string text, string sourceFile)
        {
            CodingRuleSet set = new CodingRuleSet();
            set.SourceFile = sourceFile ?? "";
            set.Name = string.IsNullOrEmpty(sourceFile)
                ? "コード規約"
                : Path.GetFileNameWithoutExtension(sourceFile);
            set.OriginalText = text ?? "";

            string[] lines = (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            bool inCodeBlock = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i].Trim();
                if (raw.StartsWith("```"))
                {
                    inCodeBlock = !inCodeBlock;
                    continue;
                }
                if (raw.Length == 0) continue;
                if (inCodeBlock)
                {
                    // Only rule-like code-block lines are kept as notes;
                    // ordinary example code must not consume the note
                    // budget or bury real rules.
                    string codeLine = CleanMarkdown(raw);
                    if (codeLine.Length >= 4 &&
                        (LooksLikeRule(codeLine) ||
                         CountRuleHints(codeLine) > 0 ||
                         DetectNamingStyle(codeLine,
                             codeLine.ToLowerInvariant()) != null))
                    {
                        AddNote(set, "コードブロック（未構造化）", codeLine, raw);
                    }
                    continue;
                }
                if (raw.StartsWith("#"))
                {
                    string heading = CleanMarkdown(raw.TrimStart('#'));
                    if (heading.Length >= 4)
                    {
                        // A heading can itself be a rule
                        // ("# クラス名はPascalCase"); structure it
                        // when possible and otherwise keep a note so
                        // it never silently disappears.
                        List<CodingRuleItem> headingItems =
                            TryParseStructuredList(heading);
                        int headingNaming = 0;
                        for (int m = 0; m < headingItems.Count; m++)
                        {
                            headingItems[m].OriginalText = raw;
                            AddStructured(set, headingItems[m]);
                            if (headingItems[m].Key.StartsWith("naming."))
                                headingNaming++;
                        }
                        if (headingItems.Count == 0 &&
                            (LooksLikeRule(heading) ||
                             CountRuleHints(heading) > 0 ||
                             DetectNamingStyle(heading,
                                 heading.ToLowerInvariant()) != null ||
                             DetectExplicitNamingKeys(heading,
                                 heading.ToLowerInvariant()).Count > 0 ||
                             CountStyleMentions(heading) > 0))
                        {
                            AddNote(set, "見出し（未構造化）",
                                heading, raw);
                        }
                        else if (headingItems.Count > 0 &&
                            NeedsOriginalNote(heading, headingItems,
                                headingNaming))
                        {
                            AddNote(set,
                                "見出し（複数規約を含む行・原文・未構造化）",
                                heading, raw);
                        }
                    }
                    continue;
                }
                if (raw.StartsWith("|"))
                {
                    // Markdown table rows: many rule documents are
                    // tables, so try to structure from the cell text
                    // first (e.g. "| クラス名 | PascalCase |").
                    List<string> cells = new List<string>();
                    string[] rawCells = raw.Split('|');
                    bool separator = true;
                    for (int c = 0; c < rawCells.Length; c++)
                    {
                        string cell = CleanMarkdown(rawCells[c]);
                        if (cell.Length == 0) continue;
                        cells.Add(cell);
                        string compactCell = cell.Replace("-", "")
                            .Replace(":", "").Replace(" ", "");
                        if (compactCell.Length > 0) separator = false;
                    }
                    if (cells.Count == 0 || separator) continue;
                    string tableLine = string.Join(" ", cells.ToArray());
                    List<CodingRuleItem> tableItems =
                        TryParseStructuredList(tableLine);
                    if (tableItems.Count > 0)
                    {
                        int namingItems = 0;
                        for (int c = 0; c < tableItems.Count; c++)
                        {
                            tableItems[c].OriginalText = raw;
                            AddStructured(set, tableItems[c]);
                            if (tableItems[c].Key.StartsWith("naming."))
                                namingItems++;
                        }
                        if (NeedsOriginalNote(tableLine, tableItems,
                                namingItems))
                        {
                            // The row may hold more rules than were
                            // structured; keep the original row as a
                            // note so nothing silently disappears.
                            AddNote(set,
                                "表（複数規約を含む行・原文・未構造化）",
                                tableLine, raw);
                        }
                        continue;
                    }
                    // Header rows and other non-rule rows are skipped;
                    // rule-like rows are kept as notes for review.
                    if (tableLine.Length >= 4 &&
                        (LooksLikeRule(tableLine) ||
                         CountRuleHints(tableLine) > 0 ||
                         DetectNamingStyle(tableLine,
                             tableLine.ToLowerInvariant()) != null ||
                         DetectExplicitNamingKeys(tableLine,
                             tableLine.ToLowerInvariant()).Count > 0 ||
                         CountStyleMentions(tableLine) > 0))
                    {
                        AddNote(set, "表（未構造化）", tableLine, raw);
                    }
                    continue;
                }
                string line = CleanMarkdown(raw);
                if (line.Length < 4) continue;

                // A line may contain several rules separated by 。 or ;.
                // Extract each segment, and also keep the original line
                // as a note so nothing is lost.
                List<string> segments = SplitSegments(line);
                if (segments.Count > 1)
                {
                    bool anyStructured = false;
                    for (int k = 0; k < segments.Count; k++)
                    {
                        List<CodingRuleItem> segmentItems =
                            TryParseStructuredList(segments[k]);
                        for (int m = 0; m < segmentItems.Count; m++)
                        {
                            segmentItems[m].OriginalText = raw;
                            AddStructured(set, segmentItems[m]);
                            anyStructured = true;
                        }
                    }
                    if (anyStructured || LooksLikeRule(line))
                    {
                        AddNote(set, "複数規約を含む行（原文・未構造化）",
                            line, raw);
                    }
                    continue;
                }

                List<CodingRuleItem> items = TryParseStructuredList(line);
                if (items.Count > 0)
                {
                    int namingItems = 0;
                    for (int m = 0; m < items.Count; m++)
                    {
                        items[m].OriginalText = raw;
                        AddStructured(set, items[m]);
                        if (items[m].Key.StartsWith("naming."))
                            namingItems++;
                    }
                    if (NeedsOriginalNote(line, items, namingItems))
                    {
                        // Possibly more rules in the same line than the
                        // one extracted: keep the original as a note too.
                        AddNote(set, "複数規約を含む行（原文・未構造化）",
                            line, raw);
                    }
                    continue;
                }

                if (LooksLikeRule(line) || CountRuleHints(line) > 0 ||
                    DetectNamingStyle(line, line.ToLowerInvariant()) != null ||
                    DetectExplicitNamingKeys(line,
                        line.ToLowerInvariant()).Count > 0 ||
                    CountStyleMentions(line) > 0)
                {
                    string category = line.Contains("禁止")
                        ? "禁止事項（未構造化）" : "その他（未構造化）";
                    AddNote(set, category, line, raw);
                }
            }
            if (set.DroppedNoteCount > 0)
            {
                CodingRuleItem summary = new CodingRuleItem();
                summary.Category = "その他（未構造化）";
                summary.Key = "note";
                summary.Value = "";
                summary.Description =
                    "未構造化ノートが上限" + MaxNotes +
                    "件を超えたため、他" + set.DroppedNoteCount +
                    "件を省略しました。原文を確認してください。";
                summary.OriginalText = summary.Description;
                summary.Enabled = false;
                set.Items.Add(summary);
            }
            return set;
        }

        // True when a line may contain more than was structured:
        // several rule hints, more naming targets or style mentions
        // than naming items, or an explicit field-access statement
        // that produced no fieldAccess item.
        private static bool NeedsOriginalNote(string line,
            List<CodingRuleItem> items, int namingItems)
        {
            string lower = line.ToLowerInvariant();
            if (CountRuleHints(line) >= 2) return true;
            if (DetectExplicitNamingKeys(line, lower).Count >
                namingItems) return true;
            if (CountStyleMentions(line) > namingItems) return true;
            if (IsFieldAccessRule(line, lower, true))
            {
                bool hasFieldAccess = false;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].Key == "fieldAccess")
                        hasFieldAccess = true;
                }
                if (!hasFieldAccess) return true;
            }
            return false;
        }

        // Style keyword mentions, counting compound styles once.
        // Unknown styles (kebab-case etc.) count too, so lines
        // naming them are kept as notes instead of vanishing.
        private static int CountStyleMentions(string line)
        {
            string lower = line.ToLowerInvariant()
                .Replace("\u2019", "'");
            string[] compounds = new string[]
            {
                "upper_snake_case", "upper_snake", "upper snake",
                "uppersnake", "screaming_snake", "screaming snake",
                "snake_case", "snake case", "snake-case",
                "m_camelcase", "s_camelcase", "_camelcase",
                "ipascalcase", "i+pascalcase"
            };
            int count = 0;
            for (int i = 0; i < compounds.Length; i++)
            {
                int index = 0;
                while ((index = lower.IndexOf(compounds[i], index,
                           StringComparison.Ordinal)) >= 0)
                {
                    count++;
                    lower = lower.Substring(0, index) + " " +
                        lower.Substring(index + compounds[i].Length);
                }
            }
            string[] singles = new string[]
            {
                "pascal", "camel", "kebab", "hungarian",
                "flatcase", "train case", "パスカル", "キャメル",
                "スネーク"
            };
            for (int i = 0; i < singles.Length; i++)
            {
                int index = 0;
                while ((index = lower.IndexOf(singles[i], index,
                           StringComparison.Ordinal)) >= 0)
                {
                    count++;
                    index += singles[i].Length;
                }
            }
            return count;
        }

        private static bool AddNote(CodingRuleSet set, string category,
            string description, string raw)
        {
            int notes = 0;
            for (int i = 0; i < set.Items.Count; i++)
            {
                if (set.Items[i].Key == "note")
                {
                    notes++;
                    if (set.Items[i].OriginalText == raw) return false;
                }
            }
            if (notes >= MaxNotes)
            {
                set.DroppedNoteCount++;
                return false;
            }
            CodingRuleItem note = new CodingRuleItem();
            note.Category = category;
            note.Key = "note";
            note.Value = "";
            note.Description = description;
            note.OriginalText = raw;
            note.Enabled = false;
            set.Items.Add(note);
            return true;
        }

        private static void AddStructured(CodingRuleSet set, CodingRuleItem item)
        {
            for (int j = 0; j < set.Items.Count; j++)
            {
                if (set.Items[j].Key == item.Key &&
                    set.Items[j].Value == item.Value)
                {
                    return;
                }
            }
            set.Items.Add(item);
        }

        private static List<string> SplitSegments(string line)
        {
            List<string> segments = new List<string>();
            string[] parts = line.Split(new char[] { '。', '；', ';' });
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length >= 4) segments.Add(part);
            }
            return segments;
        }

        private static int CountRuleHints(string line)
        {
            string lower = line.ToLowerInvariant();
            int hints = 0;
            if (line.Contains("インデント") || lower.Contains("indent")) hints++;
            if (DetectNamingStyle(line, lower) != null) hints++;
            if (lower.Contains("namespace") || line.Contains("名前空間")) hints++;
            if (lower.Contains("using")) hints++;
            if (lower.Contains("xml") || lower.Contains("summary")) hints++;
            if (line.Contains("順序") || line.Contains("順番")) hints++;
            if (line.Contains("波括弧") || lower.Contains("brace") ||
                lower.Contains("allman")) hints++;
            if (IsFieldAccessRule(line, lower, true)) hints++;
            return hints;
        }

        // Negated statements ("〜にしない", "〜を使わない",
        // "必須ではない", "禁止", "must not", ...) are never structured:
        // their exact intent must be confirmed by the user.
        private static bool HasNegation(string line)
        {
            string[] patterns = new string[]
            {
                "しない", "しません", "されな", "ではない", "でない",
                "ではなく", "ではありません", "ではございません",
                "使わない", "使用しない", "使用しません", "用いない",
                "使わず", "用いず", "付けない", "書かない",
                "禁止", "不要", "避けること", "避けて",
                "must not", "should not", "do not", "don't",
                "cannot", "can't", "can not",
                "no pascal", "no camel", "no snake", "no upper",
                "no m_camel", "no s_camel", "no _camel"
            };
            // Normalise the curly apostrophe so "don’t" matches.
            string lower = line.ToLowerInvariant()
                .Replace("\u2019", "'");
            for (int i = 0; i < patterns.Length; i++)
            {
                if (lower.Contains(patterns[i])) return true;
            }
            // English "not" / "never" as whole words, so "note" and
            // "whenever" are not mistaken for negations.
            string[] words = new string[] { "not", "never" };
            for (int w = 0; w < words.Length; w++)
            {
                int index = 0;
                while ((index = lower.IndexOf(words[w], index,
                           StringComparison.Ordinal)) >= 0)
                {
                    bool beforeOk = index == 0 ||
                        !char.IsLetter(lower[index - 1]);
                    int after = index + words[w].Length;
                    bool afterOk = after >= lower.Length ||
                                   !char.IsLetter(lower[after]);
                    if (beforeOk && afterOk) return true;
                    index += words[w].Length;
                }
            }
            return false;
        }

        private static string CleanMarkdown(string line)
        {
            string result = line.Trim();
            while (result.StartsWith("- ") || result.StartsWith("* ") || result.StartsWith("+ "))
            {
                result = result.Substring(2).Trim();
            }
            result = result.Replace("**", "").Replace("__", "").Replace("`", "");
            return result.Trim();
        }

        private static bool LooksLikeRule(string line)
        {
            return line.Contains("すること") || line.Contains("禁止") ||
                   line.Contains("必須") || line.Contains("推奨") ||
                   line.Contains("原則") || line.Contains("なければならない") ||
                   line.Contains("ものとする") || line.Contains("ください") ||
                   line.Contains("定める") || line.Contains("規約") ||
                   line.IndexOf("must", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("should", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("shall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("required", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static CodingRuleItem MakeItem(string category, string key, string value, string line)
        {
            CodingRuleItem item = new CodingRuleItem();
            item.Category = category;
            item.Key = key;
            item.Value = value;
            item.Description = line;
            item.Enabled = true;
            return item;
        }

        private static CodingRuleItem TryParseStructured(string line)
        {
            if (HasNegation(line)) return null;
            string lower = line.ToLowerInvariant();

            // Member order: only when fields, properties and methods
            // are all mentioned; missing groups are never guessed.
            if ((line.Contains("順序") || line.Contains("順番") || lower.Contains("order")) &&
                CountMemberTokens(line, lower) >= 3)
            {
                string order = DetectMemberOrder(line, lower);
                if (order.Length > 0) return MakeItem("コード構成", "memberOrder", order, line);
            }

            // Indent: only a number in a space/tab context counts
            // (chapter numbers etc. must not be picked up).
            if (line.Contains("インデント") || lower.Contains("indent"))
            {
                bool tabIndent = IsTabIndent(line, lower);
                int number = IndentSpaceNumber(line, lower);
                if (number < 0) number = IndentPlainNumber(line, lower);
                // Both an explicit tab indent and a space count in
                // the same statement is ambiguous: leave a note.
                // A mere tab-width mention ("タブ幅は8") is not a
                // tab indent and must not block the space count.
                if (tabIndent && number >= 1) return null;
                if (number >= 1 && number <= 16)
                {
                    return MakeItem("コード構成", "indent", number.ToString(), line);
                }
                if (tabIndent)
                {
                    return MakeItem("コード構成", "indent", "tab", line);
                }
            }

            // XML documentation: only with an explicit XML-doc context
            // (XMLドキュメント / XML Documentation / summary / ///).
            if (lower.Contains("xml") || lower.Contains("summary") ||
                line.Contains("ドキュメントコメント") || line.Contains("///"))
            {
                if (line.Contains("必須") || line.Contains("記述") || line.Contains("付ける") ||
                    line.Contains("付与") || line.Contains("書く") ||
                    lower.Contains("required") || lower.Contains("must"))
                {
                    return MakeItem("コード構成", "xmlDoc", "required", line);
                }
            }

            // Using order.
            if (lower.Contains("using"))
            {
                if (line.Contains("アルファベット") || lower.Contains("alphabetical"))
                {
                    return MakeItem("コード構成", "usingOrder", "alphabetical", line);
                }
                if (lower.Contains("system") &&
                    (line.Contains("先頭") || line.Contains("最初") || lower.Contains("first")))
                {
                    return MakeItem("コード構成", "usingOrder", "systemFirst", line);
                }
            }

            // Namespace style.
            if (lower.Contains("namespace") || line.Contains("名前空間"))
            {
                if (line.Contains("ファイルスコープ") || lower.Contains("file-scoped") ||
                    lower.Contains("file scoped"))
                {
                    return MakeItem("コード構成", "namespaceStyle", "fileScoped", line);
                }
                if (line.Contains("ブロック") || lower.Contains("block"))
                {
                    return MakeItem("コード構成", "namespaceStyle", "block", line);
                }
            }

            // Brace style.
            if (lower.Contains("allman"))
            {
                return MakeItem("コード構成", "braceStyle", "allman", line);
            }
            if (lower.Contains("k&r") || lower.Contains("kr style"))
            {
                return MakeItem("コード構成", "braceStyle", "kr", line);
            }
            if ((line.Contains("波括弧") || line.Contains("ブレース") || lower.Contains("brace")) &&
                (line.Contains("同じ行") || line.Contains("同一行")))
            {
                return MakeItem("コード構成", "braceStyle", "kr", line);
            }
            if ((line.Contains("波括弧") || line.Contains("ブレース") || lower.Contains("brace")) &&
                (line.Contains("次の行") || line.Contains("改行")))
            {
                return MakeItem("コード構成", "braceStyle", "allman", line);
            }

            // Field access modifier: only an explicit statement about
            // the field's own modifier counts. Sentences such as
            // "フィールドはprivateメソッドからアクセスする" describe
            // access from a method, not the field modifier.
            if (IsFieldAccessRule(line, lower, false) &&
                DetectNamingStyle(line, lower) == null)
            {
                return MakeItem("アクセス修飾子", "fieldAccess", "private", line);
            }

            // Naming rules.
            string style = DetectNamingStyle(line, lower);
            if (style != null)
            {
                List<string> explicitKeys = DetectExplicitNamingKeys(line, lower);
                string key = explicitKeys.Count == 1
                    ? explicitKeys[0] : DetectNamingKey(line, lower);
                if (key != null)
                {
                    return MakeItem("命名規則", key, style, line);
                }
            }
            return null;
        }

        // Structured extraction that can yield several rules from one
        // line, e.g. "クラス名とメソッド名はPascalCase" yields both
        // naming.class and naming.method. When each target carries its
        // own style ("クラス名はPascalCase、メソッド名はcamelCase",
        // including table rows joined with spaces), the style is
        // detected per target segment, never copied from the first.
        private static List<CodingRuleItem> TryParseStructuredList(string line)
        {
            List<CodingRuleItem> result = new List<CodingRuleItem>();
            if (line == null || HasNegation(line)) return result;
            string lower = line.ToLowerInvariant();
            List<KeyValuePair<int, string>> targets =
                DetectExplicitNamingTargets(line, lower);
            if (targets.Count > 0)
            {
                // Per-target segment styles first. A style stated
                // once for all targets ("クラス名とメソッド名は
                // PascalCase") is shared only with targets whose
                // segment carries no predicate of its own; a target
                // with its own statement ("クラス名は別表参照、
                // メソッド名はcamelCase") must never inherit the
                // other target's style by guessing.
                string[] segmentStyles = new string[targets.Count];
                string[] segments = new string[targets.Count];
                for (int i = 0; i < targets.Count; i++)
                {
                    int start = targets[i].Key;
                    int end = i + 1 < targets.Count
                        ? targets[i + 1].Key : line.Length;
                    segments[i] = line.Substring(start, end - start);
                    segmentStyles[i] = DetectNamingStyle(segments[i],
                        segments[i].ToLowerInvariant());
                }
                string headStyle = null;
                if (targets[0].Key > 0)
                {
                    string head = line.Substring(0, targets[0].Key);
                    headStyle = DetectNamingStyle(head,
                        head.ToLowerInvariant());
                }
                string lastStyle = segmentStyles[targets.Count - 1];
                for (int i = 0; i < targets.Count; i++)
                {
                    string style = segmentStyles[i];
                    if (style == null && i == 0 && headStyle != null)
                    {
                        // "PascalCaseをクラス名に用い、メソッド名は
                        // camelCase": the leading style belongs to
                        // the first target.
                        style = headStyle;
                    }
                    if (style == null &&
                        !SegmentHasOwnContent(segments[i]))
                    {
                        style = lastStyle != null
                            ? lastStyle : headStyle;
                    }
                    if (style != null)
                    {
                        result.Add(MakeItem("命名規則",
                            targets[i].Value, style, line));
                    }
                }
            }
            // An explicit field-access statement combined with
            // another rule ("フィールドはprivateとし、クラス名は
            // PascalCase") must not be dropped just because the
            // single-rule parser returned the other rule.
            if (IsFieldAccessRule(line, lower, true))
            {
                bool hasFieldAccess = false;
                for (int i = 0; i < result.Count; i++)
                {
                    if (result[i].Key == "fieldAccess")
                        hasFieldAccess = true;
                }
                if (!hasFieldAccess)
                {
                    result.Add(MakeItem("アクセス修飾子",
                        "fieldAccess", "private", line));
                }
            }
            CodingRuleItem single = TryParseStructured(line);
            if (single != null &&
                (result.Count == 0 ||
                 !single.Key.StartsWith("naming.")))
            {
                bool duplicate = false;
                for (int i = 0; i < result.Count; i++)
                {
                    if (result[i].Key == single.Key) duplicate = true;
                }
                if (!duplicate) result.Add(single);
            }
            return result;
        }

        // True when a target segment contains more than the target
        // phrase and connectors, i.e. it makes its own statement
        // ("クラス名は別表参照、", table cell "クラス名 別表 ").
        // Such a target must not inherit another target's style.
        private static bool SegmentHasOwnContent(string segment)
        {
            string rest = segment.ToLowerInvariant();
            string[] phrases = new string[]
            {
                "インターフェースの名前", "インターフェース名",
                "プライベートフィールドの名前",
                "フィールドの名前", "フィールドの命名",
                "プロパティの名前", "メソッドの名前",
                "クラスの名前", "構造体の名前", "列挙型の名前",
                "パラメータの名前", "引数の名前", "定数の名前",
                "インターフェースは", "プロパティは", "メソッドは",
                "フィールドは", "パラメータは", "クラスは",
                "構造体は", "列挙型は", "引数は", "定数は",
                "インターフェース名", "プロパティ名", "メソッド名",
                "フィールド名", "パラメータ名", "クラス名",
                "構造体名", "列挙型名", "引数名", "定数名",
                "interface name", "property name", "method name",
                "parameter name", "constant name", "field name",
                "class name", "struct name", "enum name",
                "private", "public", "プライベート", "定数",
                "および", "及び", "ならびに", "and", "と", "や",
                "・", "、", ",", " ", "\t", "　"
            };
            for (int i = 0; i < phrases.Length; i++)
                rest = rest.Replace(phrases[i], "");
            return rest.Trim().Length > 0;
        }

        // Explicit "<target>名" phrases, in order of appearance.
        private static List<string> DetectExplicitNamingKeys(
            string line, string lower)
        {
            List<KeyValuePair<int, string>> targets =
                DetectExplicitNamingTargets(line, lower);
            List<string> keys = new List<string>();
            for (int i = 0; i < targets.Count; i++)
                keys.Add(targets[i].Value);
            return keys;
        }

        private static List<KeyValuePair<int, string>>
            DetectExplicitNamingTargets(string line, string lower)
        {
            List<KeyValuePair<int, string>> found =
                new List<KeyValuePair<int, string>>();
            AddNamingTarget(found, line, lower, "クラス名", "class name",
                "naming.class");
            AddNamingTarget(found, line, lower, "メソッド名", "method name",
                "naming.method");
            AddNamingTarget(found, line, lower, "プロパティ名", "property name",
                "naming.property");
            AddNamingTarget(found, line, lower, "フィールド名", "field name",
                "naming.field");
            AddNamingTarget(found, line, lower, "引数名", "parameter name",
                "naming.parameter");
            AddNamingTarget(found, line, lower, "パラメータ名", "parameter name",
                "naming.parameter");
            AddNamingTarget(found, line, lower, "定数名", "constant name",
                "naming.constant");
            AddNamingTarget(found, line, lower, "インターフェース名",
                "interface name", "naming.interface");
            AddNamingTarget(found, line, lower, "列挙型名", "enum name",
                "naming.enum");
            AddNamingTarget(found, line, lower, "構造体名", "struct name",
                "naming.struct");
            // Implicit targets without 名: "クラスはPascalCase、
            // メソッドはcamelCase", "フィールドの名前は〜".
            AddNamingTarget(found, line, lower, "クラスの名前", null,
                "naming.class");
            AddNamingTarget(found, line, lower, "メソッドの名前", null,
                "naming.method");
            AddNamingTarget(found, line, lower, "プロパティの名前", null,
                "naming.property");
            AddNamingTarget(found, line, lower, "フィールドの名前", null,
                "naming.field");
            AddNamingTarget(found, line, lower, "フィールドの命名", null,
                "naming.field");
            AddNamingTarget(found, line, lower, "引数の名前", null,
                "naming.parameter");
            AddNamingTarget(found, line, lower, "パラメータの名前", null,
                "naming.parameter");
            AddNamingTarget(found, line, lower, "定数の名前", null,
                "naming.constant");
            AddNamingTarget(found, line, lower, "インターフェースの名前",
                null, "naming.interface");
            AddNamingTarget(found, line, lower, "列挙型の名前", null,
                "naming.enum");
            AddNamingTarget(found, line, lower, "構造体の名前", null,
                "naming.struct");
            AddNamingTarget(found, line, lower, "クラスは", null,
                "naming.class");
            AddNamingTarget(found, line, lower, "メソッドは", null,
                "naming.method");
            AddNamingTarget(found, line, lower, "プロパティは", null,
                "naming.property");
            AddNamingTarget(found, line, lower, "フィールドは", null,
                "naming.field");
            AddNamingTarget(found, line, lower, "引数は", null,
                "naming.parameter");
            AddNamingTarget(found, line, lower, "パラメータは", null,
                "naming.parameter");
            AddNamingTarget(found, line, lower, "定数は", null,
                "naming.constant");
            AddNamingTarget(found, line, lower, "インターフェースは",
                null, "naming.interface");
            AddNamingTarget(found, line, lower, "列挙型は", null,
                "naming.enum");
            AddNamingTarget(found, line, lower, "構造体は", null,
                "naming.struct");
            found.Sort(delegate (KeyValuePair<int, string> a,
                KeyValuePair<int, string> b)
            {
                return a.Key.CompareTo(b.Key);
            });
            List<KeyValuePair<int, string>> targets =
                new List<KeyValuePair<int, string>>();
            for (int i = 0; i < found.Count; i++)
            {
                bool seen = false;
                for (int j = 0; j < targets.Count; j++)
                {
                    if (targets[j].Key == found[i].Key &&
                        targets[j].Value == found[i].Value) seen = true;
                }
                if (!seen) targets.Add(found[i]);
            }
            return targets;
        }

        private static void AddNamingTarget(
            List<KeyValuePair<int, string>> found, string line, string lower,
            string japanese, string english, string key)
        {
            // Every occurrence counts: one line may state both
            // "privateフィールド名はm_camelCase" and
            // "publicフィールド名はcamelCase".
            AddNamingTargetOccurrences(found, lower, japanese, key);
            if (english != null)
                AddNamingTargetOccurrences(found, lower, english, key);
        }

        private static void AddNamingTargetOccurrences(
            List<KeyValuePair<int, string>> found, string lower,
            string phrase, string key)
        {
            int index = 0;
            while ((index = lower.IndexOf(phrase, index,
                       StringComparison.Ordinal)) >= 0)
            {
                string targetKey = key;
                if (targetKey == "naming.field")
                {
                    // "privateフィールド名" / "定数フィールド名"
                    // (and the English forms) target the specific
                    // keys, not the generic field key. The prefix
                    // must be adjacent (allowing "private static"
                    // and "定数の") and at a word boundary, so
                    // "semiprivate", "非定数", "privateメソッドで
                    // 使うフィールド名" and "定数を使うフィールド名"
                    // do not count.
                    string before = lower.Substring(0, index).TrimEnd();
                    if (EndsWithWord(before, "private") ||
                        EndsWithWord(before, "privateな") ||
                        before.EndsWith("プライベート") ||
                        before.EndsWith("プライベートな") ||
                        (before.EndsWith("static") &&
                         (EndsWithWord(
                              before.Substring(0,
                                  before.Length - "static".Length)
                                  .TrimEnd(), "private") ||
                          before.Substring(0,
                              before.Length - "static".Length)
                              .TrimEnd().EndsWith("プライベート"))))
                    {
                        targetKey = "naming.privateField";
                    }
                    else if ((before.EndsWith("定数") ||
                              before.EndsWith("定数の") ||
                              before.EndsWith("定数な")) &&
                             !before.EndsWith("非定数") &&
                             !before.EndsWith("非定数の") ||
                             EndsWithWord(before, "constant") ||
                             EndsWithWord(before, "const"))
                    {
                        targetKey = "naming.constant";
                    }
                }
                found.Add(new KeyValuePair<int, string>(index, targetKey));
                index += phrase.Length;
            }
        }

        // Suffix match at a word boundary: "semiprivate" does not
        // end with the word "private", "nonconstant" not with
        // "constant".
        private static bool EndsWithWord(string text, string word)
        {
            if (!text.EndsWith(word)) return false;
            int start = text.Length - word.Length;
            return start == 0 || !IsAsciiLetter(text[start - 1]);
        }

        private static bool IsFieldAccessRule(string line, string lower,
            bool explicitOnly)
        {
            bool mentionsField = line.Contains("フィールド") ||
                ContainsEnglish(lower, "field");
            bool mentionsPrivate = lower.Contains("private") ||
                line.Contains("プライベート");
            if (!mentionsField || !mentionsPrivate) return false;
            // Match on a space-free copy so spaced forms
            // ("フィールドは private とする", table cells joined
            // as "フィールド private") are recognised too.
            string compact = lower.Replace(" ", "").Replace("\t", "")
                .Replace("　", "");
            string[] explicitPatterns = new string[]
            {
                "フィールドはprivate", "フィールドをprivate",
                "フィールドはプライベート", "フィールドをプライベート",
                "フィールド:private", "フィールド：private",
                "フィールドprivate", "フィールドプライベート",
                "フィールドのアクセス修飾子はprivate",
                "フィールドのアクセス修飾子をprivate",
                "fieldsshouldbeprivate", "fieldsmustbeprivate",
                "fieldsareprivate", "fieldshouldbeprivate",
                "fieldmustbeprivate", "fieldaccessisprivate",
                "fieldaccess:private",
                "fieldaccessmodifierisprivate"
            };
            string[] prefixPatterns = new string[]
            {
                "privateフィールド", "プライベートフィールド"
            };
            if (MatchesFieldAccessPattern(compact, explicitPatterns))
                return true;
            if (!explicitOnly &&
                MatchesFieldAccessPattern(compact, prefixPatterns))
                return true;
            return false;
        }

        private static bool MatchesFieldAccessPattern(string compact,
            string[] patterns)
        {
            for (int i = 0; i < patterns.Length; i++)
            {
                int index = 0;
                while ((index = compact.IndexOf(patterns[i], index,
                           StringComparison.Ordinal)) >= 0)
                {
                    string after = compact.Substring(
                        index + patterns[i].Length);
                    if (!FieldAccessAfterIsNotModifier(after))
                        return true;
                    index += patterns[i].Length;
                }
            }
            return false;
        }

        // What follows the matched "private" must not show that
        // "private" modifies something else: a method/function
        // ("フィールドはprivateメソッドからアクセスする",
        // "private staticメソッド", "private関数から"), access
        // through a method ("privateフィールドへのアクセスは
        // メソッド経由とする"), or a naming target
        // ("privateフィールド名はm_camelCase").
        private static bool FieldAccessAfterIsNotModifier(string after)
        {
            string rest = after;
            // Skip intervening modifiers: private static メソッド,
            // privateなstaticメソッド, private static method.
            bool progressed = true;
            while (progressed)
            {
                progressed = false;
                string[] modifiers = new string[]
                {
                    "static", "な", "の"
                };
                for (int i = 0; i < modifiers.Length; i++)
                {
                    if (rest.StartsWith(modifiers[i]) &&
                        !rest.StartsWith("のアクセス") &&
                        !rest.StartsWith("の名前") &&
                        !rest.StartsWith("の命名"))
                    {
                        rest = rest.Substring(modifiers[i].Length);
                        progressed = true;
                    }
                }
            }
            if (rest.StartsWith("メソッド") ||
                rest.StartsWith("関数") ||
                rest.StartsWith("method") ||
                rest.StartsWith("function"))
                return true;
            if (after.StartsWith("へのアクセス") ||
                after.StartsWith("のアクセス") ||
                after.StartsWith("名") ||
                after.StartsWith("の名前") ||
                after.StartsWith("の命名"))
                return true;
            return false;
        }

        // "インデントは4" / "indent: 4" style: a bare number directly
        // after the indent keyword, where the context is unambiguous.
        private static int IndentPlainNumber(string line, string lower)
        {
            string[] keywords = new string[] { "インデント", "indent" };
            for (int k = 0; k < keywords.Length; k++)
            {
                int index = lower.IndexOf(keywords[k],
                    StringComparison.Ordinal);
                while (index >= 0)
                {
                    int i = index + keywords[k].Length;
                    // Skip separators and width words between the
                    // keyword and the number ("インデント幅は4",
                    // "インデントサイズは4", "Indent size is 4").
                    bool progressed = true;
                    while (progressed && i < line.Length)
                    {
                        progressed = false;
                        while (i < line.Length &&
                               (char.IsWhiteSpace(line[i]) ||
                                line[i] == ':' || line[i] == '：' ||
                                line[i] == '=' || line[i] == 'は' ||
                                line[i] == 'を' || line[i] == 'の'))
                        {
                            i++;
                            progressed = true;
                        }
                        string[] widthWords = new string[]
                        {
                            "サイズ", "幅", "size", "width"
                        };
                        for (int w = 0; w < widthWords.Length; w++)
                        {
                            if (i + widthWords[w].Length <= lower.Length &&
                                lower.Substring(i, widthWords[w].Length) ==
                                    widthWords[w])
                            {
                                i += widthWords[w].Length;
                                progressed = true;
                            }
                        }
                    }
                    if (i + 1 < lower.Length &&
                        lower.Substring(i, 2) == "is" &&
                        (i + 2 >= lower.Length ||
                         !IsAsciiLetter(lower[i + 2])))
                    {
                        i += 2;
                        while (i < line.Length &&
                               char.IsWhiteSpace(line[i])) i++;
                    }
                    int start = i;
                    long value = 0;
                    while (i < line.Length &&
                           ((line[i] >= '0' && line[i] <= '9') ||
                            (line[i] >= '０' && line[i] <= '９')))
                    {
                        int digit = line[i] >= '０'
                            ? line[i] - '０' : line[i] - '0';
                        value = value * 10 + digit;
                        i++;
                    }
                    if (i > start && value >= 1 && value <= 16)
                    {
                        // Reject version-like or decimal continuations
                        // and counters that are not a width
                        // ("インデントは4種類に分類される").
                        string after = i < lower.Length
                            ? lower.Substring(i).TrimStart() : "";
                        bool rejected =
                            ((after.StartsWith(".") ||
                              after.StartsWith("．")) &&
                             after.Length > 1 && char.IsDigit(after[1])) ||
                            after.StartsWith("種類") ||
                            after.StartsWith("段階") ||
                            after.StartsWith("種") ||
                            after.StartsWith("個") ||
                            after.StartsWith("回") ||
                            after.StartsWith("件") ||
                            after.StartsWith("types") ||
                            after.StartsWith("kinds") ||
                            after.StartsWith("categories");
                        if (!rejected) return (int)value;
                    }
                    index = lower.IndexOf(keywords[k], index + 1,
                        StringComparison.Ordinal);
                }
            }
            return -1;
        }

        private static int CountMemberTokens(string line, string lower)
        {
            int count = 0;
            if (line.Contains("フィールド") || ContainsEnglish(lower, "field")) count++;
            if (line.Contains("プロパティ") || lower.Contains("propert")) count++;
            if (line.Contains("メソッド") || ContainsEnglish(lower, "method")) count++;
            return count;
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        // English keyword with word boundaries (plural "s" allowed), so
        // e.g. "classification" does not count as "class".
        private static bool ContainsEnglish(string lower, string word)
        {
            int index = 0;
            while ((index = lower.IndexOf(word, index,
                       StringComparison.Ordinal)) >= 0)
            {
                bool beforeOk = index == 0 || !IsAsciiLetter(lower[index - 1]);
                int after = index + word.Length;
                bool afterOk = after >= lower.Length ||
                    !IsAsciiLetter(lower[after]) ||
                    (lower[after] == 's' &&
                     (after + 1 >= lower.Length ||
                      !IsAsciiLetter(lower[after + 1])));
                if (beforeOk && afterOk) return true;
                index += word.Length;
            }
            return false;
        }

        // A prefix token such as m_ / s_ at a word boundary, so
        // "enum_value" is not mistaken for an m_ prefix.
        private static bool HasPrefixToken(string lower, string prefix)
        {
            int index = 0;
            while ((index = lower.IndexOf(prefix, index,
                       StringComparison.Ordinal)) >= 0)
            {
                bool beforeOk = index == 0 ||
                    (!IsAsciiLetter(lower[index - 1]) &&
                     !char.IsDigit(lower[index - 1]) &&
                     lower[index - 1] != '_');
                int after = index + prefix.Length;
                bool afterOk = after < lower.Length &&
                    (char.IsLetter(lower[after]) || lower[after] == '_');
                if (beforeOk && afterOk) return true;
                index += prefix.Length;
            }
            return false;
        }

        private static string DetectMemberOrder(string line, string lower)
        {
            List<KeyValuePair<int, string>> found = new List<KeyValuePair<int, string>>();
            AddToken(found, line, lower, "定数", "constant", "constants");
            AddToken(found, line, lower, "フィールド", "field", "fields");
            AddToken(found, line, lower, "プロパティ", "propert", "properties");
            AddToken(found, line, lower, "メソッド", "method", "methods");
            found.Sort(delegate (KeyValuePair<int, string> a, KeyValuePair<int, string> b)
            {
                return a.Key.CompareTo(b.Key);
            });
            List<string> tokens = new List<string>();
            for (int i = 0; i < found.Count; i++)
            {
                if (!tokens.Contains(found[i].Value)) tokens.Add(found[i].Value);
            }
            // All three groups must be present; never guess the rest.
            if (!tokens.Contains("fields") || !tokens.Contains("properties") ||
                !tokens.Contains("methods"))
            {
                return "";
            }
            return string.Join(",", tokens.ToArray());
        }

        private static void AddToken(List<KeyValuePair<int, string>> found,
            string line, string lower, string japanese, string english, string token)
        {
            int index = line.IndexOf(japanese, StringComparison.Ordinal);
            int englishIndex = lower.IndexOf(english, StringComparison.Ordinal);
            if (index < 0 || (englishIndex >= 0 && englishIndex < index)) index = englishIndex;
            if (index >= 0) found.Add(new KeyValuePair<int, string>(index, token));
        }

        // Explicit tab indent statements only. A tab-width
        // mention ("タブ幅は8", "tab width is 8") is not a tab
        // indent and must not block a space count.
        private static bool IsTabIndent(string line, string lower)
        {
            string compact = lower.Replace(" ", "").Replace("\t", "")
                .Replace("　", "");
            string[] patterns = new string[]
            {
                "インデントはタブ", "インデントにタブ",
                "インデント:タブ", "インデント：タブ",
                "タブインデント", "インデントはtab",
                "indentistab", "indentwithtab", "tabsforindent",
                "indentwithtabs", "usetabs", "tabindent"
            };
            for (int i = 0; i < patterns.Length; i++)
            {
                if (compact.Contains(patterns[i])) return true;
            }
            return false;
        }

        // A number directly tied to spaces inside the clause that
        // mentions the indent, e.g. "インデントは4スペース",
        // "スペース4つ", "indent: 4 spaces". Numbers in other
        // clauses ("最大行長は100文字、インデントは4スペース")
        // and decimals ("0.5スペース") are ignored, as is the
        // "space" inside words such as "workspace".
        private static int IndentSpaceNumber(string line, string lower)
        {
            StringBuilder normalized = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c >= '０' && c <= '９') c = (char)('0' + (c - '０'));
                normalized.Append(c);
            }
            string text = normalized.ToString();
            string textLower = text.ToLowerInvariant();
            string[] keywords = new string[] { "インデント", "indent" };
            for (int k = 0; k < keywords.Length; k++)
            {
                int index = 0;
                while ((index = textLower.IndexOf(keywords[k], index,
                           StringComparison.Ordinal)) >= 0)
                {
                    int clauseStart = index;
                    while (clauseStart > 0 &&
                           text[clauseStart - 1] != '、' &&
                           text[clauseStart - 1] != '。' &&
                           text[clauseStart - 1] != ';' &&
                           text[clauseStart - 1] != '；')
                        clauseStart--;
                    int clauseEnd = index + keywords[k].Length;
                    while (clauseEnd < text.Length &&
                           text[clauseEnd] != '、' &&
                           text[clauseEnd] != '。' &&
                           text[clauseEnd] != ';' &&
                           text[clauseEnd] != '；')
                        clauseEnd++;
                    int found = SpaceNumberInClause(
                        text.Substring(clauseStart,
                            clauseEnd - clauseStart));
                    if (found >= 0) return found;
                    index += keywords[k].Length;
                }
            }
            return -1;
        }

        private static int SpaceNumberInClause(string clause)
        {
            string lower = clause.ToLowerInvariant();
            for (int i = 0; i < clause.Length; i++)
            {
                if (!char.IsDigit(clause[i])) continue;
                int start = i;
                while (i < clause.Length && char.IsDigit(clause[i])) i++;
                int value;
                if (!int.TryParse(clause.Substring(start, i - start),
                        out value))
                {
                    i--;
                    continue;
                }
                // Decimals are not a space count: "0.5スペース"
                // must not yield 5, and "4.5スペース" not 4.
                bool decimalPart =
                    (start >= 2 && clause[start - 1] == '.' &&
                     char.IsDigit(clause[start - 2])) ||
                    (i + 1 < clause.Length && clause[i] == '.' &&
                     char.IsDigit(clause[i + 1]));
                if (decimalPart || value < 1)
                {
                    i--;
                    continue;
                }
                string after = lower.Substring(i).TrimStart();
                string before = lower.Substring(0, start).TrimEnd();
                bool afterSpace = after.StartsWith("スペース") ||
                    after.StartsWith("文字") ||
                    (after.StartsWith("spaces") &&
                     (after.Length == 6 ||
                      !IsAsciiLetter(after[6]))) ||
                    (after.StartsWith("space") &&
                     (after.Length == 5 ||
                      !IsAsciiLetter(after[5])));
                bool beforeSpace = before.EndsWith("スペース") ||
                    EndsWithWord(before, "space") ||
                    EndsWithWord(before, "spaces");
                if (afterSpace || beforeSpace) return value;
                i--;
            }
            return -1;
        }

        private static string DetectNamingStyle(string line, string lower)
        {
            if (lower.Contains("upper_snake") || lower.Contains("upper snake") ||
                lower.Contains("uppersnake") ||
                lower.Contains("screaming_snake") ||
                lower.Contains("screaming snake") ||
                line.Contains("大文字スネーク") || line.Contains("全て大文字") ||
                line.Contains("すべて大文字"))
            {
                return "UPPER_SNAKE_CASE";
            }
            if (HasPrefixToken(lower, "m_"))
            {
                return "m_camelCase";
            }
            if (lower.Contains("s_camel") ||
                (HasPrefixToken(lower, "s_") &&
                 (lower.Contains("static") || line.Contains("静的") ||
                  line.Contains("フィールド") ||
                  ContainsEnglish(lower, "field"))))
            {
                return "s_camelCase";
            }
            if (lower.Contains("_camel") ||
                ((line.Contains("アンダースコア") || lower.Contains("underscore")) &&
                 (line.Contains("先頭") || line.Contains("接頭") ||
                  lower.Contains("prefix"))))
            {
                return "_camelCase";
            }
            if (lower.Contains("snake_case") || lower.Contains("snake case") ||
                lower.Contains("snake-case") ||
                line.Contains("スネークケース") ||
                line.Contains("スネーク"))
            {
                return "snake_case";
            }
            if (lower.Contains("ipascal") || lower.Contains("i+pascal"))
            {
                return "IPascalCase";
            }
            if (lower.Contains("pascal") || line.Contains("パスカル"))
            {
                if (line.Contains("インターフェース") || ContainsEnglish(lower, "interface"))
                {
                    if (line.Contains("Iを") || line.Contains("I を") ||
                        lower.Contains("prefix i") || line.Contains("接頭"))
                    {
                        return "IPascalCase";
                    }
                }
                return "PascalCase";
            }
            if (lower.Contains("camel") || line.Contains("キャメル"))
            {
                return "camelCase";
            }
            if ((line.Contains("インターフェース") || ContainsEnglish(lower, "interface")) &&
                (line.Contains("Iから") || line.Contains("I から") || line.Contains("Iで始")))
            {
                return "IPascalCase";
            }
            return null;
        }

        // Specific member keywords win over generic ones (class etc.),
        // so "クラスのメソッド名はPascalCase" targets methods.
        private static string DetectNamingKey(string line, string lower)
        {
            if (line.Contains("引数") || line.Contains("パラメータ") ||
                ContainsEnglish(lower, "parameter"))
                return "naming.parameter";
            if (line.Contains("メソッド") || ContainsEnglish(lower, "method"))
                return "naming.method";
            if (line.Contains("プロパティ") || lower.Contains("propert"))
                return "naming.property";
            if (line.Contains("フィールド") || ContainsEnglish(lower, "field") ||
                line.Contains("メンバ変数") || line.Contains("メンバー変数"))
            {
                // Only an adjacent prefix counts: "定数を使う
                // フィールド" is a field, "privateメソッドで使う
                // フィールド" is not a private field.
                string compact = lower.Replace(" ", "")
                    .Replace("\t", "").Replace("　", "");
                if ((compact.Contains("定数フィールド") ||
                     compact.Contains("定数のフィールド")) &&
                    !compact.Contains("非定数フィールド") &&
                    !compact.Contains("非定数のフィールド"))
                    return "naming.constant";
                if (compact.Contains("privateフィールド") ||
                    compact.Contains("privatestaticフィールド") ||
                    compact.Contains("プライベートフィールド"))
                    return "naming.privateField";
                return "naming.field";
            }
            if (line.Contains("定数") || ContainsEnglish(lower, "constant") ||
                ContainsEnglish(lower, "const"))
                return "naming.constant";
            if (line.Contains("インターフェース") || ContainsEnglish(lower, "interface"))
                return "naming.interface";
            if (line.Contains("列挙") || ContainsEnglish(lower, "enum"))
                return "naming.enum";
            if (line.Contains("構造体") || ContainsEnglish(lower, "struct"))
                return "naming.struct";
            if (line.Contains("クラス") || ContainsEnglish(lower, "class"))
                return "naming.class";
            return null;
        }
    }

    /// <summary>
    /// Best-effort local PDF text extraction (FlateDecode streams and
    /// Tj/TJ text operators). Scanned PDFs and PDFs whose fonts use custom
    /// encodings without a usable ToUnicode map yield little or no text;
    /// callers must then tell the user OCR is required. Nothing is uploaded.
    /// </summary>
    public static class PdfTextExtractor
    {
        private const int MaxDecodedStreamBytes = 10 * 1024 * 1024;

        public static string ExtractText(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";
            string raw = BytesToLatin1(bytes);
            // The header need not be at offset 0; the PDF spec allows
            // leading junk, so accept %PDF within the first 1024 bytes.
            int headerIndex = raw.IndexOf("%PDF", 0,
                Math.Min(1024, raw.Length), StringComparison.Ordinal);
            if (headerIndex < 0) return "";

            StringBuilder result = new StringBuilder();
            int searchFrom = headerIndex;
            while (searchFrom < raw.Length && result.Length < MaxDecodedStreamBytes)
            {
                int streamIndex = raw.IndexOf("stream", searchFrom, StringComparison.Ordinal);
                if (streamIndex < 0) break;
                // Skip the "stream" inside "endstream".
                if (streamIndex >= 3 && raw.Substring(streamIndex - 3, 3) == "end")
                {
                    searchFrom = streamIndex + 6;
                    continue;
                }
                int dataStart = streamIndex + 6;
                if (dataStart < raw.Length && raw[dataStart] == '\r') dataStart++;
                if (dataStart < raw.Length && raw[dataStart] == '\n') dataStart++;
                int endIndex = raw.IndexOf("endstream", dataStart, StringComparison.Ordinal);
                if (endIndex < 0) break;
                int dataEnd = endIndex;
                while (dataEnd > dataStart && (raw[dataEnd - 1] == '\n' || raw[dataEnd - 1] == '\r'))
                {
                    dataEnd--;
                }
                // Inspect the stream dictionary for its filter.
                // Unsupported filters (DCTDecode, JPXDecode, ...) are
                // skipped rather than treated as text.
                string filter = StreamFilter(raw, streamIndex);
                byte[] streamBytes = new byte[Math.Max(0, dataEnd - dataStart)];
                Array.Copy(bytes, dataStart, streamBytes, 0, streamBytes.Length);
                string content = null;
                if (filter == null)
                {
                    content = BytesToLatin1(streamBytes);
                }
                else if (filter == "flate")
                {
                    byte[] decoded = TryInflate(streamBytes);
                    if (decoded != null) content = BytesToLatin1(decoded);
                }
                if (content != null) ExtractTextOperators(content, result);
                searchFrom = endIndex + 9;
            }

            string text = result.ToString().Trim();
            if (text.Length == 0) return "";
            // Quality check over non-whitespace characters only, so
            // line breaks do not dilute the printable ratio. Short but
            // clean text is a success; mojibake is not.
            int total = 0;
            int printable = 0;
            int replacement = 0;
            int control = 0;
            int latinSupplement = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (char.IsWhiteSpace(c)) continue;
                total++;
                if (c == '\uFFFD') replacement++;
                else if (char.IsControl(c)) control++;
                else
                {
                    printable++;
                    if (c >= '\u00C0' && c <= '\u00FF') latinSupplement++;
                }
            }
            if (total == 0) return "";
            if ((double)replacement / total > 0.05) return "";
            if ((double)control / total > 0.10) return "";
            if ((double)latinSupplement / total > 0.35) return "";
            if ((double)printable / total < 0.7) return "";
            // Metadata-only scraps (title/author/etc.) are not body
            // text; require at least one body-like line.
            if (!HasBodyLikeLine(text)) return "";
            return text;
        }

        private static bool HasBodyLikeLine(string text)
        {
            string[] lines = text.Replace("\r\n", "\n")
                .Replace('\r', '\n').Split('\n');
            int mediumLines = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string lower = line.ToLowerInvariant();
                bool metadata = lower.StartsWith("title") ||
                    lower.StartsWith("author") ||
                    lower.StartsWith("creator") ||
                    lower.StartsWith("producer") ||
                    lower.StartsWith("creationdate") ||
                    lower.StartsWith("moddate") ||
                    lower.StartsWith("subject") ||
                    lower.StartsWith("keywords") ||
                    lower.Contains("xmp:") || lower.Contains("pdf:") ||
                    lower.Contains("dc:") || lower.Contains("rdf:");
                if (metadata) continue;
                // One rule-like line is enough: a short PDF whose
                // whole body is "Indent: 4 spaces" or
                // "Brace style: Allman" is a valid extraction.
                bool ruleLike = line.Contains("規約") ||
                    line.Contains("インデント") ||
                    line.Contains("名前空間") ||
                    line.Contains("波括弧") ||
                    line.Contains("クラス") ||
                    line.Contains("メソッド") ||
                    line.Contains("フィールド") ||
                    line.Contains("プロパティ") ||
                    line.Contains("定数") ||
                    line.Contains("スペース") ||
                    line.Contains("タブ") ||
                    line.Contains("すること") ||
                    line.Contains("禁止") || line.Contains("必須") ||
                    lower.Contains("indent") ||
                    lower.Contains("brace") ||
                    lower.Contains("allman") ||
                    lower.Contains("pascal") ||
                    lower.Contains("camel") ||
                    lower.Contains("snake") ||
                    lower.Contains("namespace") ||
                    lower.Contains("using") ||
                    lower.Contains("xml") ||
                    lower.Contains("summary") ||
                    lower.Contains("naming") ||
                    lower.Contains("field") ||
                    lower.Contains("method") ||
                    lower.Contains("class");
                if (ruleLike) return true;
                if (line.Length >= 20)
                {
                    return true;
                }
                if (line.Length >= 8) mediumLines++;
            }
            return mediumLines >= 2;
        }

        // Returns null for an unfiltered stream, "flate" for
        // FlateDecode, or "unsupported" for any other filter.
        private static string StreamFilter(string raw, int streamIndex)
        {
            int windowStart = raw.LastIndexOf("endstream", streamIndex,
                StringComparison.Ordinal);
            // Wide window: stream dictionaries can be large, and a
            // narrow window would miss /Filter and treat compressed
            // data as plain text.
            windowStart = Math.Max(windowStart + 9, streamIndex - 65536);
            if (windowStart < 0 || windowStart > streamIndex) windowStart = 0;
            string dict = raw.Substring(windowStart, streamIndex - windowStart);
            int filterIndex = dict.LastIndexOf("/Filter", StringComparison.Ordinal);
            if (filterIndex < 0) return null;
            string rest = dict.Substring(filterIndex);
            if (rest.Contains("FlateDecode") || rest.Contains("/Fl") ||
                rest.Contains("/Flate"))
            {
                // A filter array mixing FlateDecode with something else
                // is not handled.
                if (rest.Contains("Decode") &&
                    !rest.Contains("FlateDecode") &&
                    !rest.Contains("/Flate"))
                {
                    return "unsupported";
                }
                string[] unsupported = new string[]
                {
                    "DCTDecode", "JPXDecode", "CCITTFaxDecode",
                    "JBIG2Decode", "LZWDecode", "RunLengthDecode",
                    "ASCII85Decode", "ASCIIHexDecode", "Crypt"
                };
                for (int i = 0; i < unsupported.Length; i++)
                {
                    if (rest.Contains(unsupported[i])) return "unsupported";
                }
                return "flate";
            }
            return "unsupported";
        }

        private static string BytesToLatin1(byte[] bytes)
        {
            if (bytes == null) return "";
            char[] chars = new char[bytes.Length];
            for (int i = 0; i < bytes.Length; i++) chars[i] = (char)bytes[i];
            return new string(chars);
        }

        private static byte[] TryInflate(byte[] data)
        {
            if (data == null || data.Length < 2) return null;
            int[] offsets = new int[] { 2, 0 };
            for (int i = 0; i < offsets.Length; i++)
            {
                try
                {
                    using (MemoryStream input = new MemoryStream(data, offsets[i], data.Length - offsets[i]))
                    using (DeflateStream deflate = new DeflateStream(input, CompressionMode.Decompress))
                    using (MemoryStream output = new MemoryStream())
                    {
                        byte[] buffer = new byte[81920];
                        int read;
                        while ((read = deflate.Read(buffer, 0, buffer.Length)) > 0)
                        {
                            if (output.Length + read > MaxDecodedStreamBytes)
                            {
                                return null;
                            }
                            output.Write(buffer, 0, read);
                        }
                        if (output.Length > 0) return output.ToArray();
                    }
                }
                catch
                {
                    // Not a deflate stream; try the next offset.
                }
            }
            return null;
        }

        private static void ExtractTextOperators(string content, StringBuilder result)
        {
            List<string> pending = new List<string>();
            int i = 0;
            while (i < content.Length)
            {
                char c = content[i];
                if (c == '(')
                {
                    string literal;
                    i = ReadLiteralString(content, i, out literal);
                    pending.Add(literal);
                    continue;
                }
                if (c == '<' && i + 1 < content.Length && content[i + 1] != '<')
                {
                    int close = content.IndexOf('>', i);
                    if (close > i)
                    {
                        string hex = content.Substring(i + 1, close - i - 1)
                            .Replace(" ", "").Replace("\n", "").Replace("\r", "").Replace("\t", "");
                        pending.Add(DecodeHexString(hex));
                        i = close + 1;
                        continue;
                    }
                }
                if (char.IsLetter(c) || c == '\'' || c == '"')
                {
                    int start = i;
                    while (i < content.Length &&
                           (char.IsLetterOrDigit(content[i]) || content[i] == '\'' || content[i] == '"' || content[i] == '*'))
                    {
                        i++;
                    }
                    string op = content.Substring(start, i - start);
                    if (op == "Tj" || op == "'" || op == "\"")
                    {
                        if (pending.Count > 0)
                        {
                            result.Append(pending[pending.Count - 1]);
                            result.Append('\n');
                        }
                        pending.Clear();
                    }
                    else if (op == "TJ")
                    {
                        for (int j = 0; j < pending.Count; j++) result.Append(pending[j]);
                        result.Append('\n');
                        pending.Clear();
                    }
                    else if (op == "ET" || op == "BT")
                    {
                        pending.Clear();
                    }
                    continue;
                }
                i++;
            }
        }

        private static int ReadLiteralString(string content, int start, out string value)
        {
            List<byte> bytes = new List<byte>();
            int depth = 1;
            int i = start + 1;
            while (i < content.Length && depth > 0)
            {
                char c = content[i++];
                if (c == '\\' && i < content.Length)
                {
                    char esc = content[i++];
                    switch (esc)
                    {
                        case 'n': bytes.Add((byte)'\n'); break;
                        case 'r': bytes.Add((byte)'\r'); break;
                        case 't': bytes.Add((byte)'\t'); break;
                        case 'b': bytes.Add((byte)'\b'); break;
                        case 'f': bytes.Add((byte)'\f'); break;
                        case '(':
                        case ')':
                        case '\\':
                            bytes.Add((byte)esc);
                            break;
                        case '\n':
                            break;
                        case '\r':
                            if (i < content.Length && content[i] == '\n') i++;
                            break;
                        default:
                            if (esc >= '0' && esc <= '7')
                            {
                                int code = esc - '0';
                                for (int k = 0; k < 2 && i < content.Length &&
                                     content[i] >= '0' && content[i] <= '7'; k++)
                                {
                                    code = code * 8 + (content[i++] - '0');
                                }
                                bytes.Add((byte)code);
                            }
                            else
                            {
                                bytes.Add((byte)esc);
                            }
                            break;
                    }
                    continue;
                }
                if (c == '(')
                {
                    depth++;
                    bytes.Add((byte)c);
                }
                else if (c == ')')
                {
                    depth--;
                    if (depth > 0) bytes.Add((byte)c);
                }
                else
                {
                    bytes.Add((byte)c);
                }
            }
            value = DecodePdfBytes(bytes.ToArray());
            return i;
        }

        private static string DecodeHexString(string hex)
        {
            if (hex.Length % 2 == 1) hex += "0";
            List<byte> bytes = new List<byte>();
            for (int i = 0; i + 1 < hex.Length; i += 2)
            {
                int value;
                if (int.TryParse(hex.Substring(i, 2),
                        System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture, out value))
                {
                    bytes.Add((byte)value);
                }
            }
            return DecodePdfBytes(bytes.ToArray());
        }

        private static string DecodePdfBytes(byte[] bytes)
        {
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
            {
                return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            }
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
            {
                return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            }
            return Encoding.UTF8.GetString(bytes);
        }
    }

    /// <summary>Rule sets plus the user's per-item conflict choices.</summary>
    public sealed class CodingRuleBundle
    {
        public List<CodingRuleSet> Sets = new List<CodingRuleSet>();
        // Rule key -> id of the set the user chose for that key.
        public Dictionary<string, string> ConflictResolutions =
            new Dictionary<string, string>();
    }

    /// <summary>
    /// Coding-rule JSON shared with the external HTML tool. Export writes
    /// the HTML tool's shape (fileName / rawText / rules / needsConfirm /
    /// priority null when unset / conflictResolutions) alongside this
    /// package's keys (name / sourceFile / originalText / items), and
    /// import accepts either shape. Rule keys and naming-style values are
    /// translated between the two tools' spellings on the way through.
    /// </summary>
    public static class CodingRuleSerializer
    {
        public static string Serialize(List<CodingRuleSet> sets)
        {
            return Serialize(sets, null);
        }

        public static string Serialize(List<CodingRuleSet> sets,
            Dictionary<string, string> conflictResolutions)
        {
            Dictionary<string, object> root = new Dictionary<string, object>();
            root["format"] = "coding-rules";
            root["version"] = 1.0;
            List<object> list = new List<object>();
            if (sets != null)
            {
                for (int i = 0; i < sets.Count; i++)
                {
                    CodingRuleSet set = sets[i];
                    if (set == null) continue;
                    Dictionary<string, object> item = new Dictionary<string, object>();
                    item["id"] = set.Id ?? "";
                    item["name"] = set.Name ?? "";
                    item["sourceFile"] = set.SourceFile ?? "";
                    item["fileName"] = string.IsNullOrEmpty(set.SourceFile)
                        ? (set.Name ?? "") : set.SourceFile;
                    item["originalText"] = set.OriginalText ?? "";
                    item["rawText"] = set.OriginalText ?? "";
                    item["enabled"] = set.Enabled;
                    // The HTML tool spells "priority unset" as null.
                    item["priority"] = set.Priority > 0
                        ? (object)(double)set.Priority : null;
                    List<object> items = new List<object>();
                    if (set.Items != null)
                    {
                        for (int j = 0; j < set.Items.Count; j++)
                        {
                            CodingRuleItem rule = set.Items[j];
                            if (rule == null) continue;
                            string ruleKey = rule.Key == null
                                ? "" : rule.Key.Trim();
                            bool needsConfirm = ruleKey.Length == 0 ||
                                ruleKey == "note";
                            Dictionary<string, object> ruleItem =
                                new Dictionary<string, object>();
                            ruleItem["id"] = rule.Id ?? "";
                            ruleItem["category"] = rule.Category ?? "";
                            ruleItem["key"] = needsConfirm ? "" : HtmlKey(ruleKey);
                            ruleItem["label"] = LabelFor(ruleKey);
                            ruleItem["value"] = HtmlValue(ruleKey,
                                rule.Value == null ? "" : rule.Value.Trim());
                            ruleItem["description"] = rule.Description ?? "";
                            ruleItem["originalText"] = rule.OriginalText ?? "";
                            ruleItem["enabled"] = rule.Enabled && !needsConfirm;
                            ruleItem["needsConfirm"] = needsConfirm;
                            items.Add(ruleItem);
                        }
                    }
                    item["rules"] = items;
                    item["items"] = items;
                    list.Add(item);
                }
            }
            root["ruleSets"] = list;
            Dictionary<string, object> resolutions =
                new Dictionary<string, object>();
            if (conflictResolutions != null)
            {
                foreach (KeyValuePair<string, string> pair in conflictResolutions)
                {
                    if (string.IsNullOrEmpty(pair.Key)) continue;
                    resolutions[HtmlKey(pair.Key.Trim())] =
                        pair.Value == null ? "" : pair.Value.Trim();
                }
            }
            root["conflictResolutions"] = resolutions;
            return MiniJson.Write(root);
        }

        public static List<CodingRuleSet> Deserialize(string json)
        {
            return DeserializeBundle(json).Sets;
        }

        public static CodingRuleBundle DeserializeBundle(string json)
        {
            CodingRuleBundle bundle = new CodingRuleBundle();
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new FormatException(
                    "コード規約JSONが空です。");
            }
            Dictionary<string, object> root = JsonUtil.AsDict(MiniJson.Parse(json));
            if (root == null)
            {
                throw new FormatException(
                    "コード規約JSONのルートはオブジェクトである必要があります。");
            }
            if (!root.ContainsKey("ruleSets") && !root.ContainsKey("sets") &&
                !root.ContainsKey("rules"))
            {
                throw new FormatException(
                    "コード規約JSONではありません（ruleSetsキーがありません）。");
            }
            // A wrongly typed HTML key must not hide a valid core
            // key (and vice versa): take the first key that actually
            // holds a list.
            List<object> list = GetTypedList(root,
                "ruleSets", "sets", "rules");
            if (list == null)
            {
                throw new FormatException(
                    "コード規約JSONのruleSetsは配列である必要があります。");
            }
            List<bool> priorityIsSet = new List<bool>();
            HashSet<string> seenSetIds = new HashSet<string>();
            HashSet<string> seenItemIds = new HashSet<string>();
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    Dictionary<string, object> item = JsonUtil.AsDict(list[i]);
                    if (item == null) continue;
                    CodingRuleSet set = new CodingRuleSet();
                    set.Id = JsonUtil.GetString(item, set.Id, "id");
                    if (string.IsNullOrWhiteSpace(set.Id) ||
                        !seenSetIds.Add(set.Id.Trim()))
                    {
                        set.Id = Guid.NewGuid().ToString("N");
                        seenSetIds.Add(set.Id);
                    }
                    else
                    {
                        set.Id = set.Id.Trim();
                    }
                    // HTML shape wins over the core shape: the HTML
                    // tool edits fileName/rawText/rules and keeps the
                    // core keys as unknown keys, so stale core values
                    // must not overwrite HTML edits. A wrongly typed
                    // HTML value falls back to the core value instead
                    // of silently emptying the field.
                    string fileName = GetTypedString(item, null,
                        "fileName");
                    string coreSourceFile = GetTypedString(item, null,
                        "sourceFile");
                    set.SourceFile = fileName ?? coreSourceFile ?? "";
                    string nameValue = GetTypedString(item, null, "name");
                    if (!string.IsNullOrEmpty(fileName) &&
                        coreSourceFile != null &&
                        fileName != coreSourceFile)
                    {
                        // The HTML tool edited fileName while the
                        // core sourceFile/name stayed stale; reflect
                        // the edit in the display name too.
                        set.Name = fileName;
                    }
                    else if (nameValue != null)
                    {
                        set.Name = nameValue;
                    }
                    else
                    {
                        set.Name = string.IsNullOrEmpty(set.SourceFile)
                            ? "コード規約" : set.SourceFile;
                    }
                    set.OriginalText = GetTypedString(item, "",
                        "rawText", "originalText");
                    set.Enabled = JsonUtil.GetBool(item, true, "enabled");
                    object priority = JsonUtil.Get(item, "priority");
                    bool priorityIsNumber = priority is double &&
                        !double.IsNaN((double)priority) &&
                        !double.IsInfinity((double)priority);
                    set.Priority = priorityIsNumber
                        ? (int)Math.Max(-1000000, Math.Min(1000000,
                            Math.Round((double)priority)))
                        : 0;
                    // Priority 0 means "unset" in this package's shape
                    // and is only a real priority in a purely HTML-shaped
                    // set (null = unset there). In mixed files a 0 must
                    // never become the highest priority.
                    bool htmlOnly = (item.ContainsKey("rules") ||
                                     item.ContainsKey("rawText") ||
                                     item.ContainsKey("fileName")) &&
                                    !item.ContainsKey("items") &&
                                    !item.ContainsKey("originalText") &&
                                    !item.ContainsKey("sourceFile");
                    // priorityIsSet stays index-aligned with
                    // bundle.Sets: non-object elements are skipped by
                    // both, so flags never shift onto another set.
                    priorityIsSet.Add(priorityIsNumber &&
                        (set.Priority != 0 || htmlOnly));
                    if (!priorityIsNumber || (set.Priority == 0 && !htmlOnly))
                    {
                        set.Priority = 0;
                    }
                    List<object> items = GetTypedList(item,
                        "rules", "items");
                    if (items != null)
                    {
                        for (int j = 0; j < items.Count; j++)
                        {
                            Dictionary<string, object> ruleItem =
                                JsonUtil.AsDict(items[j]);
                            if (ruleItem == null) continue;
                            CodingRuleItem rule = new CodingRuleItem();
                            rule.Id = JsonUtil.GetString(ruleItem, rule.Id, "id");
                            if (string.IsNullOrWhiteSpace(rule.Id) ||
                                !seenItemIds.Add(rule.Id.Trim()))
                            {
                                rule.Id = Guid.NewGuid().ToString("N");
                                seenItemIds.Add(rule.Id);
                            }
                            else
                            {
                                rule.Id = rule.Id.Trim();
                            }
                            rule.Category = JsonUtil.GetString(ruleItem,
                                "その他", "category");
                            string key = JsonUtil.GetString(ruleItem, "", "key");
                            bool needsConfirm = JsonUtil.GetBool(ruleItem,
                                false, "needsConfirm");
                            rule.Key = needsConfirm || key.Trim().Length == 0
                                ? "note" : CoreKey(key.Trim());
                            rule.Value = CoreValue(rule.Key,
                                JsonUtil.GetString(ruleItem, "", "value")).Trim();
                            rule.Description = JsonUtil.GetString(ruleItem,
                                "", "description");
                            rule.OriginalText = JsonUtil.GetString(ruleItem,
                                rule.Description, "originalText");
                            rule.Enabled = !needsConfirm &&
                                JsonUtil.GetBool(ruleItem, true, "enabled");
                            set.Items.Add(rule);
                        }
                    }
                    bundle.Sets.Add(set);
                }
            }
            NormalizePriorities(bundle.Sets, priorityIsSet);
            Dictionary<string, object> resolutions = JsonUtil.AsDict(
                JsonUtil.Get(root, "conflictResolutions"));
            if (resolutions != null)
            {
                foreach (KeyValuePair<string, object> pair in resolutions)
                {
                    string setId = pair.Value as string;
                    if (!string.IsNullOrWhiteSpace(setId) &&
                        !string.IsNullOrWhiteSpace(pair.Key))
                    {
                        bundle.ConflictResolutions[CoreKey(pair.Key.Trim())] =
                            setId.Trim();
                    }
                }
            }
            return bundle;
        }

        // First key (exact, then case-insensitive) whose value is a
        // usable string/scalar. Wrongly typed values (object, array)
        // are skipped so a valid alias key can still be read.
        private static string GetTypedString(
            Dictionary<string, object> dict, string fallback,
            params string[] keys)
        {
            if (dict == null || keys == null) return fallback;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    object value = null;
                    bool found = false;
                    if (pass == 0)
                    {
                        found = dict.TryGetValue(keys[i], out value);
                    }
                    else
                    {
                        foreach (KeyValuePair<string, object> pair in dict)
                        {
                            if (string.Equals(pair.Key, keys[i],
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                value = pair.Value;
                                found = true;
                                break;
                            }
                        }
                    }
                    if (!found || value == null) continue;
                    string s = value as string;
                    if (s != null) return s;
                    if (value is bool)
                        return (bool)value ? "true" : "false";
                    if (value is double)
                    {
                        return ((double)value).ToString(
                            System.Globalization.CultureInfo
                                .InvariantCulture);
                    }
                    // Object/array: wrong type, try the next key.
                }
            }
            return fallback;
        }

        // First key whose value is actually a list (a single object
        // is wrapped). Wrongly typed values are skipped.
        private static List<object> GetTypedList(
            Dictionary<string, object> dict, params string[] keys)
        {
            if (dict == null || keys == null) return null;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < keys.Length; i++)
                {
                    object value = null;
                    bool found = false;
                    if (pass == 0)
                    {
                        found = dict.TryGetValue(keys[i], out value);
                    }
                    else
                    {
                        foreach (KeyValuePair<string, object> pair in dict)
                        {
                            if (string.Equals(pair.Key, keys[i],
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                value = pair.Value;
                                found = true;
                                break;
                            }
                        }
                    }
                    if (!found || value == null) continue;
                    List<object> list = value as List<object>;
                    if (list != null) return list;
                    if (value is Dictionary<string, object>)
                        return new List<object> { value };
                }
            }
            return null;
        }

        // The HTML tool allows any number as a priority (smaller wins,
        // null means unset); this package treats 0 as unset and requires
        // positive priorities. If an imported file uses 0 or negative
        // priorities, shift every set priority up by the same amount so
        // the ordering and ties the user chose are preserved.
        private static void NormalizePriorities(List<CodingRuleSet> sets,
            List<bool> priorityIsSet)
        {
            if (sets == null) return;
            int min = int.MaxValue;
            for (int i = 0; i < sets.Count; i++)
            {
                if (sets[i] != null && i < priorityIsSet.Count &&
                    priorityIsSet[i] && sets[i].Priority < min)
                {
                    min = sets[i].Priority;
                }
            }
            if (min == int.MaxValue) return;
            if (min > 0)
            {
                for (int i = 0; i < sets.Count; i++)
                {
                    if (sets[i] != null &&
                        !(i < priorityIsSet.Count && priorityIsSet[i]))
                    {
                        sets[i].Priority = 0;
                    }
                }
                return;
            }
            int shift = 1 - min;
            for (int i = 0; i < sets.Count; i++)
            {
                if (sets[i] == null) continue;
                if (i < priorityIsSet.Count && priorityIsSet[i])
                    sets[i].Priority += shift;
                else
                    sets[i].Priority = 0;
            }
        }

        private static string HtmlKey(string key)
        {
            switch (key == null ? "" : key.Trim())
            {
                case "naming.constant": return "naming.const";
                case "naming.parameter": return "naming.param";
                case "fieldAccess": return "access.field";
                case "indent": return "structure.indent";
                case "xmlDoc": return "structure.xmlDoc";
                case "memberOrder": return "structure.memberOrder";
                case "usingOrder": return "structure.usingOrder";
                case "namespaceStyle": return "structure.namespaceStyle";
                case "braceStyle": return "structure.braceStyle";
                default: return key == null ? "" : key.Trim();
            }
        }

        private static string CoreKey(string key)
        {
            switch (key == null ? "" : key.Trim())
            {
                case "naming.const": return "naming.constant";
                case "naming.param": return "naming.parameter";
                case "access.field": return "fieldAccess";
                case "structure.indent": return "indent";
                case "structure.xmlDoc": return "xmlDoc";
                case "structure.memberOrder": return "memberOrder";
                case "structure.usingOrder": return "usingOrder";
                case "structure.namespaceStyle": return "namespaceStyle";
                case "structure.braceStyle": return "braceStyle";
                default: return key == null ? "" : key.Trim();
            }
        }

        private static string HtmlValue(string key, string value)
        {
            if (value == null) return "";
            value = value.Trim();
            if (key == "namespaceStyle" && value == "fileScoped") return "file";
            if (value == "UPPER_SNAKE_CASE") return "UPPER_SNAKE";
            if (value == "IPascalCase") return "I+PascalCase";
            return value;
        }

        private static string CoreValue(string key, string value)
        {
            if (value == null) return "";
            value = value.Trim();
            if (key == "namespaceStyle" && value == "file") return "fileScoped";
            if (value == "UPPER_SNAKE") return "UPPER_SNAKE_CASE";
            if (value == "I+PascalCase") return "IPascalCase";
            return value;
        }

        private static string LabelFor(string key)
        {
            switch (key)
            {
                case "naming.class": return "クラス名の命名";
                case "naming.method": return "メソッド名の命名";
                case "naming.field": return "フィールド名の命名";
                case "naming.privateField": return "privateフィールド名の命名";
                case "naming.property": return "プロパティ名の命名";
                case "naming.parameter": return "引数名の命名";
                case "naming.constant": return "定数名の命名";
                case "naming.interface": return "インターフェース名の命名";
                case "naming.enum": return "Enum名の命名";
                case "naming.struct": return "Struct名の命名";
                case "fieldAccess": return "フィールドのアクセス修飾子";
                case "indent": return "インデント";
                case "xmlDoc": return "XMLドキュメントコメント";
                case "memberOrder": return "メンバーの配置順序";
                case "usingOrder": return "using の順序";
                case "namespaceStyle": return "名前空間の記述方法";
                case "braceStyle": return "波括弧のスタイル";
                default: return "未分類の記述";
            }
        }
    }
}
