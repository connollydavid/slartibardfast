# slartibardfast — field-tested Aaru fixes

A public archive of a PR-grade fix set for the [Aaru Data Preservation Suite](https://github.com/aaru-dps/Aaru), developed against real disc-preservation work (a pressed Creative Audigy 4 Pro install CD dumped on two independent optical drives) and verified against the community reference image.

Nothing here has been submitted as a pull request to `aaru-dps/Aaru`; the branches are self-contained and each unit builds on its own.

## Branches

| Branch | Base | Commits |
|---|---|---|
| `fixes/v5.4.2` | v5.4.2 (`7266fca89`) | 10 — the full fix set, unit-tested and hardware-verified |
| `devel-fixes` | upstream `devel` @ `9798a8503` (v6-alpha) | 7 — faithful ports where the v6 layout still needs them |

Build both with their respective SDKs (.NET 8 for v5.4.2, .NET 10 for devel) after `git submodule update --init --recursive` (cuetools.net).

## The fix set

| # | Fix | Upstream issue | `fixes/v5.4.2` | `devel-fixes` |
|---|---|---|---|---|
| F1 | Windows SATA ATAPI optical drives misclassified as ATA, making every media command refuse to run ("Please use device-info command for ATA devices"). Falls back to SCSI INQUIRY when the IDENTIFY PACKET DEVICE probe fails and the cached descriptor says MultiMediaDevice/removable | — | `Fix Windows SATA ATAPI optical drives being classified as ATA` | ported → `Aaru.Devices/Windows/Device.cs` |
| F2 | Aaru crashes when no console window is attached (progress line clearing, `--pause` key wait) | [#562](https://github.com/aaru-dps/Aaru/issues/562) | `Do not crash when no console window is attached` | **partial**: v6 progress rendering moved to Spectre.Console (handles redirected output itself); only the `--pause` exit `Console.ReadKey` guard remains, ported |
| F3 | TOC / session-info `Prettify` byte-rotates packed MSF track addresses: minutes taken from byte 1, frames from the reserved byte 3 (MMC packs frame in byte 0). A session track at MSF 00:02:00 printed as `LBA 512, or MSF 02:00:00`; a lead-out at LBA 192480 printed as `MSF EF:02:00`. New shared `TrackAddress` helpers; `Prettify` now takes the known address form (Lba / Msf / Unknown, which prints both readings); duplicated private `LbaToMsf` helpers deduped. Decoding semantics unchanged | — | `Fix MSF byte rotation in formatted TOC and session info Prettify` + `Drop the dead private LbaToMsf helper left in FullTOC` | ported (incl. the two Aaru.Gui call sites that only exist in v6) |
| F4 | `image convert` to a data-file extension (`.bin`, `.img`, `.sub`, `.mdf`) made CDRWin/CDRDAO/CloneCD/Alcohol120 open the same file twice → confusing "being used by another process"; unguarded `SetTracks` opens crashed the CLI leaving truncated files. Collision now refused in `Create()` before any file is opened, via a localized message; `SetTracks` opens wrapped | — | `Refuse image convert output paths that collide with data files` | ported |
| F5 | `image decode` printed "decoder not yet implemented" for all nine CD sector tags. New `SectorTags` decoder covers sync, header (BCD MSF + mode), sub-header, EDC, ECC(/P/Q), 96-byte subchannel (de-interleaved to sequential P/Q/R-W, then Q-pretiffied with position-mismatch marking) and track flags | — | `Decode CD sector tags in the image decode command` + `De-interleave subchannel tags when decoding them` | ported; also fixes a **new upstream crash**: `image decode` on devel threw `NotSupportedException` from Spectre's option binder on every invocation because `[DefaultValue(0)]` on `ulong StartSector` boxes an `Int32` that `UInt64Converter` cannot consume (fixed with a string default) |
| F6 | Unreadable-subchannel retries were bounded by the same pass count as data-sector retries; new `--retry-subchannel-passes` separates them (default: follow `--retry-passes`) | [#554](https://github.com/aaru-dps/Aaru/issues/554) | `Add separate retry pass count for unreadable subchannels` | ported onto the v6 `RetryPassTracker` architecture |
| F7 | Some drives return the subchannel stream misaligned against the data sectors (a real +1-sector skew was observed on a USB BD drive); valid mode-1 Q lines in `sub.log` now carry a `POSITION MISMATCH` marker when the Q absolute position differs from the sector the tag was read from | — | `Mark Q subchannel position mismatches in the subchannel log` | ported |
| F8 | Blank-class read errors on rewritable media were retried like real failures; `--no-retry-blank` skips retries, stores zeros and logs the extents as blank-not-bad | [#667](https://github.com/aaru-dps/Aaru/issues/667) | `Add option to not retry blank sectors on rewritable media` | **not ported — already upstream**: v6 `Sbc/Error.cs` detects the BLANK CHECK class unconditionally and skips retries without an option |

## Verification

### Unit tests (on `fixes/v5.4.2`)

New corpus-free suites (`Aaru.Tests/Devices/CD/{TrackAddress,TOC,Session,Subchannel,SectorTags}.cs`, `Aaru.Tests/WritableImages/PathCollision.cs`): fixtures built from the real disc (CRCs generated with `CRC16CCITTContext`, interleaved subchannel fixtures assembled with the de-interleave layout), all passing. Full-suite runs were diffed against a pristine v5.4.2 baseline worktree: identical pre-existing failure sets (the corpus-dependent tests requiring `/mnt/AaruTests`), plus the new passes — no regressions.

The `Aaru.Tests` project **does not build on upstream devel** — 19 `CS0122` errors referencing internal types. Verified identical on clean `9798a8503` (throwaway worktree) and on `devel-fixes`, i.e. pre-existing, so the new tests are not ported to devel; they cover the same decoder code paths that the ports reuse.

### Hardware (on `fixes/v5.4.2` rebuild)

- `dev info D:` — ASUS DRW-24D5MT SATA BD drive, misclassified before F1, now detected as ATAPI/MMC (F1).
- `m info D:` — session/TOC lines print `Track starts at MSF 00:02:00 (LBA 0)` and the lead-out `42:48:30` instead of the old `LBA 512, or MSF 02:00:00` / `MSF EF:02:00` (F3).
- `image convert` to `.img`/`.bin` paths → clean refusal, zero files created; to descriptor extensions → images whose data and `.sub` files hash-match the existing verified artifacts (F4).
- `image decode` → all CD sector tags decoded from the real AaruFormat dump (F5).
- Full dump on D: with `--retry-subchannel-passes 2` → pass log shows "82 in pass 1, 37 in pass 2", separate from the sector retry budget (F6).
- Dump `sub.log` → 7,418 `POSITION MISMATCH` markers exposing the drive's one-sector subchannel skew, cross-checked against an independent ASUS CloneCD `.sub` capture (F7).
- The dump's track MD5 `21d6cb4f40a9de76ea0a732ba2f33300` matches the community reference (`SB_INSTALL.iso` from the Vogons thread) bit-for-bit across three drives — the fixed tools did not change a single verified byte.

### Devel ports

Each ported unit compiles under .NET 10 on top of its dependencies (`Aaru`, `Aaru.Images`, `Aaru.Devices`, `Aaru.Gui`, `Aaru.Tests.Devices`, full solution minus the pre-broken `Aaru.Tests`); `image decode` F5 behaviour re-verified live against the real dump with the devel binary, and F6's option is verified end-to-end through `--help` and `--debug` logging. Hardware re-runs on the v6 binary were not performed.

## Notes

- License: LGPL-2.1-or-later, same as Aaru.
- `devel-fixes` uses a single branch for all ports (the original plan was per-fix branches; squashing per-fix commits onto one ordered branch keeps each port compilable against its predecessors).
- The v5.4 `Constructor.cs` classification fix intentionally touches only the Windows `IOCTL_STORAGE_QUERY_PROPERTY` site; the non-Windows fallback was left as-is (documented in the commit).
