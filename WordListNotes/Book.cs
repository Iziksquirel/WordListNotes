using System.Text.Encodings.Web;
using System.Text.Json;

namespace WordListNotes;

/// <summary>A phrase of the Word List: the numbers of its three words, and the server (1 Δ to 5 Ω).</summary>
public readonly record struct Phrase(int A, int B, int C, int Server)
{
    /// <summary>The phrase as the game shows it.</summary>
    public string Text => AreaWords.Find(A, B, C)?.Name ?? "Unknown phrase";
}

/// <summary>What the player wrote about a phrase. Phrase is only there to make the file readable.</summary>
public sealed class Note
{
    public int[] Words { get; set; } = [];
    public int Server { get; set; }
    public string Phrase { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
}

/// <summary>All names and descriptions, saved in one file on this PC and shared by the player's characters.</summary>
public sealed class Book
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private readonly string _file;
    private readonly Dictionary<Phrase, Note> _notes = new();

    /// <summary>What went wrong with the file, for the player; null when all is well.</summary>
    public string? Problem { get; private set; }

    public Book(string directory)
    {
        _file = Path.Combine(directory, "names.json");
        if (!File.Exists(_file)) return;
        try
        {
            foreach (var n in JsonSerializer.Deserialize<List<Note>>(File.ReadAllText(_file)) ?? [])
            {
                if (n?.Words is not { Length: 3 }) continue;
                var (name, description) = (Writing.Clean(n.Name, Writing.NameWidth, 1), Writing.Clean(n.Description, Writing.Width * 2, 2));
                if (name + description != "")
                    _notes[new(n.Words[0], n.Words[1], n.Words[2], n.Server)] = new() { Name = name, Description = description };
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Problem = "The saved names could not be read: " + e.Message;
            try { File.Copy(_file, _file + ".unreadable", true); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
    }

    public int Count => _notes.Count;
    public IEnumerable<KeyValuePair<Phrase, Note>> All => _notes;
    public (string Name, string Description) this[Phrase p] => _notes.TryGetValue(p, out var n) ? (n.Name, n.Description) : ("", "");

    /// <summary>Writes a phrase's name and description down; with both empty the phrase is as the game has it again.</summary>
    public void Set(Phrase p, string name, string description)
    {
        name = name.Trim();
        description = description.Trim();
        if (name == p.Text) name = "";
        if (name == "" && description == "") _notes.Remove(p);
        else _notes[p] = new() { Name = name, Description = description };
        Save();
    }

    private void Save()
    {
        try
        {
            var all = _notes.Select(x => new Note { Words = [x.Key.A, x.Key.B, x.Key.C], Server = x.Key.Server, Phrase = x.Key.Text, Name = x.Value.Name, Description = x.Value.Description });
            File.WriteAllText(_file + ".new", JsonSerializer.Serialize(all.ToList(), Json));
            File.Move(_file + ".new", _file, true);
            Problem = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Problem = "The names could not be saved: " + e.Message;
        }
    }
}
