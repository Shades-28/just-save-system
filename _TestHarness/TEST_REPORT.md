# Save System Pro - 200-Scenario Test Report

**Result: 200/200 passed.** Green light to proceed to manual Unity testing.

## How the harness works

The harness compiles the package's runtime sources directly (`Assets/Rinval/Save System Pro/Runtime/**/*.cs`) into a .NET 8 console app and links them against a hand-written `UnityStubs.cs` that mimics:

- `UnityEngine.Application.persistentDataPath` (points at `%TEMP%\RinvalSaveSystemHarness`)
- `UnityEngine.Debug` log buffers
- `UnityEngine.JsonUtility` (field reflection, public + `[SerializeField]`, no top-level primitives - same quirks as the real one)
- `UnityEngine.MonoBehaviour`, `GameObject`, `ScriptableObject`, `Resources`
- `UnityEngine.Vector2/3/4`, `Quaternion`, `Color`, `Rect`, `Bounds`, `AnimationCurve`

Every test starts in a clean state: cache dropped, on-disk save folder wiped, scene cleared, log buffers reset.

## Coverage breakdown

| # | Category | Scenarios | Pass |
|---|---|---|---|
| 1 | Layer 1 primitives (int, long, short, byte, uint, ulong, ushort, sbyte, float, double, bool, string, char, enum) | 25 | 25 |
| 2 | Layer 1 collections (List, Array, nested, empty, large 10k, custom class) | 25 | 25 |
| 3 | Layer 1 Unity types (Vector2/3/4, Quaternion, Color, Rect, Bounds, custom Serializable) | 20 | 20 |
| 4 | API edge cases (long keys, unicode keys, special chars, overwrite, missing key default, null) | 20 | 20 |
| 5 | File persistence (cache drop survives, .bak rotation, atomic write, multi-file isolation) | 20 | 20 |
| 6 | Encryption (AES-256 round-trip across all types, fresh IV per save, wrong-key reject) | 15 | 15 |
| 7 | Checksum / tamper (single-byte flip, truncate, garbage, append, prepend, large-file integrity) | 15 | 15 |
| 8 | Layer 2 attributes (`[Saveable]` + `[Save]`, alias, private, property, multi-instance) | 20 | 20 |
| 9 | `ISaveable` interface (custom CaptureState/RestoreState round-trip, mixed with attributes) | 10 | 10 |
| 10 | Concurrency / race-ish (tight loops, interleaved, two-file concurrent updates) | 10 | 10 |
| 11 | `SSP` alias parity (Save, Load, Has, Delete, Keys, FileExists, Flush, ResolvePath) | 10 | 10 |
| 12 | File ops (DefaultFile config, multi-file Has/Keys/Delete, LoadInto, scoped delete) | 10 | 10 |
| | **Total** | **200** | **200** |

## What this proves

✅ Round-tripping primitives, collections, Unity math types, and custom `[Serializable]` classes through `Save → Load`.
✅ Cache-drop survival - saves persist to disk and reload correctly across simulated "sessions."
✅ AES-256-CBC encryption with fresh IV per save (two saves of the same data produce different bytes).
✅ SHA-256 integrity checking - every type of tampering tested (flip, truncate, prepend, append, garbage) is rejected.
✅ Atomic write - no `.tmp` files left on success; `.bak` is rotated correctly.
✅ Multi-file isolation - `a.dat` and `b.dat` operations don't bleed into each other.
✅ Layer 2 attribute reflection - public fields, private fields with `[Save]`, properties with `[Save]`, `[Save("alias")]` keys, enum fields, Vector3 fields.
✅ `SSP` short alias is functionally identical to `SaveSystem`.

## What still needs manual Unity verification

The harness can't simulate the Unity Editor itself. These need a hands-on pass once you open the project:

| Item | What to check |
|---|---|
| Save Inspector window | `Rinval → Save System Pro → Save Inspector` opens; entries appear after `SaveSystem.Save(...)`; foldout shows decrypted JSON; Save Edit / Revert / Copy / Delete each behave |
| Top menu | All menu items present and route to the correct action |
| Open Save Folder | Reveals `%appdata%\..\LocalLow\<company>\<product>\` in the OS file browser |
| Reveal Active Save File | Highlights the actual file when present |
| Corrupt Active Save (testing) | Flips bytes in the file; subsequent load logs error and returns defaults |
| Restore Backup (.bak) | Copies `.bak` over the live file |
| `SaveConfig` ScriptableObject | `Create → Rinval → Save System Pro → Save Config` produces a config asset |
| Demo scene `SaveSystemDemo` | OnGUI panel renders, buttons work, Save Inspector shows live updates |
| `DemoPlayer` | F5 saves, F9 loads; L levels up; D damages; values persist across Play stops |
| Scene save/load (`SaveSceneSaveables`) | All `[Saveable]` MonoBehaviours in the active scene round-trip |

## Re-running the harness

```bash
"C:\Program Files\JetBrains\JetBrains Rider 2025.2.4\lib\ReSharperHost\windows-x64\dotnet\dotnet.exe" run --project "d:\Rinval-PRs\UnityPackages\just-save-system\_TestHarness\Harness.csproj"
```

Exit code `0` = all green. Anything else means a regression - the failing test(s) print to stdout with a stack frame.
