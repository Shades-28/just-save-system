# Save System Pro

> Drop-in save solution for Unity. One-line saves, first-class slot management, and a real migration framework.

> *Source available for portfolio / code-review purposes. Commercial licensing via Unity Asset Store (publication pending).*

## Quick start

```csharp
using Rinval.SaveSystem;

SaveSystem.Save("playerData", new PlayerData { gold = 100 });
var data = SaveSystem.Load<PlayerData>("playerData");
```

## Features

- One-line API — `Save`, `Load`, `Delete`, `Exists`
- Multi-slot management — `SaveSlot.Active`, `SaveSlot.Switch(name)`, `SaveSlot.List()`
- **Migration framework** — versioned schemas, step-by-step migrations, rollback safety
- Encryption (optional, AES)
- JSON serialization, file/PlayerPrefs/binary backends
- Platform-aware paths (`Application.persistentDataPath`)
- Async API for large saves
- Auto-save coroutine helper
- Tested across iOS, Android, Standalone, WebGL

## Tech stack

- Unity 2020.3+
- C# 8 compatible

## License

See `LICENSE-UNITY.md` for the Asset Store EULA scope. The contents of this GitHub repository are made available for portfolio and code-review purposes; all rights are reserved by Rinval Games.
