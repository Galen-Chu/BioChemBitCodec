using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BioChemBitCodec.Serialization
{
    /// <summary>
    /// Zero-dependency, reflection-free (IL2CPP &amp; Unity netstandard2.1 safe) JSON parser and writer.
    /// Produces standard CLR primitives: Dictionary&lt;string, object&gt;, List&lt;object&gt;, string, double, bool, null.
    /// </summary>
    public static class MinimalJson
    {
        public static object Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var parser = new Parser(json);
            object value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.End)
                throw new FormatException($"Unexpected trailing character at index {parser.Index}.");
            return value;
        }

        public static string Serialize(object value, bool indented = true)
        {
            var sb = new StringBuilder(256);
            WriteValue(sb, value, indented, 0);
            return sb.ToString();
        }

        private static void WriteValue(StringBuilder sb, object value, bool indented, int depth)
        {
            switch (value)
            {
                case null:
                    sb.Append("null");
                    break;
                case bool b:
                    sb.Append(b ? "true" : "false");
                    break;
                case string s:
                    WriteString(sb, s);
                    break;
                case byte by:
                    sb.Append(by.ToString(CultureInfo.InvariantCulture));
                    break;
                case int i:
                    sb.Append(i.ToString(CultureInfo.InvariantCulture));
                    break;
                case long l:
                    sb.Append(l.ToString(CultureInfo.InvariantCulture));
                    break;
                case float f:
                    sb.Append(float.IsNaN(f) || float.IsInfinity(f) ? "0" : f.ToString("0.####", CultureInfo.InvariantCulture));
                    break;
                case double d:
                    sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "0" : d.ToString("0.######", CultureInfo.InvariantCulture));
                    break;
                case IDictionary<string, object> dict:
                    WriteObject(sb, dict, indented, depth);
                    break;
                case IEnumerable<object> list:
                    WriteArray(sb, list, indented, depth);
                    break;
                default:
                    WriteString(sb, value.ToString());
                    break;
            }
        }

        private static void WriteObject(StringBuilder sb, IDictionary<string, object> dict, bool indented, int depth)
        {
            sb.Append('{');
            bool first = true;
            foreach (var kv in dict)
            {
                if (!first) sb.Append(',');
                first = false;
                if (indented)
                {
                    sb.Append('\n');
                    AppendIndent(sb, depth + 1);
                }
                WriteString(sb, kv.Key);
                sb.Append(indented ? ": " : ":");
                WriteValue(sb, kv.Value, indented, depth + 1);
            }
            if (!first && indented)
            {
                sb.Append('\n');
                AppendIndent(sb, depth);
            }
            sb.Append('}');
        }

        private static void WriteArray(StringBuilder sb, IEnumerable<object> list, bool indented, int depth)
        {
            sb.Append('[');
            bool first = true;
            foreach (var item in list)
            {
                if (!first) sb.Append(',');
                first = false;
                if (indented)
                {
                    sb.Append('\n');
                    AppendIndent(sb, depth + 1);
                }
                WriteValue(sb, item, indented, depth + 1);
            }
            if (!first && indented)
            {
                sb.Append('\n');
                AppendIndent(sb, depth);
            }
            sb.Append(']');
        }

        private static void AppendIndent(StringBuilder sb, int depth)
        {
            for (int i = 0; i < depth * 2; i++) sb.Append(' ');
        }

        private static void WriteString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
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
                            sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                        else
                            sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }

        private struct Parser
        {
            private readonly string _s;
            public int Index;
            public bool End => Index >= _s.Length;

            public Parser(string s)
            {
                _s = s;
                Index = 0;
            }

            public void SkipWhitespace()
            {
                while (Index < _s.Length)
                {
                    char c = _s[Index];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n') Index++;
                    else break;
                }
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (End) throw new FormatException("Unexpected end of JSON input.");
                char c = _s[Index];
                switch (c)
                {
                    case '{': return ParseObject();
                    case '[': return ParseArray();
                    case '"': return ParseString();
                    case 't': ConsumeLiteral("true"); return true;
                    case 'f': ConsumeLiteral("false"); return false;
                    case 'n': ConsumeLiteral("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9')) return ParseNumber();
                        throw new FormatException($"Unexpected character '{c}' at index {Index}.");
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                Index++; // '{'
                var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipWhitespace();
                if (!End && _s[Index] == '}')
                {
                    Index++;
                    return dict;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (End || _s[Index] != '"')
                        throw new FormatException($"Expected string key at index {Index}.");
                    string key = ParseString();
                    SkipWhitespace();
                    if (End || _s[Index] != ':')
                        throw new FormatException($"Expected ':' after key '{key}' at index {Index}.");
                    Index++;
                    dict[key] = ParseValue();
                    SkipWhitespace();
                    if (End) throw new FormatException("Unterminated JSON object.");
                    if (_s[Index] == '}')
                    {
                        Index++;
                        return dict;
                    }
                    if (_s[Index] != ',')
                        throw new FormatException($"Expected ',' or '}}' at index {Index}.");
                    Index++;
                }
            }

            private List<object> ParseArray()
            {
                Index++; // '['
                var list = new List<object>();
                SkipWhitespace();
                if (!End && _s[Index] == ']')
                {
                    Index++;
                    return list;
                }

                while (true)
                {
                    list.Add(ParseValue());
                    SkipWhitespace();
                    if (End) throw new FormatException("Unterminated JSON array.");
                    if (_s[Index] == ']')
                    {
                        Index++;
                        return list;
                    }
                    if (_s[Index] != ',')
                        throw new FormatException($"Expected ',' or ']' at index {Index}.");
                    Index++;
                }
            }

            private string ParseString()
            {
                Index++; // '"'
                var sb = new StringBuilder();
                while (!End)
                {
                    char c = _s[Index++];
                    if (c == '"') return sb.ToString();
                    if (c == '\\')
                    {
                        if (End) throw new FormatException("Unterminated string escape.");
                        char esc = _s[Index++];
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
                                if (Index + 4 > _s.Length)
                                    throw new FormatException("Incomplete \\u escape.");
                                string hex = _s.Substring(Index, 4);
                                Index += 4;
                                sb.Append((char)Convert.ToInt32(hex, 16));
                                break;
                            default:
                                throw new FormatException($"Invalid escape '\\{esc}'.");
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                throw new FormatException("Unterminated JSON string.");
            }

            private double ParseNumber()
            {
                int start = Index;
                if (_s[Index] == '-') Index++;
                while (!End && _s[Index] >= '0' && _s[Index] <= '9') Index++;
                if (!End && _s[Index] == '.')
                {
                    Index++;
                    while (!End && _s[Index] >= '0' && _s[Index] <= '9') Index++;
                }
                if (!End && (_s[Index] == 'e' || _s[Index] == 'E'))
                {
                    Index++;
                    if (!End && (_s[Index] == '+' || _s[Index] == '-')) Index++;
                    while (!End && _s[Index] >= '0' && _s[Index] <= '9') Index++;
                }
                string token = _s.Substring(start, Index - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    throw new FormatException($"Invalid JSON number '{token}'.");
                return val;
            }

            private void ConsumeLiteral(string expected)
            {
                if (Index + expected.Length > _s.Length ||
                    string.CompareOrdinal(_s, Index, expected, 0, expected.Length) != 0)
                    throw new FormatException($"Expected '{expected}' at index {Index}.");
                Index += expected.Length;
            }
        }
    }
}
