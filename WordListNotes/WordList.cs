using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using ChaosGate;

namespace WordListNotes;

/// <summary>
/// Everything that touches the game: the names in the Word List's rows, the box for the chosen phrase, and the editor's window
/// and buttons. The code is in dev/word_list.asm. It is only put in when all the game code that it relies on looks exactly as in
/// client 0.1.825a; in any other version the plugin does nothing. The saved phrases themselves are only read, never changed.
/// </summary>
internal sealed unsafe class WordList : IDisposable
{
    private const string DrawSig = "55 41 57 41 56 41 55 41 54 56 57 53 48 81 EC 98 02 00 00 48 8D AC 24 80 00 00 00 44 0F 29 95 00 02 00 00";
    private const long DrawAt = 0x1406983F0;         // where that is in 0.1.825a; the other addresses below are too
    private const string NotesKey = "ChaosGate.WordListNotes.Notes";

    // The notes, as in dev/word_list.asm
    private const int Open = 0, Sound = 4, Presses = 8, Beat = 0x0C, Queue = 0x10, PageNote = 0x50, BookNote = 0x58, Hint = 0x60, Key = 0x68, NotesSize = 0x80;

    // The table at the end of the blocks: 0 = the notes, else a game address
    private static readonly long[] Table =
    [
        0, 0x1406B79E0, 0x140C30D30, 0x141545990, 0x141545998, 0x140716570, 0x1407DE920, 0x1407DC0C0, 0x140761680, 0x14062C350, 0x1407FAAE0,
        0x14069A56F, 0x140696925, 0x1406983F5,
    ];

    // Which block goes where, in the order they are put in: the buttons, which open the editor, come last
    private static readonly (int Block, long At)[] Places = [(0, 0x14069A56A), (2, 0x1406983F0), (1, 0x140696920)];

    private readonly List<CodePatch> _patches = new();
    private readonly Queue<nint> _old = new();
    private byte* _notes;
    private int _presses;

    public bool Added => _patches.Count == Places.Length;

    /// <summary>Puts the blocks in; returns what happened, for the log.</summary>
    public string Add(GameMemory mem)
    {
        var draw = mem.Resolve("wordlistnotes.draw", DrawSig);
        if (draw == 0) return "not found";
        foreach (var (at, code) in WordListCode.Expected)
        {
            var now = new byte[code.Length];
            if (mem.ReadBytes(draw + at, now) != now.Length || !now.AsSpan().SequenceEqual(code)) return $"different at {at:X}";
        }
        nint Real(long address) => (nint)(draw + (address - DrawAt));

        // The notes outlive the plugin, as the blocks do, since the game may still be in a block when the plugin is turned off.
        if (!nint.TryParse(Environment.GetEnvironmentVariable(NotesKey), out var notes) || notes == 0)
        {
            notes = (nint)NativeMemory.AllocZeroed(NotesSize);
            Environment.SetEnvironmentVariable(NotesKey, notes.ToString());
        }
        _notes = (byte*)notes;
        Set(Open, 0);
        Set(Sound, 0);
        _presses = Get(Presses);
        SetPointer(PageNote, 0);
        SetPointer(Hint, Write(Editor.Box(null, "", "")));           // stays for as long as the plugin is on

        var blocks = (byte[])WordListCode.Code.Clone();
        int Offset(int i) => BinaryPrimitives.ReadInt32LittleEndian(blocks.AsSpan(i * 4));
        for (var i = 0; i < Table.Length; i++)
            BinaryPrimitives.WriteInt64LittleEndian(blocks.AsSpan(Offset(Places.Length) + i * 8), Table[i] == 0 ? notes : Real(Table[i]));
        var cave = mem.WriteCodeCave("word-list-notes", blocks.Length, _ => blocks);
        if (cave == 0) return "no room for the code";

        foreach (var (block, where) in Places)
        {
            var at = Real(where);
            var old = new byte[5];
            if (mem.ReadBytes(at, old) != 5) { Dispose(); return "not readable"; }
            var jump = new byte[5];
            jump[0] = 0xE9;
            BinaryPrimitives.WriteInt32LittleEndian(jump.AsSpan(1), (int)(cave + Offset(block) - (at + 5)));
            var patch = mem.PatchCode(at, old, jump);
            if (patch == null) { Dispose(); return $"not changed at {where:X}"; }
            _patches.Add(patch);
        }
        return "added";
    }

    private int Get(int note) => Volatile.Read(ref *(int*)(_notes + note));
    private void Set(int note, int value) => Volatile.Write(ref *(int*)(_notes + note), value);

    private void SetPointer(int note, nint value) => Volatile.Write(ref *(nint*)(_notes + note), value);

    /// <summary>Shows something else, and gives back what has not been shown for a while.</summary>
    private void Replace(int note, nint value)
    {
        var old = *(nint*)(_notes + note);
        SetPointer(note, value);
        if (old != 0) _old.Enqueue(old);
        while (_old.Count > 16) NativeMemory.Free((void*)_old.Dequeue());
    }

    /// <summary>The phrase that the editor was opened for, or null while it is closed.</summary>
    public Phrase? Editing => Get(Open) == 0 ? null : new Phrase(Get(Key), Get(Key + 4), Get(Key + 8), Get(Key + 12));

    /// <summary>Goes up with every frame of the Chaos Gate's menu.</summary>
    public int Frames => Get(Beat);

    public void Close() => Set(Open, 0);

    /// <summary>A sound of the game's menus: 0x11 move, 0x12 confirm, 0x13 cancel, 0x14 not possible.</summary>
    public void Play(int sound) => Set(Sound, sound);

    /// <summary>The buttons pressed since the last call while the editor was open: pressed now, and the same with repeats while held.</summary>
    public List<(int Pressed, int Repeated)> TakePresses()
    {
        var r = new List<(int, int)>();
        var count = Get(Presses);
        if (count - _presses > 16) _presses = count - 16;
        for (; _presses != count; _presses++)
        {
            var b = (uint)Get(Queue + (_presses & 15) * 4);
            r.Add(((int)(b & 0xFFFF), (int)(b >> 16)));
        }
        return r;
    }

    public void Show(Page page) => Replace(PageNote, Write(page));

    /// <summary>Puts all names and their boxes where the game's list finds them, in one piece of memory.</summary>
    public void SetBook(Book book)
    {
        var all = book.All.Select(x => (x.Key, Name: Encoding.UTF8.GetBytes(x.Value.Name), Page: Editor.Box(x.Key, x.Value.Name, x.Value.Description))).ToList();
        var size = 8 + all.Count * 0x28;
        var total = size + all.Sum(x => PageSize(x.Page) + Even(x.Name.Length));
        var memory = (byte*)NativeMemory.AllocZeroed((nuint)total);
        *(int*)memory = all.Count;
        var entry = memory + 8;
        var free = memory + size;
        foreach (var (key, name, page) in all)
        {
            *(int*)entry = key.A;
            *(int*)(entry + 4) = key.B;
            *(int*)(entry + 8) = key.C;
            *(int*)(entry + 12) = key.Server;
            *(int*)(entry + 16) = name.Length;
            *(nint*)(entry + 24) = (nint)free;
            name.CopyTo(new Span<byte>(free, name.Length));
            free += Even(name.Length);
            *(nint*)(entry + 32) = (nint)free;
            Write(page, free);
            free += PageSize(page);
            entry += 0x28;
        }
        Replace(BookNote, (nint)memory);
    }

    private static int Even(int size) => (size + 7) & ~7;
    private static int PageSize(Page p) => 16 + p.Lines.Sum(l => 24 + Even(Encoding.UTF8.GetByteCount(l.Text)));

    private static nint Write(Page page)
    {
        var memory = (byte*)NativeMemory.AllocZeroed((nuint)PageSize(page));
        Write(page, memory);
        return (nint)memory;
    }

    // Count, y, rows and title, then 24 bytes for each text: x, y, colour, length, pointer
    private static void Write(Page page, byte* to)
    {
        var item = to + 16;
        var text = item + 24 * page.Lines.Count;
        var count = 0;
        foreach (var l in page.Lines)
        {
            var bytes = Encoding.UTF8.GetBytes(l.Text);
            if (bytes.Length == 0) continue;
            bytes.CopyTo(new Span<byte>(text, bytes.Length));
            *(float*)item = l.X;
            *(float*)(item + 4) = l.Y;
            *(uint*)(item + 8) = l.Color;
            *(int*)(item + 12) = bytes.Length;
            *(nint*)(item + 16) = (nint)text;
            item += 24;
            text += Even(bytes.Length);
            count++;
        }
        *(int*)to = count;
        *(float*)(to + 4) = page.Y;
        *(int*)(to + 8) = page.Rows;
        *(int*)(to + 12) = page.Title ? 1 : 0;
    }

    public void Dispose()
    {
        for (var i = _patches.Count - 1; i >= 0; i--) _patches[i].Dispose();
        _patches.Clear();
        if (_notes == null) return;
        Close();
        // The last pages are not freed: a frame that is being drawn may still use them.
        SetPointer(Hint, 0);
        SetPointer(BookNote, 0);
        SetPointer(PageNote, 0);
    }
}
