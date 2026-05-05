# Changelog

## [1.1.0] - 2026-05-03

### Added
- `StorageMode` enum on `SaveConfig` - **File** (default) or **PlayerPrefs**
- `EncryptionMode` enum - **None** or **Aes256**
- `IntegrityMode` enum - **None** or **Sha256**
- `PlayerPrefsBackend` - stores Base64-encoded blobs in Unity's PlayerPrefs
  (good for tiny saves, WebGL, cloud-synced platforms)
- Custom `SaveConfig` inspector with mode dropdowns, encryption-key generator,
  contextual hints, and inline action buttons (Open Inspector, Reveal Folder,
  Wipe, Restore .bak)
- `SaveSystemDemoHub` MonoBehaviour - live two-pane on-screen demo with mode
  switches, SAVE/LOAD/DELETE buttons, and a rolling activity log. Drop on a
  GameObject, hit Play, record video.
- Live mode-switching: changing storage mode at runtime drops the cache so
  the next read hits the right backend immediately.
- 25 new harness tests covering the PlayerPrefs backend (basic round-trip,
  Has/Delete/Keys, encryption + integrity composability, cross-mode isolation,
  multi-file, edge cases). Total harness coverage: **227/227 passing**.

### Changed
- `SaveManager.Backend` is now a property that reads `SaveConfig.storageMode`
  and returns the chosen backend instead of a fixed `FileBackend`.
- Cache invalidation is hooked at every `SaveManager` entry point so the
  cache stays correct under live mode-switching.

### Compatibility
- `SaveConfig.encryptionEnabled` and `SaveConfig.checksumEnabled` are kept as
  shim properties over the new enums - no code changes required for users
  upgrading from 1.0.

## [1.0.0] - 2026-04-30

Initial release.

- Layer 1 direct API: `SaveSystem.Save / Load / LoadInto / Has / Delete / Keys`
- `SSP` short alias for the daily driver
- JSON serializer with built-in support for primitives, collections, and Unity math types
- AES-256-CBC encryption + SHA-256 integrity checksum
- File storage backend with atomic write-then-rename
- Save Inspector editor window with decrypted view
- `Rinval > Save System Pro > ...` editor menu
- Demo scene for video walkthroughs
