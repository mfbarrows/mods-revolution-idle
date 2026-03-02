# Revolution Idle — Anti-Cheat Analysis

**Dumped via:** Il2CppDumper  
**Modding framework:** BepInEx 6  
**Source file:** `Decompiled/dump.cs`

---

## Overview

The game uses a multi-layered protection stack covering memory, runtime timing, save-file integrity, and debugger/injection detection. All detectors ultimately funnel into a single `BanPlayer(string reason)` call.

---

## Layer 1 — Custom `Anticheat` MonoBehaviour

**Class:** `Anticheat : MonoBehaviour` (TypeDefIndex: 2883)  
**RVA:** `0x32AE30` (Start), `0x32AEA0` (Update)

Runs every frame via `Update()`. Game-specific wrapper that calls into the ACTk detectors below and handles the ban endpoint.

| Method | RVA | Purpose |
|---|---|---|
| `PreventDebuggerAttachment()` | `0x32AD50` | Blocks debugger attachment at runtime |
| `PreventSpeedHack()` | `0x32ADD0` | Custom speed check (supplements ACTk) |
| `ObscuredCheatingDetected()` | `0x32AD10` | Callback when memory tampering is found |
| `BanPlayer(string reason)` | `0x32ABF0` | Terminal endpoint — called by all detectors |

---

## Layer 2 — ACTk (Anti-Cheat Toolkit by CodeStage)

The full ACTk asset is embedded. Four detectors are active.

### 2a. `ObscuredCheatingDetector`

**Class:** `ObscuredCheatingDetector : ACTkDetectorBase<ObscuredCheatingDetector>` (TypeDefIndex: 7880)  
**Namespace:** `CodeStage.AntiCheat.Detectors`

Detects **memory editors** (e.g. Cheat Engine). Every `Obscured*` variable stores an XOR-encrypted value alongside an optional plaintext "honeypot" fake. On every read, `TryDetectCheating<T>` is called inline to compare the two — if they diverge, cheating is flagged.

**Covered types** (all have generic instantiations present):

| Obscured Type | Underlying Type |
|---|---|
| `ObscuredInt` / `ObscuredUInt` | `int` / `uint` |
| `ObscuredLong` / `ObscuredULong` | `long` / `ulong` |
| `ObscuredFloat` | `float` |
| `ObscuredDouble` | `double` |
| `ObscuredBool` | `bool` |
| `ObscuredByte` / `ObscuredSByte` | `byte` / `sbyte` |
| `ObscuredShort` / `ObscuredUShort` | `short` / `ushort` |
| `ObscuredChar` | `char` |
| `ObscuredString` | `string` |
| `ObscuredDecimal` | `Decimal` |
| `ObscuredBigInteger` | `BigInteger` |
| `ObscuredDateTime` | `long` (ticks) |
| `ObscuredVector2` / `ObscuredVector2Int` | `Vector2` |
| `ObscuredVector3` / `ObscuredVector3Int` | `Vector3` |
| `ObscuredQuaternion` | `Quaternion` |

**Key fields:**
- `honeyPot` (`0x60`) — if enabled, keeps a fake plaintext value as a trap
- `floatEpsilon` (`0x70`), `doubleEpsilon` (`0x68`), etc. — allowed drift before trigger
- `LastDetectionInfo` — exposes `SourceType`, `HashValid`, `ObscuredValue`, `FakeValue`

**Key RVAs:**
- `TryDetectCheating<int, ...>` — `0x6FB2D0`
- `TryDetectCheating<float, ...>` — `0x6FB9A0`
- `TryDetectCheating<long, ...>` — `0x6FB490`
- `TriggerDetection()` — `0x2F3EE0`
- `OnCheatingDetected(...)` — `0x2F3980`

> **BepInEx note:** To bypass this, patches must target `TryDetectCheating<T>` or `OnCheatingDetected` to intercept before `BanPlayer` is reached. Alternatively, read `Obscured*` values via their encrypted backing fields rather than the property getter.

---

### 2b. `SpeedHackDetector`

**Class:** `SpeedHackDetector : ACTkDetectorBase<SpeedHackDetector>` (TypeDefIndex: 7881)  
**Namespace:** `CodeStage.AntiCheat.Detectors`

Compares 4 independent tick sources on a configurable interval (`interval` field at `0x58`). More than `maxFalsePositives` (`0x60`) sequential fails = cheat detected.

| Tick source | Field |
|---|---|
| Reliable (hardware) | `previousReliableTicks` `0x70` |
| Environment | `previousEnvironmentTicks` `0x78` |
| Realtime | `previousRealtimeTicks` `0x80` |
| DSP (`AudioSettings.dspTime`) | `previousDspTicks` `0x88` |

**Key RVAs:**
- `IsTicksCheated(...)` — `0x305280`
- `Update()` — `0x305D90`
- `TriggerDetection()` — `0x305D00`

---

### 2c. `TimeCheatingDetector`

**Class:** `TimeCheatingDetector : ACTkDetectorBase<TimeCheatingDetector>` (TypeDefIndex: 7894)  
**Namespace:** `CodeStage.AntiCheat.Detectors`

Makes HTTP requests to an online time server and compares with local time. Catches **offline time-forward** cheating (setting system clock ahead). Runs on a timed interval.

| Field | Offset | Purpose |
|---|---|---|
| `requestUrl` | `0x60` | URL queried for server time |
| `requestMethod` | `0x68` | `Head` (0) or `Get` (1) |
| `timeoutSeconds` | `0x6C` | Request timeout |
| `interval` | `0x70` | Minutes between checks |
| `realCheatThreshold` | `0x74` | Max allowed drift between checks (minutes) |
| `wrongTimeThreshold` | `0x78` | Max allowed local vs online difference (minutes) |
| `ignoreSetCorrectTime` | `0x7C` | If true, syncing to correct time isn't flagged |

**Result enum `CheckResult`:**
```
Unknown = 0, CheckPassed = 5, WrongTimeDetected = 10, CheatDetected = 15, Error = 100
```

**Key coroutines:**
- `<GetOnlineTimeCoroutine>d__57` — fires `UnityWebRequest` and parses HTTP Date header
- `<CheckForCheat>d__78` — core comparison logic
- `<ForceCheckEnumerator>d__69` — manual trigger

---

### 2d. `InjectionDetector`

**Class:** `InjectionDetector : ACTkDetectorBase<InjectionDetector>` (TypeDefIndex: 7878)  
**Namespace:** `CodeStage.AntiCheat.Detectors`

Detects **DLL/assembly injection** into the process.

**Key RVAs:**
- `StartDetection()` — `0x2F3470`
- `StartDetectionAutomatically()` — `0x2F3410`

> **BepInEx note:** BepInEx itself injects via a preloader, so this detector may fire. It must be patched or disabled before game assemblies load if it causes issues.

---

## Layer 3 — `SpeedHackProofTime`

**Class:** `SpeedHackProofTime : KeepAliveBehaviour<SpeedHackProofTime>` (TypeDefIndex: 7782)  
**RVA:** `0x2EC630` (Update)

A singleton that **replaces** `Time.deltaTime` / `Time.time` across game logic with values derived from a hardware tick counter (`currentReliableTicks` at instance offset `0x30`). Game systems that consume `SpeedHackProofTime.deltaTime` are immune to Unity timescale manipulation at the framework level — not just detected.

Static fields (set each frame):
```
reliableTime                  0x4
reliableDeltaTime             0x8
reliableUnscaledTime          0xC
reliableUnscaledDeltaTime     0x10
reliableRealtimeSinceStartup  0x14
reliableTimeSinceLevelLoad    0x18
speedHackDetected             0x1  (bool flag)
```

> **BepInEx note:** Patching `Time.timeScale` alone won't affect game speed. You'd need to patch `SpeedHackProofTime.get_deltaTime()` and related getters, or write to the static fields directly via `AccessTools`.

---

## Layer 4 — Encrypted Save Files

### `ObscuredFile` (TypeDefIndex: 7795)

Saves are encrypted and contain a **4-byte CRC hash header** written by `ObscuredFileCrypto.WriteHash()`.

| Event | Trigger |
|---|---|
| `NotGenuineDataDetected` | Hash mismatch — file was externally modified |
| `DataFromAnotherDeviceDetected` | Device ID embedded in save doesn't match current device |

**Crypto class:** `ObscuredFileCrypto` (TypeDefIndex: 7796)  
- `Encrypt(Stream, Stream, EncryptionSettings)` — RVA `0x2D8350`  
- `Decrypt(Stream, Stream, EncryptionSettings)` — RVA `0x2D8340`  
- `CalculateHash(Stream)` — RVA `0x2D8200` — xxHash variant, 4 bytes

### `ObscuredPrefs` (TypeDefIndex: 7815)

`PlayerPrefs` is also encrypted end-to-end via `ObscuredPrefs`.

### `ObscuredFileSettings` / `ObscuredFilePrefs`

Configures encryption algorithm, device lock level, and key material.

> **BepInEx note:** Patching `NotGenuineDataDetected` / `DataFromAnotherDeviceDetected` callbacks, or hooking `ObscuredFileCrypto.Decrypt` to intercept decrypted bytes, are the primary avenues for save editing.

---

## Layer 5 — In-Memory Variable Encryption (ObscuredTypes)

Game state fields are declared as `Obscured*` types rather than primitives. Custom `JsonConverter`s handle serialization:

| Converter | TypeDefIndex |
|---|---|
| `ObscuredIntConverter` | 3548 |
| `ObscuredBoolConverter` | 3549 |
| `ObscuredDoubleConverter` | 3550 |
| `ObscuredStringConverter` | 3551 |
| `ObscuredTypesNewtonsoftConverter` | 7850 |

This means editing a raw `int` address in memory will mismatch the encrypted backing field and trigger `ObscuredCheatingDetector`.

---

## Modding With BepInEx 6 — Key Considerations

| Risk | Mitigation |
|---|---|
| `InjectionDetector` may flag BepInEx's preloader injection | Hook `InjectionDetector.StartDetectionAutomatically` to no-op, or `ACTkDetectorBase.StartDetection` |
| `ObscuredCheatingDetector` trips on memory-edited values | Use `AccessTools` to read/write the encrypted backing field (e.g. `hiddenValue` / `currentCryptoKey`) rather than the property |
| `SpeedHackDetector` trips on patched timescale | Patch `SpeedHackDetector.IsTicksCheated` to always return false, or `TriggerDetection` to no-op |
| `TimeCheatingDetector` flags offline time changes | Patch `<CheckForCheat>d__78.MoveNext` or stub `get_LastResult` to return `CheckPassed` |
| `BanPlayer(string)` is the single terminal endpoint | Patching it to a no-op is a reliable last-resort safety net regardless of which detector fires |
| Save file hash breaks after edits | Hook `ObscuredFileCrypto.CalculateHash` or re-encrypt saves with the correct key after editing |

### Useful RVA Quick Reference

| Symbol | RVA |
|---|---|
| `Anticheat.BanPlayer` | `0x32ABF0` |
| `Anticheat.PreventDebuggerAttachment` | `0x32AD50` |
| `ObscuredCheatingDetector.TryDetectCheating<int>` | `0x6FB2D0` |
| `ObscuredCheatingDetector.TryDetectCheating<float>` | `0x6FB9A0` |
| `ObscuredCheatingDetector.TryDetectCheating<long>` | `0x6FB490` |
| `ObscuredCheatingDetector.OnCheatingDetected` | `0x2F3980` |
| `SpeedHackDetector.IsTicksCheated` | `0x305280` |
| `SpeedHackDetector.TriggerDetection` | `0x305D00` |
| `TimeCheatingDetector.<CheckForCheat>d__78.MoveNext` | `0x309220` |
| `SpeedHackProofTime.get_deltaTime` | `0x2EC8C0` |
| `ObscuredFileCrypto.CalculateHash` | `0x2D8200` |
| `ObscuredFileCrypto.Decrypt` | `0x2D8340` |
| `InjectionDetector.StartDetection` | `0x2F3470` |
