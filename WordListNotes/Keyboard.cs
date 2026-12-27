using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using ChaosGate;

namespace WordListNotes;

/// <summary>While it is on, what is typed goes to the editor instead of the game. Releases still reach the game, so no key stays held there.</summary>
internal sealed unsafe partial class Keyboard
{
    public const char Enter = '\r', Escape = '\x1b', Tab = '\t', Up = '\uE000', Down = '\uE001', Left = '\uE002', Right = '\uE003', Home = '\uE004', End = '\uE005';

    private const uint Input = 0xFF, KeyDown = 0x100, KeyUp = 0x101, Char = 0x102, DeadChar = 0x103, UniChar = 0x109;
    private readonly ConcurrentQueue<char> _typed = new();
    private volatile bool _on, _fresh;
    private ulong _held;                                             // the last key that the editor got, until it is let go; window thread only

    public bool On
    {
        get => _on;
        set
        {
            if (_on == value) return;
            _typed.Clear();
            _fresh = false;                                          // the key that opened the editor may still be held
            _on = value;
        }
    }

    public bool Take(out char key) => _typed.TryDequeue(out key);

    public void OnMessage(WindowMessage m)
    {
        if (m.Msg == KeyUp && m.WParam == _held) _held = 0;
        if (!_on)
        {
            // Enter or Esc closed the editor and is still held: its repeats are not for the game either.
            var repeat = (m.LParam & (1L << 30)) != 0;
            if (_held != 0 && repeat && (m.Msg == Char || (m.Msg == KeyDown && m.WParam == _held))) m.Handled = true;
            return;
        }
        switch (m.Msg)
        {
            case KeyDown:
                if ((m.LParam & (1L << 30)) == 0) _fresh = true;
                m.Handled = true;
                _held = m.WParam;
                var key = m.WParam switch
                {
                    0x0D => Enter, 0x1B => Escape, 0x09 => Tab, 0x26 => Up, 0x28 => Down, 0x25 => Left, 0x27 => Right, 0x24 => Home, 0x23 => End,
                    0x08 => Editor.Back, 0x2E => Editor.Delete, _ => '\0',
                };
                if (key != 0 && _fresh) _typed.Enqueue(key);
                break;
            case Char:
                m.Handled = true;
                if (_fresh && m.WParam is >= 0x20 and < 0xD800 and not 0x7F) _typed.Enqueue((char)m.WParam);
                break;
            case DeadChar:
            case UniChar:
                m.Handled = true;
                break;
            case Input when IsKeyDown((nint)m.LParam):
                m.Handled = true;
                m.Result = DefWindowProcW(m.Hwnd, m.Msg, (nuint)m.WParam, (nint)m.LParam);
                break;
        }
    }

    private static bool IsKeyDown(nint handle)
    {
        var data = stackalloc byte[128];
        uint size = 128, header = (uint)(8 + 2 * sizeof(nint));
        if (GetRawInputData(handle, 0x10000003, data, &size, header) == uint.MaxValue) return false;
        return *(uint*)data == 1 && (*(ushort*)(data + header + 2) & 1) == 0;
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetRawInputData(nint handle, uint command, byte* data, uint* size, uint header);

    [LibraryImport("user32.dll")]
    private static partial nint DefWindowProcW(nint window, uint message, nuint w, nint l);
}
