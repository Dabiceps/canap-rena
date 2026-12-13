using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CanapRena.Level
{
    /// <summary>
    /// Tiny JSON reader (objects, arrays, strings, numbers, booleans, null). JsonUtility cannot read the
    /// map legend (an object with free keys), hence this. Objects = Dictionary&lt;string, object&gt;,
    /// arrays = List&lt;object&gt;, numbers = double.
    /// </summary>
    internal sealed class MiniJson
    {
        readonly string _s;
        int _i;

        MiniJson(string s) { _s = s; }

        public static object Parse(string json)
        {
            if (json == null) throw new ArgumentNullException(nameof(json));
            var p = new MiniJson(json);
            var value = p.ReadValue();
            p.SkipWhitespace();
            if (p._i != p._s.Length) throw p.Error("trailing characters");
            return value;
        }

        FormatException Error(string what) => new FormatException($"JSON: {what} at char {_i}");

        void SkipWhitespace()
        {
            while (_i < _s.Length && char.IsWhiteSpace(_s[_i])) _i++;
        }

        char Peek()
        {
            SkipWhitespace();
            if (_i >= _s.Length) throw Error("unexpected end");
            return _s[_i];
        }

        void Expect(char c)
        {
            if (Peek() != c) throw Error($"'{c}' expected");
            _i++;
        }

        object ReadValue()
        {
            char c = Peek();
            switch (c)
            {
                case '{': return ReadObject();
                case '[': return ReadArray();
                case '"': return ReadString();
                case 't': return ReadLiteral("true", true);
                case 'f': return ReadLiteral("false", false);
                case 'n': return ReadLiteral("null", null);
                default: return ReadNumber();
            }
        }

        object ReadLiteral(string word, object value)
        {
            if (string.CompareOrdinal(_s, _i, word, 0, word.Length) != 0) throw Error($"'{word}' expected");
            _i += word.Length;
            return value;
        }

        Dictionary<string, object> ReadObject()
        {
            var result = new Dictionary<string, object>();
            Expect('{');
            if (Peek() == '}') { _i++; return result; }
            while (true)
            {
                if (Peek() != '"') throw Error("key expected");
                string key = ReadString();
                Expect(':');
                result[key] = ReadValue();
                char c = Peek();
                _i++;
                if (c == '}') return result;
                if (c != ',') throw Error("',' or '}' expected");
            }
        }

        List<object> ReadArray()
        {
            var result = new List<object>();
            Expect('[');
            if (Peek() == ']') { _i++; return result; }
            while (true)
            {
                result.Add(ReadValue());
                char c = Peek();
                _i++;
                if (c == ']') return result;
                if (c != ',') throw Error("',' or ']' expected");
            }
        }

        string ReadString()
        {
            Expect('"');
            var sb = new StringBuilder();
            while (true)
            {
                if (_i >= _s.Length) throw Error("unterminated string");
                char c = _s[_i++];
                if (c == '"') return sb.ToString();
                if (c != '\\') { sb.Append(c); continue; }
                if (_i >= _s.Length) throw Error("unterminated escape");
                char e = _s[_i++];
                switch (e)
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
                        if (_i + 4 > _s.Length) throw Error("bad \\u escape");
                        sb.Append((char)int.Parse(_s.Substring(_i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        _i += 4;
                        break;
                    default: throw Error("bad escape");
                }
            }
        }

        double ReadNumber()
        {
            int start = _i;
            while (_i < _s.Length && "+-0123456789.eE".IndexOf(_s[_i]) >= 0) _i++;
            if (start == _i) throw Error("value expected");
            return double.Parse(_s.Substring(start, _i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }
    }
}
