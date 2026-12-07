using System;
using System.Collections.Generic;
using System.Text;

namespace TheGrass.Content.Locale;

/// <summary>One 'msgid'/'msgstr' pair as written in the file, before any check on its meaning.</summary>
internal sealed record PoRawEntry(int Line, string Key, string Text, bool IsFuzzy);

/// <summary>Splits a PO text into raw entries and reports syntax errors without stopping at the first one.</summary>
internal sealed class PoFileParser
{
    private enum Field { None, Context, Msgid, MsgidPlural, Msgstr }

    private const string FuzzyWord = "fuzzy";

    private readonly string _file;
    private readonly List<ContentError> _errors;
    private readonly List<PoRawEntry> _entries = [];
    private readonly List<(int Line, string Reason)> _problems = [];
    private readonly StringBuilder _key = new();
    private readonly StringBuilder _text = new();
    private bool _isOpen;
    private bool _isFuzzy;
    private int _entryLine;
    private Field _field = Field.None;

    private PoFileParser(string file, List<ContentError> errors)
    {
        _file = file;
        _errors = errors;
    }

    public static List<PoRawEntry> Parse(string file, string text, List<ContentError> errors)
    {
        var parser = new PoFileParser(file, errors);
        var lines = text.Split('\n');
        for (var index = 0; index < lines.Length; index++)
        {
            parser.ReadLine(index + 1, lines[index].Trim());
        }

        parser.CloseEntry();
        return parser._entries;
    }

    private void ReadLine(int line, string content)
    {
        if (content.Length == 0)
        {
            CloseEntry();
        }
        else if (content[0] == '#')
        {
            ReadComment(line, content);
        }
        else if (content[0] == '"')
        {
            Continue(line, content);
        }
        else
        {
            ReadKeyword(line, content);
        }
    }

    private void ReadComment(int line, string content)
    {
        var kind = content.Length > 1 ? content[1] : ' ';
        if (kind is '~' or '|')
        {
            // Obsolete entries and previous texts, as written by msgmerge and Poedit: not part of the file's meaning.
            return;
        }

        if (_field != Field.None)
        {
            CloseEntry();
        }

        OpenIfClosed(line);
        if (kind == ',')
        {
            _isFuzzy |= HasFuzzyFlag(content[2..]);
        }
        else if (kind == ':')
        {
            return;
        }
        else if (kind is ' ' or '.')
        {
            if (content.Contains(FuzzyWord, StringComparison.OrdinalIgnoreCase))
            {
                _problems.Add((line, PoMessages.FuzzyInComment));
            }
        }
        else
        {
            _problems.Add((line, PoMessages.CommentKindNotAllowed));
        }
    }

    private static bool HasFuzzyFlag(string flags) =>
        Array.Exists(flags.Split(','), flag => flag.Trim() == FuzzyWord);

    private void ReadKeyword(int line, string content)
    {
        var keyword = content[..KeywordLength(content)];
        var rest = content[keyword.Length..].TrimStart();
        if (keyword == "msgstr" && rest.StartsWith('['))
        {
            OpenIfClosed(line);
            _problems.Add((line, PoMessages.MsgstrIndexNotAllowed));
            _field = Field.Msgstr;
            return;
        }

        switch (keyword)
        {
            case "msgid":
                StartMsgid(line, rest);
                break;
            case "msgstr":
                StartMsgstr(line, rest);
                break;
            case "msgctxt":
                StartContext(line);
                break;
            case "msgid_plural":
                StartMsgidPlural(line);
                break;
            default:
                OpenIfClosed(line);
                _problems.Add((line, PoMessages.UnknownKeyword));
                break;
        }
    }

    private static int KeywordLength(string content)
    {
        var length = 0;
        while (length < content.Length && (char.IsAsciiLetter(content[length]) || content[length] == '_'))
        {
            length++;
        }

        return length;
    }

    private void StartContext(int line)
    {
        OpenIfClosed(line);
        _problems.Add((line, PoMessages.MsgctxtNotAllowed));
        _field = Field.Context;
    }

    private void StartMsgid(int line, string rest)
    {
        if (_field is not (Field.Context or Field.None))
        {
            CloseEntry();
        }

        OpenIfClosed(line);
        _entryLine = line;
        _field = Field.Msgid;
        AppendQuoted(line, rest);
    }

    private void StartMsgidPlural(int line)
    {
        OpenIfClosed(line);
        _problems.Add((line, PoMessages.MsgidPluralNotAllowed));
        if (_field == Field.Msgid)
        {
            _field = Field.MsgidPlural;
        }
    }

    private void StartMsgstr(int line, string rest)
    {
        if (_field is not (Field.Msgid or Field.MsgidPlural))
        {
            CloseEntry();
            OpenIfClosed(line);
            _problems.Add((line, PoMessages.MsgstrWithoutMsgid));
        }

        _field = Field.Msgstr;
        AppendQuoted(line, rest);
    }

    private void Continue(int line, string content)
    {
        if (_field is Field.Msgid or Field.MsgidPlural or Field.Msgstr)
        {
            AppendQuoted(line, content);
            return;
        }

        OpenIfClosed(line);
        _problems.Add((line, PoMessages.ContinuationWithoutField));
    }

    private void AppendQuoted(int line, string quoted)
    {
        if (!TryUnquote(quoted, out var value))
        {
            _problems.Add((line, PoMessages.InvalidQuotedText));
            return;
        }

        // A plural is only checked for syntax: its entry is always rejected, so its text is never needed.
        if (_field != Field.MsgidPlural)
        {
            (_field == Field.Msgid ? _key : _text).Append(value);
        }
    }

    private void OpenIfClosed(int line)
    {
        if (_isOpen)
        {
            return;
        }

        _isOpen = true;
        _entryLine = line;
    }

    private void CloseEntry()
    {
        if (!_isOpen)
        {
            return;
        }

        if (_field is Field.Msgid or Field.MsgidPlural)
        {
            _problems.Add((_entryLine, PoMessages.MsgidWithoutMsgstr));
        }
        else if (_field == Field.Context)
        {
            _problems.Add((_entryLine, PoMessages.MsgctxtWithoutMsgid));
        }

        var key = _key.ToString();
        foreach (var (line, reason) in _problems)
        {
            _errors.Add(new ContentError(_file, line, key, reason));
        }

        var isOnlyComments = _field == Field.None && _problems.Count == 0;
        if (!isOnlyComments && _problems.Count == 0)
        {
            _entries.Add(new PoRawEntry(_entryLine, key, _text.ToString(), _isFuzzy));
        }

        Reset();
    }

    private void Reset()
    {
        _isOpen = false;
        _isFuzzy = false;
        _field = Field.None;
        _problems.Clear();
        _key.Clear();
        _text.Clear();
    }

    /// <summary>Reads one quoted string; the closing quote must be the last character of the line.</summary>
    private static bool TryUnquote(string quoted, out string value)
    {
        var result = new StringBuilder();
        value = string.Empty;
        if (quoted.Length < 2 || quoted[0] != '"' || quoted[^1] != '"')
        {
            return false;
        }

        for (var index = 1; index < quoted.Length - 1; index++)
        {
            var character = quoted[index];
            if (character == '"')
            {
                return false;
            }

            if (character != '\\')
            {
                result.Append(character);
                continue;
            }

            index++;
            if (index >= quoted.Length - 1 || !TryUnescape(quoted[index], out var unescaped))
            {
                return false;
            }

            result.Append(unescaped);
        }

        value = result.ToString();
        return true;
    }

    private static bool TryUnescape(char escaped, out char value)
    {
        value = escaped switch
        {
            'n' => '\n',
            't' => '\t',
            'r' => '\r',
            '"' => '"',
            '\\' => '\\',
            _ => '\0',
        };
        return value != '\0';
    }
}
