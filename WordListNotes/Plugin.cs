using ChaosGate;

namespace WordListNotes;

public sealed class Plugin : IChaosPlugin
{
    private const int Up = 0x1000, Down = 0x4000, Circle = 0x20, Cross = 0x40, Triangle = 0x10;

    private PluginContext _ctx = null!;
    private Book _book = null!;
    private readonly WordList _list = new();
    private readonly Keyboard _keyboard = new();
    private Editor? _editor;
    private string _status = "Waiting for the game...";
    private bool _tried, _caret;
    private int _frames;
    private double _seen, _typed;

    public bool HasSettings => true;

    public void Initialize(PluginContext context)
    {
        _ctx = context;
        Directory.CreateDirectory(_ctx.ConfigDirectory);
        _book = new Book(_ctx.ConfigDirectory);
        if (_book.Problem is { } problem) _ctx.Log.Error(problem);
        _ctx.Update += OnUpdate;
        _ctx.WindowMessage += _keyboard.OnMessage;
    }

    public void Dispose()
    {
        _keyboard.On = false;
        _ctx.WindowMessage -= _keyboard.OnMessage;
        _ctx.Update -= OnUpdate;
        _list.Dispose();
    }

    private void OnUpdate()
    {
        if (!_ctx.Memory.Available) return;
        if (!_tried)
        {
            _tried = true;
            var result = _list.Add(_ctx.Memory);
            _ctx.Log.Info($"Word List: {result}");
            _status = _list.Added ? "On. In the game: Chaos Gate > Word List, then Square." : "Not working. If the game was just updated, the addon needs an update too.";
            if (_list.Added) _list.SetBook(_book);
            else _ctx.Notify("Word List Notes", _status, NotifyKind.Error);
        }
        if (!_list.Added) return;

        var now = _ctx.Game.Time;
        var presses = _list.TakePresses();
        if (_list.Editing is not { } phrase)
        {
            Stop();
            return;
        }
        var draw = false;
        if (_editor == null || _editor.Phrase != phrase)
        {
            var (name, description) = _book[phrase];
            _editor = new Editor(phrase, name, description);
            _frames = _list.Frames;
            _seen = _typed = now;
            presses.Clear();
            draw = true;
        }
        // Without the Chaos Gate's menu nothing would close the editor, and the keyboard has to go back to the game.
        if (_list.Frames != _frames)
        {
            _frames = _list.Frames;
            _seen = now;
        }
        if (now - _seen > 0.5)
        {
            Stop();
            return;
        }
        _keyboard.On = !_ctx.Game.OverlayMenuOpen;

        while (_keyboard.Take(out var key))
        {
            _typed = now;
            draw = true;
            switch (key)
            {
                case Keyboard.Enter: Save(); return;
                case Keyboard.Escape: Cancel(); return;
                case Keyboard.Tab or Keyboard.Up or Keyboard.Down: Switch(); break;
                case Keyboard.Left: _editor.Move(-1); break;
                case Keyboard.Right: _editor.Move(1); break;
                case Keyboard.Home: _editor.Home(); break;
                case Keyboard.End: _editor.End(); break;
                default:
                    if (!_editor.Type(key) && key is not (Editor.Back or Editor.Delete)) _list.Play(0x14);
                    break;
            }
        }
        foreach (var (pressed, repeated) in presses)
        {
            if ((pressed & Circle) != 0) { Save(); return; }
            if ((pressed & (Cross | Triangle)) != 0) { Cancel(); return; }
            if ((repeated & (Up | Down)) == 0) continue;
            Switch();
            _typed = now;
            draw = true;
        }
        var caret = (now - _typed) % 1 < 0.5;
        if (!draw && caret == _caret) return;
        _caret = caret;
        _list.Show(_editor.Draw(caret));
    }

    private void Switch()
    {
        _editor!.Switch();
        _list.Play(0x11);
    }

    private void Save()
    {
        _book.Set(_editor!.Phrase, _editor.Name, _editor.Description);
        _list.SetBook(_book);
        if (_book.Problem is { } problem)
        {
            _ctx.Log.Error(problem);
            _ctx.Notify("Word List Notes", problem, NotifyKind.Error);
        }
        _list.Play(0x12);
        Stop();
    }

    private void Cancel()
    {
        _list.Play(0x13);
        Stop();
    }

    private void Stop()
    {
        _list.Close();
        _keyboard.On = false;
        _editor = null;
    }

    public void Draw() { }

    public void DrawSettings()
    {
        Ui.TextWrapped(_status);
        Ui.TextWrapped($"{_book.Count} phrase{(_book.Count == 1 ? " has" : "s have")} a name or description. They are saved on this PC only, for all your characters.");
        Ui.TextWrapped("Only you see the names. The phrases and where they warp stay the same.");
        if (_book.Problem is { } problem) Ui.TextWrapped(problem);
    }
}
