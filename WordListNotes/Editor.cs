namespace WordListNotes;

/// <summary>One text on a page: where, in which colour (0xBBGGRR), and what.</summary>
public readonly record struct Line(float X, float Y, uint Color, string Text);

/// <summary>A window: from Y down, with that many 16-pixel rows between its edges, and the texts on it.</summary>
public sealed record Page(float Y, int Rows, bool Title, List<Line> Lines);

/// <summary>How much fits. The game's font has letters of 7 and, for Japanese, 14 pixels; widths here are in 7 pixels.</summary>
public static class Writing
{
    public const int NameWidth = 32, Width = 56;

    public static int Size(char c) => c < 0x250 ? 1 : 2;
    public static int Size(string s) => s.Sum(Size);

    /// <summary>Splits a text into lines that fit, at spaces where it can. The lines together are the whole text.</summary>
    public static List<string> Split(string text)
    {
        var lines = new List<string>();
        int start = 0, space = -1, width = 0;
        for (var i = 0; i < text.Length; i++)
        {
            // A space may hang over the edge, where it is not seen.
            if (text[i] != ' ' && width + Size(text[i]) > Width)
            {
                var cut = space >= 0 ? space + 1 : i;
                lines.Add(text[start..cut]);
                start = cut;
                space = -1;
                width = Size(text[start..i]);
            }
            if (text[i] == ' ') space = i;
            width += Size(text[i]);
        }
        lines.Add(text[start..]);
        return lines;
    }

    public static bool Fits(string text, int width, int lines) => Size(text) <= width && Split(text).Count <= lines;

    public static bool Allowed(char c) => c >= ' ' && !char.IsControl(c) && !char.IsSurrogate(c) && c != '\uFFFD';

    /// <summary>A text from the file, cut to what the editor would have taken.</summary>
    public static string Clean(string? text, int width, int lines)
    {
        var t = string.Concat((text ?? "").Where(Allowed)).Trim();
        while (!Fits(t, width, lines)) t = t[..^1];
        return t;
    }
}

/// <summary>The editor for one phrase's name and description, and the box above the list.</summary>
public sealed class Editor(Phrase phrase, string name, string description)
{
    public const char Back = '\b', Delete = '\u007f';
    private const uint White = 0x808080, Yellow = 0x20A0A0, Blue = 0x808050;
    private const float X = 57;

    private readonly string[] _text = [name, description];
    private int _field, _at = name.Length;

    public Phrase Phrase { get; } = phrase;
    public string Name => _text[0];
    public string Description => _text[1];

    /// <summary>A typed character, or Back or Delete. Returns false when it did nothing, also when there is no more room.</summary>
    public bool Type(char c)
    {
        var t = _text[_field];
        if (c is Back or Delete)
        {
            var i = c == Back ? _at - 1 : _at;
            if (i < 0 || i >= t.Length) return false;
            _text[_field] = t.Remove(i, 1);
            _at = i;
            return true;
        }
        if (!Writing.Allowed(c)) return false;
        t = t.Insert(_at, c.ToString());
        if (!(_field == 0 ? Writing.Fits(t, Writing.NameWidth, 1) : Writing.Fits(t, Writing.Width * 2, 2))) return false;
        _text[_field] = t;
        _at++;
        return true;
    }

    public void Move(int by) => _at = Math.Clamp(_at + by, 0, _text[_field].Length);
    public void Home() => _at = 0;
    public void End() => _at = _text[_field].Length;

    /// <summary>Goes to the other of the two texts.</summary>
    public void Switch()
    {
        _field = 1 - _field;
        End();
    }

    public Page Draw(bool caret)
    {
        var r = new List<Line> { new(X, 120, Blue, Phrase.Text) };
        for (var f = 0; f < 2; f++)
        {
            var y = f == 0 ? 148 : 196;
            r.Add(new(X, y, f == _field ? Yellow : Blue, f == 0 ? "Name" : "Description"));
            var lines = Writing.Split(_text[f]);
            var start = 0;
            for (var i = 0; i < lines.Count; i++)
            {
                y += 20;
                r.Add(new(X, y, White, lines[i]));
                var last = i == lines.Count - 1;
                if (caret && f == _field && _at >= start && (last || _at < start + lines[i].Length))
                    r.Add(new(X + 7 * Writing.Size(lines[i][..(_at - start)]), y + 2, Yellow, "_"));
                start += lines[i].Length;
            }
        }
        r.Add(new(X, 266, Blue, "Enter: save   Esc: cancel   Tab: name or description"));
        r.Add(new(X, 284, Blue, "Leave the name empty to show the phrase itself."));
        return new(96, 12, true, r);
    }

    /// <summary>The box above the list for the phrase that the player is on.</summary>
    public static Page Box(Phrase? phrase, string name, string description)
    {
        var r = new List<(uint Color, string Text)>();
        if (phrase is { } p && name != "") r.Add((Blue, p.Text));
        if (description != "") r.AddRange(Writing.Split(description).Select(l => (White, l)));
        if (r.Count < 3) r.Add((Blue, phrase == null ? "Square: give this phrase a name and description" : "Square: edit"));
        var y = 88 - 32 - 16 * 3f;
        return new(y, 3, false, r.Select((l, i) => new Line(X, y + 13 + 20 * i, l.Color, l.Text)).ToList());
    }
}
