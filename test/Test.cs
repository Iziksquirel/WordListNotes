// Checks the editor and the saved names without the game. Usage: dotnet run --project test
using WordListNotes;
var dir = Directory.CreateTempSubdirectory().FullName;
var n = 0;
void Check(bool ok, string what) { n++; if (!ok) throw new Exception(what); }
int Word(string w) => Enumerable.Range(0, 400).First(i => AreaWords.Find(i, i, i)?.Name.StartsWith(w + " " + w) == true);
var p = new Phrase(Word("Empty"), Word("Smiling"), Word("Altar"), 2);
Check(p.Text == "Empty Smiling Altar", p.Text);

var e = new Editor(p, "", "");
void Type(string s) { foreach (var c in s) e.Type(c); }
Type("Grind spt"); e.Move(-1); Type("o"); e.End(); Type("!!"); e.Type(Editor.Back); e.Home(); e.Type(Editor.Delete); Type("G");
Check(e.Name == "Grind spot!", e.Name);
Check(!e.Type('\n') && !e.Type('\0') && !e.Type('\ud800') && e.Name == "Grind spot!", "not text");
e.End(); Type(new string('x', 50));
Check(Writing.Size(e.Name) == Writing.NameWidth && !e.Type('y'), "name is full");
e.Switch(); Type(string.Join(" ", Enumerable.Repeat("portals", 40)));
Check(Writing.Split(e.Description).Count == 2 && e.Description.Length > 90, "description is full");
foreach (var caret in new[] { true, false })
    foreach (var at in Enumerable.Range(0, e.Description.Length + 1))
    {
        e.Home(); e.Move(at);
        var d = e.Draw(caret);
        Check(d.Lines.Count(l => l.Text == "_") == (caret ? 1 : 0) && d.Lines.All(l => l.X >= 57 && l.X + 7 * Writing.Size(l.Text.TrimEnd()) <= 459 && l.Y + 14 <= d.Y + 16 + 16 * d.Rows), $"on the page {at}");
    }

var book = new Book(dir);
book.Set(p, " My grind spot ", "4 portals \"in\" all, é あ");
book.Set(p with { Server = 1 }, p.Text, "");
book = new Book(dir);
Check(book.Count == 1 && book[p] == ("My grind spot", "4 portals \"in\" all, é あ") && book[p with { Server = 1 }] == ("", "") && book.Problem == null, "saved");
var b = Editor.Box(p, "My grind spot", "short");
Check(b.Lines.Select(l => l.Text).SequenceEqual(["Empty Smiling Altar", "short", "Square: edit"]) && b.Y == 8, "box");
Check(Editor.Box(p, "x", e.Description).Lines is { Count: 3 } l3 && l3.All(l => l.Y + 14 <= 88 - 10), "full box");
Check(Editor.Box(null, "", "").Lines.Count == 1, "hint");
book.Set(p, "", " ");
Check(new Book(dir).Count == 0, "taken back");
File.WriteAllText(Path.Combine(dir, "names.json"), "[{\"Words\":[1,2,3],\"Server\":1,\"Name\":\"" + new string('a', 500) + "\"},{\"Words\":[1]},null]");
Check(new Book(dir) is { Count: 1 } cut && cut.All.First().Value.Name.Length == 32, "edited by hand");
File.WriteAllText(Path.Combine(dir, "names.json"), "[{");
Check(new Book(dir) is { Count: 0, Problem: not null } && File.Exists(Path.Combine(dir, "names.json.unreadable")), "broken file");
var rnd = new Random(1);
for (var i = 0; i < 5000; i++)
{
    var t = new string(Enumerable.Range(0, rnd.Next(0, 130)).Select(_ => rnd.Next(6) == 0 ? ' ' : rnd.Next(8) == 0 ? 'あ' : (char)rnd.Next(33, 126)).ToArray());
    var s = Writing.Split(t);
    Check(string.Concat(s) == t && s.All(x => Writing.Size(x.TrimEnd(' ')) <= Writing.Width), "split: " + t);
}
Console.WriteLine($"{n} checks passed");
