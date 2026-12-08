using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace CaseDoku.Core
{
    // Writes a case file in exactly the layout Tools/LevelGen and Tools/CaseCheck write with System.Text.Json
    // (public fields in declaration order, 1-space indent, nulls left out, non-ASCII text as is, a final "\n"),
    // so a case saved by the Level Editor only shows the lines that really changed in a diff.
    // Unity's JsonUtility cannot do that (4-space indent, no null skipping). Test CaseWriterMatchesSystemTextJson.
    public static class CaseWriter
    {
        public static string Write(object data, string newLine = null)
        {
            var sb = new StringBuilder();
            Value(sb, data, 0, newLine ?? Environment.NewLine);
            return sb.Append('\n').ToString();
        }

        private static void Value(StringBuilder sb, object v, int depth, string nl)
        {
            switch (v)
            {
                case string s: Str(sb, s); return;
                case bool b: sb.Append(b ? "true" : "false"); return;
                case int i: sb.Append(i.ToString(CultureInfo.InvariantCulture)); return;
                case IList list: List(sb, list, depth, nl); return;
                default: Object(sb, v, depth, nl); return;
            }
        }

        private static void List(StringBuilder sb, IList list, int depth, string nl)
        {
            if (list.Count == 0) { sb.Append("[]"); return; }
            sb.Append('[');
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(i == 0 ? "" : ",").Append(nl).Append(' ', depth + 1);
                Value(sb, list[i], depth + 1, nl);
            }
            sb.Append(nl).Append(' ', depth).Append(']');
        }

        private static void Object(StringBuilder sb, object o, int depth, string nl)
        {
            bool first = true;
            sb.Append('{');
            foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v = f.GetValue(o);
                if (v == null) continue;
                sb.Append(first ? "" : ",").Append(nl).Append(' ', depth + 1);
                first = false;
                Str(sb, f.Name);
                sb.Append(": ");
                Value(sb, v, depth + 1, nl);
            }
            if (first) { sb.Append('}'); return; }
            sb.Append(nl).Append(' ', depth).Append('}');
        }

        // JavaScriptEncoder.UnsafeRelaxedJsonEscaping: only quotes, backslashes and control characters are escaped.
        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    default:
                        if (ch < 0x20) sb.Append("\\u").Append(((int)ch).ToString("X4"));
                        else sb.Append(ch);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
