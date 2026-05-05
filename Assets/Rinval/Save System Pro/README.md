# Save System Pro

Drop-in save solution for Unity. One-line saves like the leading asset, plus
first-class slot management and the only Unity save system with a real
migration framework.

## Quick start

```csharp
using Rinval.SaveSystem;

// Save anything
SaveSystem.Save("gold", 500);
SaveSystem.Save("inventory", inventoryList);

// Load it back
int gold = SaveSystem.Load("gold", 0);
var inv = SaveSystem.Load<List<Item>>("inventory", new List<Item>());

// Or use the short alias - same class
SSP.Save("xp", 1200);
int xp = SSP.Load("xp", 0);
```

## See it in action: 30-second demo

1. Open the **Demo** folder.
2. Add `SaveSystemDemoHub` to an empty GameObject.
3. Press Play.

Two panes appear: live state on the left, mode switches and SAVE / LOAD
buttons on the right. Pair it with **Rinval > Save System Pro > Save Inspector**
docked next to the Game view to watch saves land on disk in real time.

## Configuration

Right-click in the Project window: **Create > Rinval > Save System Pro >
Save Config**. Drop the asset in any `Resources/` folder. The custom inspector
exposes:

| Setting | Choices |
|---|---|
| Storage mode | File (`persistentDataPath`) / PlayerPrefs |
| Encryption | None / AES-256 |
| Integrity | None / SHA-256 |
| Default file name | `save.dat` |
| Encryption key | + Generate button (CSRNG) |

A **Wipe Active Save** / **Restore .bak** / **Open Save Inspector** button row
lives at the bottom of the inspector so you don't have to hunt for the menu.

## Editor tools

Top-bar menu **Rinval > Save System Pro**:

- **Save Inspector** - view all saved data (decrypted), edit values, delete keys
- **Open Save Folder** - reveal the persistent data path in your OS file browser
- **Reveal Active Save File** - highlight the active save file
- **Clear Active Save** / **Clear ALL Save Files**
- **Testing > Corrupt Active Save** - exercise recovery flows
- **Testing > Restore Backup (.bak)** - roll back from `.bak`

## Demo / Samples

- **Demo/SaveSystemDemoHub.cs** - the live two-pane panel above.
- **Demo/QuickStart.cs ... RealGameExample.cs** - seven small scripts each
  teaching one concept. See `Demo/README.md` for the recommended reading order.
- **Samples~/DemoScene/** - alternative scene-based sample, importable through
  the Package Manager when this is installed via UPM.

## License

See [LICENSE.md](LICENSE.md). Copyright (c) 2026 Rinval Games.
