# Save System Pro - Demo

## Start here: the Demo Hub

**[SaveSystemDemoHub.cs](SaveSystemDemoHub.cs)** is the headline demo and the
fastest way to understand what this package does.

1. Create an empty GameObject in any scene.
2. Add `SaveSystemDemoHub` as a component.
3. Press Play.

You get a two-pane on-screen panel:

- **Left** - live in-memory state, current storage/encryption/integrity mode,
  the on-disk file path with byte count, and a rolling activity log.
- **Right** - mode dropdowns (File / PlayerPrefs, Plain / AES-256, no /
  SHA-256 integrity) plus big SAVE / LOAD / DELETE buttons.

Open **Rinval > Save System Pro > Save Inspector** in a docked panel next to
the Game view. Saves you make in the demo show up there immediately, decrypted
and human-readable. This is the recording loop for the Asset Store video.

---

## Code-reading reference scripts

Seven small standalone scripts, each teaching one concept. Drop on an empty
GameObject and use the right-click context menu on the component.

| Step | File | What it teaches |
|------|------|-----------------|
| 1 | [QuickStart.cs](QuickStart.cs) | The whole API in 30 lines. Read this first. |
| 2 | [PrimitivesAndCollections.cs](PrimitivesAndCollections.cs) | Layer 1 - saving any built-in or Unity type with one line. |
| 3 | [AttributeSaving.cs](AttributeSaving.cs) | Layer 2 - `[Saveable]` + `[Save]` for zero-boilerplate auto-save. |
| 4 | [CustomISaveable.cs](CustomISaveable.cs) | The escape hatch - `ISaveable` for full control over capture/restore. |
| 5 | [EncryptionDemo.cs](EncryptionDemo.cs) | Toggle AES-256 + SHA-256, see plain vs encrypted on disk, test tampering. |
| 6 | [MultipleFiles.cs](MultipleFiles.cs) | Settings / profile / world saves in separate files. |
| 7 | [RealGameExample.cs](RealGameExample.cs) | A full game save layer - player, inventory, quests, end-to-end. |

---

## Where the data lives

Every demo writes to wherever **`SaveConfig.storageMode`** points:

- `StorageMode.File` (default) - `Application.persistentDataPath/save.dat`
- `StorageMode.PlayerPrefs` - Unity's PlayerPrefs (registry on Windows,
  `~/Library/Preferences/...` on macOS, IndexedDB on WebGL)

The fastest way to find the file: **Rinval > Save System Pro > Open Save Folder**.
