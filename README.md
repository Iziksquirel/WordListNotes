# Word List Notes

A [ChaosGate](https://github.com/dotChaosGate/ChaosGate) plugin for .hack//Epitaph. It lets you give the phrases saved in the Chaos Gate's Word List your own names, with a short description.

Go to **Chaos Gate > Word List**, pick a phrase and press **Square**:

- **Name:** up to 32 letters, shown in the list instead of the phrase. The server's symbol stays. Leave it empty to show the phrase itself.
- **Description:** up to two short lines, shown in a box above the list for the phrase you are on. For a renamed phrase the box also shows the real one.
- **Keys:** type on the keyboard. Tab switches between the two, Enter saves and Esc cancels. On a controller Circle saves and Cross cancels.

Only what you see changes. The saved phrases and where they warp stay the same, nobody else sees your names, and nothing is sent to the server.

Names are saved on your PC only, in `names.json` in the plugin's settings folder, and are shared by all your characters. A phrase saved on two servers has a name for each. The names stay when you remove a phrase from the Word List, in case you save it again.

## How it works

- **Names:** after the game has made the texts of the list's rows, the ones with a name of their own are replaced before they are drawn.
- **Box and editor:** drawn by the game's own functions. The editor stands in for the list while it is open.
- **Keyboard:** while the editor is open, key presses go to it and not to the game. When the Chaos Gate's menu goes away, the editor closes.
- Nothing is automated, and no login data or server address is read.

Instructions are replaced with `GameMemory.PatchCode` by jumps to blocks written with `GameMemory.WriteCodeCave`. Turning the plugin off restores all of them. No game files are changed.

- [`word_list.asm`](dev/word_list.asm) is the source of the machine code in `WordListCode.cs`, and [`build.py`](dev/build.py) assembles it with NASM.
- [`test_list.py`](dev/test_list.py) runs the game's own Word List functions with it in an emulator.
- [`test`](test/Test.cs) checks the editor and the saved names: `dotnet run --project test`.

Made for client 0.1.825a as updated on December 31, 2026. It is added only if the game code it relies on is exactly as in that version. After a game update it does nothing until it is updated, and says so in its settings.

## Build

With the .NET 8 SDK, against a ChaosGate checkout or an install:

```
dotnet build WordListNotes -c Release -p:ChaosGateRepo=<full path to a ChaosGate checkout>
dotnet build WordListNotes -c Release -p:ChaosGateFramework=<ChaosGate install>\framework
```

## License

[MIT](LICENSE)
