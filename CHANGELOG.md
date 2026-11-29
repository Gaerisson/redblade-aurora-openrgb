# Changelog

All new release notes are written in English. Version 0.x is experimental; hardware validation is recorded separately from build and host-test results.

## 0.17.0 - Studio audit fixes and signed firmware

- Studio 0.17.0 bundles the unchanged Full 0.16.0 and Core 0.12.1 firmware; no keyboard update is needed.

- Studio installs a downloaded firmware only if it carries a RedBlade+ ECDSA P-256 signature (`<bin>.sig` release asset, checked by the updater and by the elevated hardware broker). Bundled firmware, the manufacturer restore procedure and manual SonixFlasher use are unchanged. Releases up to v0.16.0 are unsigned, so Studio uses its bundled firmware for them. New maintainer commands: `--generate-signing-key`, `--sign-firmware`, `--verify-firmware-signature`. The release public key is now embedded, and the current Full 0.16.0 and Core 0.12.1 BINs ship with signatures. An unsigned release now says so instead of suggesting a retry.
- The updater no longer downloads the Studio executable and firmware again every 10 minutes when a verified copy is already prepared. A release with a missing asset no longer blocks firmware preparation.
- Refusing the Windows authorization prompt no longer blocks later keyboard operations until restart. OpenRGB and Aurora are restored even if stopping the managed OpenRGB fails. An effect's managed OpenRGB server no longer stays running after the effect.
- Finished job folders older than a day are purged; private VIA backups are kept. Cancel appears only for operations that can stop. A busy or refused job reports its cause.
- Firmware feature requirements (Full 0.10–0.15) are checked on all four profiles. Previews are now opt-in for new installs.
- UI: the error banner clears after the next successful action, refused settings revert, effect slider updates are coalesced, the update dialog always closes, an empty key selection gets its own message, a running "selected keys" effect follows the selection, and Ctrl+Z/Y are ignored while a dialog is open.
- Release tools write LF `SHA256SUMS`, refuse to overwrite an existing asset, check that the executable version matches the project and bound the self-test run.

## 0.16.0 - Full keyboard lock

- **Fn + L** disables keyboard-generated host input with a red background. **Fn + Shift + L** selects black. L blinks red in both modes. Press physical **Fn + L** to unlock, then release every key before input resumes. This recovery chord remains available after VIA remapping.
- Locking stops Turbo, Recorder and movement helpers, releases held keyboard/media/mouse reports and clears one-shot modifiers and temporary VIA layers, preserving configured default layers and the saved keymap. A flash-resident host-driver proxy suppresses keyboard/NKRO, mouse and consumer/system reports while preserving Raw HID and host LED reads. Deferred QMK output stays suppressed through the key-release/tapping drain.
- Lock feedback overrides ordinary RGB Off, zero master, Aurora and native effects; USB suspend still blanks the keyboard and clears the runtime lock. It is not saved to a profile or automatically resumed.
- Studio upgrades add Fn+L only to an empty/transparent Fn-layer cell; custom bindings, other layers and macros remain intact. Bilingual searchable help, the Fn explorer and embedded shortcut PNG/SVG maps include the new command.
- Full and Studio are 0.16.0; Core 0.12.1 and its published BIN remain unchanged. No profile schema, input polling, PWM clock or scan interrupt change. Hardware acceptance is recorded separately from automated tests.

## 0.15.0 - Maximum modifier highlights

- Studio adds **Maximum highlight intensity** for physical Ctrl, Shift and Alt highlights. Enabled, their non-black colors use value 255 before the existing master/output limits; disabled, the previous palette-dependent levels remain. Fn hints, helper/status cues and general host colors are unaffected. Existing profiles default to disabled.
- Profile byte 15 stores a strict 0/1 flag without changing the 1696-byte schema. All-profile save/restore guards prevent using it with firmware older than Full 0.15.0. Old JSON remains compatible.
- Full and Studio are 0.15.0; Studio includes the updated BIN. Core 0.12.1 and its published BIN remain unchanged. Tests cover literal 255 RGB output, master limits, local/host eligibility, dim stability and black/Off/Fn/suspend priorities.
- Expanded the brightness audit: ordinary RGB channels already support 255, and no additional lower driver cap was found at that level. No electrical overdrive or scan/PWM/current change is included; a general brightness increase beyond an already-maximized profile has not been demonstrated.

## 0.14.1 - Stable modifier dimming

- Fix whole-keyboard flickering while Ctrl, Shift or Alt dims the background, with both Aurora and autonomous lighting. The old flush briefly copied a bright frame into the live PWM buffer before dimming it. Each background channel is now scaled before it reaches that buffer.
- Preserve raw colors, useful-key highlights, helper/status priorities and release restoration. No extra RGB framebuffer, interrupt masking, input hook or USB/scan/PWM timer change is introduced.
- Add a regression test that executes the actual production-patched Sonix flush with a simulated PWM interrupt at the former bright-frame publication point. The test fails on 0.14.0 and covers local and host modes.
- Full and Studio are 0.14.1; Studio bundles the corrected BIN. Profile settings and Core 0.12.1 remain unchanged. On-device confirmation of this correction is pending.

## 0.14.0 - Modifier spotlight

- Optional background dimming makes physical Ctrl, Shift and Alt shortcut highlights stand out. Studio offers a toggle and a 0-100% amount; enabling selects 70%. Zero disables it and existing profiles keep zero until edited.
- Dimming follows the existing local-only / also-over-host highlight mode. Modifier combinations preserve the union of useful AZERTY/QWERTY keys. Fn guidance, RGB Off, USB sleep, Turbo phases, Recorder, Windows lock and active lock indicators retain priority.
- The final output copy is dimmed while raw render colors stay intact: repeated static/native frames do not compound the attenuation, and releasing modifiers restores background brightness. No new RGB framebuffer, interrupt or polling/scan timer change is introduced.
- Profile byte 14 stores the percentage without changing the 1696-byte schema or four-profile layout. Studio rejects nonzero values when saving/restoring to firmware older than Full 0.14, including hidden profiles. Old JSON defaults to zero. Core 0.12.1 and its BIN remain unchanged.
- Full and Studio are 0.14.0. Build/host/UI checks and resource guards are separate from physical acceptance of this option, which remains pending.

## 0.13.1 — USB shutdown lighting

- Full 0.13.1 and Core 0.12.1 monitor the hardware USB SOF frame counter without adding interrupts. A counter frozen for 250 ms triggers suspension even if the configured state is stale; suspension explicitly flushes black to all 109 LEDs.
- The RGB timeout and Full fallback profile remain independent, so closing Aurora alone retains the configured fallback. A host or hub that continues real SOFs after Windows shuts down cannot be distinguished from an active host. Physical shutdown and wake have not yet been tested. Studio 0.13.1 bundles both updated editions.

## 0.13.0 — Turbo indicators, middle-click and optional Anti-AFK

- Fn and the Turbo target follow each generated press and release in Direct and standard lighting modes. A dedicated update commits only their six LED bytes after the HID report; the general RGB frame interval remains 33 ms. At high rates the LEDs can appear steady.
- Fn + T, then Mute selects middle-click Turbo on release. Mute and Fn use cyan, Volume Down stays amber for left click, and Volume Up stays violet for right click. Selection does not change audio. The target key, Esc, another helper and suspension stop/release generated clicks.
- The factory Turbo rate is now 60 actions/s instead of 50; saved profiles retain their selected rate. This shortens the nominal repeat period from 20 to about 16.67 ms, without claiming lower first-input latency or universal game detection. USB polling stays 1 ms and no missed actions are replayed in a burst.
- Optional Fn + I toggles Anti-AFK: after about 30 seconds idle, an alternating ±8-pixel horizontal mouse movement followed by an 80 ms W press, a 40 ms gap and an 80 ms S press, then another idle period. W is the physical Z key on AZERTY; without game-focus detection, these keys can type in other applications. Arming is refused while keys or modifiers are held. It starts off, stops on keyboard activity including advanced VIA actions, Esc, Fn + I, another helper, suspension, reset or the optional helper timeout, and shares the Auto-W module switch. Game compatibility varies. It neither logs input nor observes another mouse.
- Full 0.13 keeps the profile wire format unchanged and retains 80 usable SRAM bytes after linking. Core remains 0.12.0 with the same BIN. Studio 0.13 embeds both editions and displays each edition's actual version.
- Guided upgrades add Fn + I only if that Fn-layer cell was empty or transparent; custom bindings, other keys, macros and saved profile rates are preserved. English/French maps and the interactive Fn guide document the new controls.
- Build and host checks are recorded separately from physical acceptance of the new firmware.

## 0.12.1 — Studio software patch

- The normal-user GUI can optionally start with Windows via the current user’s HKCU Run setting, off by default. Startup does not take RGB control or request elevation. The first hardware operation may request UAC; an owner-lifetime broker reuses access for subsequent operations in the Studio session.
- The native prerequisites window checks WebView2, Visual C++ x64 and bundled firmware, flasher and layout. The embedded WebView2 bootstrapper obtains the full runtime from Microsoft; Visual C++ is also downloaded from Microsoft. First-time installation requires internet. OpenRGB 1.1 is downloaded and verified from its official source as needed, not bundled; Setup detects the custom 109-LED VialRGB controller.
- Software effects rediscover the controller after SDK device-list changes and resume only with strict identity checks. Playback status and errors are visible in Effects. The update notice appears within the visible idle app, with installation guidance; Later and Escape defer automatic installation until the next launch.
- Software-only update: Full/Core firmware and BINs remain 0.12.0; no reflash is necessary. The release has ten assets: EXE, ZIP, two firmware BINs, two manifests, SHA256SUMS and three source archives. Benchmarks and images remain in the repository and source packages.
- Managed OpenRGB 1.1 twinkle animation was confirmed on the preparation keyboard. Stop/restore and a second wave job succeeded with the same broker and no second UAC prompt. Terminating Studio cancelled the effect, exited the broker and restored OpenRGB. Clean-PC installation and physical Core acceptance remain unverified; Full 0.12.0 hardware results are described below.

## 0.12.0 preview — Reactive lighting and contextual helpers

- New bilingual Setup page guides identification, Full/Core flashing, verified OpenRGB installation, 109-LED SDK detection and a six-second lighting test. The pinned portable OpenRGB 1.1 download is hash-checked, bounded and installed with protected permissions. Existing RGB applications are restored; a separate local SDK port is reported when an existing server cannot expose the keyboard.
- Startup update notices coordinate with the native updater. Later and Escape defer automatic installation until the next launch, while firmware installation always remains explicit.
- Revised English/French labels and hardware messages, technical error details, and clearer shortcut maps. Keyboard colors fill each key uniformly; gaming selection uses exactly four physical positions (ZQSD/WASD). The RGB preview decoration no longer moves independently of its LEDs.
- Holding Fn reveals its shortcut guide while Full lighting is off with Fn+F4, then returns to darkness on release. USB suspension remains dark; globally disabling the QMK matrix with VialRGB Off still suppresses the guide.
- Unsupported legacy identity replies are distinguished from verified Full firmware, unrelated replies are rejected, and first-install stock VIA migration requires an explicit acknowledgement. Backups are retained; dimension mismatches report only protocol/layer/size metadata and never trigger an unsafe restoration. Failed installations retain their verified identity, stage and backup location.
- Full adds reaction timing up to approximately 4 seconds, cross waves and a global double pulse. Smooth geometry is computed once per frame; existing packed trail storage and boot-only fields are reused. Continuous typing does not freeze older trails.
- Optional Ctrl/Shift/Alt highlights reveal useful factory-position shortcuts. Choose off, autonomous lighting only, or explicit overlays over host RGB. Fn, automation, Off and USB suspension retain their priorities; the shortcut layout follows AZERTY/QWERTY configuration.
- Studio adds Aurora, Comet and Embers presets, cross/pulse overlays and PC reaction durations up to 8 seconds with at most 32 transient input events. Native and preview formulas match.
- Interactive Fn explorer explains hovered/clicked factory bindings and Shift alternatives, including disabled modules. It sends no keyboard commands and does not claim to monitor physical Fn.
- Configuration remains schema1/1696 bytes with four profiles. Bytes12/13 store the new options; legacy defaults remain zero and restoration refuses incompatible settings in any profile.
- The brightness audit identifies no hidden software gain, while leaving multiplexing optimization as an unmeasured hardware engineering question. No PWM/drive-current/scan-clock change is included.
- Build and host tests are separate from on-device acceptance; see release notes for the final validation scope.

## 0.11.1 preview — Studio shortcut viewer and color intensity

- Click the shortcut map to open a large, accessible reader. Zoom with the wheel or buttons (10–600%), drag to pan, use Fit / Fit width / 100%, and press Escape to close. The image initially fills the available width; both languages are supported.
- Maximize selected colors raises non-black selected keys to HSV value 255 while preserving exact hue/saturation, intentional off keys, other profiles and the global brightness setting. Undo/redo is supported; Apply saves the change. Aurora/OpenRGB keeps control of its own stream colors.
- Clarified brightness: the 100% master is a multiplier, not an extra gain. Default local colors use value 64; saved custom colors already support 255. No PWM, electrical limit, firmware, or input-timing change is included. Full/Core BINs remain exactly 0.11.0; no flash is needed for this Studio update.
- Applying settings pauses RGB applications and writes onboard settings before restoring them. Lighting transitions during that operation do not demonstrate a sustainable brightness boost; the multiplexed driver is not overclocked.

## 0.11.0 preview — Color Lab and reactive lighting

- Color Lab adds drag and marquee selection, selection groups, solid and linear/radial fills, a palette, bounded 24-step undo/redo and the option to retain active-profile edits when connecting.
- Nine OpenRGB PC effects support palettes, zones, direction, scale and reactive overlays. Raw Input is filtered to the Red Blade device and recent events are bounded in memory; no scan-code or keystroke log is stored.
- Full 0.11 adds autonomous key fade, ripple and horizontal wave styles. Each new press restarts the single wave. Core remains OpenRGB/VIA only. Wire size and profile count are unchanged.
- Fixed French shortcut-map packaging: both PNGs are embedded in the main application. The map appears first in the guide, keeps its zoom across state refreshes, and has loading/error feedback. Real WebView2 regression checks cover both languages.
- Full 0.11 programming/checksum and identity passed on the preparation keyboard. VIA/macros and all four profiles were restored with complete readback after recovery from a malformed immediate identity reply. The owner confirmed typing, numpad, saved ripple/color and PC reactive typing. The read-only reconnect fix has regression coverage; no second physical flash, power-cycle, sustained-load or physical latency result is claimed. Core 0.11 is build/host-tested. Published 0.10 artifacts are unchanged.

## 0.10.0 preview — Studio and firmware

- Simplified active-profile editor, bilingual zoomable shortcut guide, application icon and explicit keyboard controls. The four-profile protocol remains compatible.
- Replaced the 0.9 native interface, including its confirmed dropdown disposal crash path, with a WebView2 interface; hardware-free UI checks exercise the bridge and navigation.
- Added official GitHub update checks and verified downloads, with optional automatic Studio restart when idle and no pending edits or hardware operation. Firmware flashing remains an explicit guided operation.
- Full 0.10 adds optional Caps Word and an automatic helper timeout, disabled by default. Core is rebuilt as 0.10. Studio provides six software RGB effects through OpenRGB. Full 0.10 programming/checksum, later identity, VIA/macro restoration and profile save/readback passed on the preparation keyboard; the owner confirmed input and Aurora. Corrected immediate post-flash identification retries after the first run exposed a timeout; power-cycle persistence remains untested.

## 0.9.0 preview — Studio and Full firmware

- Portable Windows x64 Studio: English/French, AZERTY/QWERTY legends, offline editing, guided Full/Core flash and explicit configuration jobs.
- Full: four persistent profiles, each with 109 HSV key colors, 24 effect colors and ten module enables; independent two-bank flash storage preserves the existing VIA EEPROM allocation.
- Fn focus hides unrelated keys while Fn is held; disabled module shortcuts are hidden. Existing Turbo and temporary Recorder slots remain available.
- 0.9.0 physical persistence, power-cycle and flash validation has **not** been performed. Last keyboard-validated Full release: 0.8.1.
- Studio uses the project's logo, crimson/charcoal/white styling and a physical 109-key editor. Guided flash verifies a normal-to-bootloader transition on the same USB port and uses protected staging; RGB recovery respects GUI-only OpenRGB setups.

## Unreleased — Windows tooling recovery

### Fixed
- Restart standalone OpenRGB before Aurora after HID measurements, waiting for the SDK on the original server port (PR #1).
- Roll back configuration and recover the previous RGB applications/service when Windows setup fails (PR #1). Recovery now also covers failed restarts, individual rollback-copy failures and callers that escalate warnings; the original error is preserved and standalone application commands are retained.
- Report the selected firmware edition and its actual minimum version when installing Fn bindings: Full 0.7.0, OpenRGB Core 0.8.0 (PR #2).
- Add nine simulated Windows recovery/restart scenarios to CI and two installer version regressions. Firmware and published BINs are unchanged.

## 0.8.1 — Dedicated Windows-lock status

### Fixed
- The upper-right Windows indicator now follows Game Mode: Fn + Windows turns it on when Windows keys are disabled; unlocking turns it off. Holding/releasing Fn alone no longer changes it. Both Windows-key RGB backlights retain their red locked status, and Fn retains its independent RGB hints.
- The dedicated status light remains authoritative with RGB Off. Defaults, short Fn + Esc/boot entry, initialization and USB suspension turn it off with Game Mode. Core has no added Windows lock and leaves this indicator off.
- Actual Full/Core keymap-hook regressions cover Fn press/release, lock/unlock, RGB Off, defaults, suspend/wake and boot entry. Eight actual-C suites and eleven Python checks now run in CI. Hardware scope is recorded separately.

## 0.8.0 — Latched Hyper speeds, reactive white and mouse Turbo

### Added
- Two separately built editions: OpenRGB Core (RGB/VIA only, no game features) and full RedBlade+. Each has its own BIN, manifest and exact source package.
- Higher, persistent speed selections: Recorder 0.5×–2× in 0.25× steps, then 4×, 8× and Hyper. Hyper requests one key edge per millisecond while keeping the minimum 5 ms loop release gap. Releasing + keeps the selected value; − steps back down.
- Hold Fn + numpad −/+ for repeated steps (400 ms, then 150 ms); during active playback, bare numpad −/+ also adjusts speed. Outside playback, including recording, bare −/+ remains normal input. F8 restores Turbo 50/s and Recorder 1×.
- Keyboard/mouse Turbo targets up to 250/s: classic 5–100/s steps of 5, then steps of 25. Fn + R retains the classic 25/50/100 presets. A 16-bit fractional accumulator keeps intermediate high cadences accurate.
- Fn + T, then Volume − or Volume + selects left-click or right-click Turbo on release. The active volume key blinks amber/purple and Fn matches. The same volume target, Esc, Fn + T, F8 or USB suspension stops and releases it. Normal media behavior is retained outside click selection/running.
- Reactive white fallback after five seconds without RGB: physical typing, Turbo and Recorder replay light red key trails. Explicit Fn + F2 uses the same white/red effect. Default Host still gives fresh Aurora/OpenRGB colors priority; lock states and Off/suspend remain authoritative.
- Refreshed categorized shortcut diagrams and feature showcase images in English/French.

### Resources and limits
- Fixed reactive lifetimes use 55 bytes plus a count; the replay LED lookup lives in flash. Three Recorder slots now share 192 bytes, about 48 simple presses total, to preserve SRAM/stack reservations. Long delays/modifiers reduce capacity. The old, unmapped lighting-guide implementation is retired; its custom keycode stays reserved.
- Physical reactive lights follow matrix positions. Replay lights use factory usage positions, including when VIA remaps the keyboard. No recorded payload is exported or persisted.
- Native tests, ARM resource checks, actual device checks and unmeasured physical latency are distinguished in the manifest/audit.

## 0.7.0 — Local on-device validation build · Timed Recorder, optional loops and simpler shortcut groups

### Added
- Three temporary Recorder slots sharing a fixed 320-byte RAM arena. Fn + Calculator arms selection; Fn + 1/2/3 records into a slot; Calculator finishes. Fn + a slot replays once; Shift + Fn + a slot loops/toggles it. The loop chord waits for Fn/Shift release without stealing held modifiers.
- Recorded keyboard press/release timing, holds and physical modifiers, with live 0.5×–2× target speed in 0.25× steps through Fn + numpad −/+. The same controls use the last selected Recorder/Turbo context; Fn + R selects Turbo.
- Breathing red recording, green one-shot, cyan loop and amber selection/feedback on Calculator, Fn and the active slot. A loop releases generated keys between iterations with a minimum 5 ms gap; missed deadlines never cause bursts.
- Balanced capacity/30-second completion, physical-key takeover, GUI-lock checks, explicit stop, metadata-only read diagnostics and USB lifecycle cleanup. Slots are RAM-only; simple powered suspension can retain them, while USB reset/deconfiguration, disconnect or power loss clears them. F8 keeps recordings; F9 saves lighting only.
- Categorized English/French diagrams and guides explicitly covering Recorder, Turbo, profiles, each F5–F9 option and media controls.

### Removed / changed
- Remove default Fn + Up/Down profile cycling and Fn + Enter wave replay. Automatic startup/resume animation remains available through F5.
- Fn + Calculator now controls Recorder instead of the temporary shortcut guide. No additional menu or desktop service is required.
- Update the backed-up VIA installer with 33 current bindings plus explicit clearing of the three removed commands; base keys, VIA macros and unrelated Fn cells remain intact.

### Validation
- Actual C recorder/control/rendering/protocol tests cover timing, long delays, modifiers, ownership, speed, loop release/toggle, no catch-up, full buffers with held keys, slot compaction, sleep/USB reset behavior and read-only metadata. Eight Python tooling checks cover migration removals and refusal to benchmark an active Recorder as well as prior recovery cases.
- Native benchmark includes idle/loop Recorder scheduling. The manifest/audit distinguishes build, on-device and physical latency validation. Stack reservations and the shared scan/PWM timer are unchanged; the artifact validator requires at least 64 unassigned SRAM bytes after reserved stacks and all static data.

## 0.6.0 — Dynamic fallback and a clearer Fn layer

### Added
- Fn + either Windows key toggles Game Mode; both Windows logos turn red. Shift + Fn + Windows explicitly unlocks.
- Fn + Calculator now shows a temporary shortcut-lighting guide for 20 seconds. Press again, use Esc, or Shift + Fn + Calculator to close it. The normal Calculator key is retained.
- Without RGB data for five seconds: green Caps Lock, white active numpad with green Num Lock, very dim inactive numpad, and amber Scroll Lock. Fresh host colors and explicit Off/local/native choices keep priority.
- English/French visual shortcut maps and detailed guides covering Turbo selection, live cadence, Fn colors, dynamic lock states and recovery.

### Changed
- Restore the memorable Fn + Esc bootloader combination, with a two-second hold guard. A short press stops helpers/unlocks Windows; Fn + Shift + Esc remains accepted.
- Fix the Fn status backlight: LED 102 is Fn, while LED 103 is Right Ctrl. Mapping checks now verify the base-layer meaning as well as coordinates.

### Validation
- Retain the visible pure-red full-brightness wave, generic Turbo and live 5–100/s cadence from the 0.5.0 on-device validation build. The user confirmed wave/media lighting, target choice, live changes and stop on that build; the Fn placement report prompted this correction.
- Host rendering checks cover all 17 numpad keys, host takeover, lock-state colors, Windows LEDs and Fn/Right-Ctrl placement. Physical validation and USB timings are recorded in the manifest/audit, separately from physical key-input latency.

## 0.5.0 — Local on-device validation build · visible lighting and configurable Turbo

### Fixed
- Ignore unused global HSV/speed fields in Direct-mode requests. OpenRGB can send zeros there; those zeros previously hid the wave and four media fallback lights while streamed pixels still worked.
- Use linear QMK HSV conversion for host/custom/status colors instead of applying a second CIE dimming curve. Standalone QMK effects keep their usual conversion.
- Make the red wave a visible two-second sweep with a brighter crest and a 400 ms host handover.
- Capture releases for all Fn controls, including rate adjustment, when Fn is released before the key.

### Added
- Fn + T, then a basic keyboard key: repeat the chosen VIA base-layer assignment. Selection does not type, starts on release and expires after ten seconds. Esc and system/consumer/modifier/layer/macro actions remain outside the target set.
- Fn + numpad −/+ adjusts the target by 5 presses/s, from 5 to 100, before or during repetition. Fn + R retains the 25/50/100 presets. Fractional milliseconds are distributed without divisions or catch-up bursts in the scheduler.
- Fn RGB status: dim blue idle, cyan held, blinking amber selection, red Turbo, green forward hold, purple Game Mode. The repeated physical key is red; T and cadence controls are highlighted with Fn held.
- French shortcut guide and checked 33-binding upgrade map. Existing E/F/Space presets, emergency stop, VIA base keys and macros are retained.
- Actual custom-effect rendering regression tests, generic selection/release/timeout/ownership checks, intermediate-rate tests and read-only armed-selection diagnostics.

### Validation
- Full ARM build and native regression/tooling checks. Hardware validation scope is recorded in the manifest/audit; host timing is not physical key latency.
- Version 0.4.0 was flashed with programming/checksum verified and Aurora connectivity confirmed; its wave/media visual failures motivated these fixes.

## 0.4.0 — 2026-11-04 — RedBlade+

### Added

- Project identity: **RedBlade+ — OpenRGB Firmware** and an updated keyboard/RGB/red-blade logo.
- Fn media deck: Calculator toggles Game Mode; Mute plays/pauses; Volume −/+ select previous/next track. Shift adds Windows unlock, media Stop and lighting brightness controls.
- Windows-key lock, including simple GUI-modified QMK shortcuts, with a red Calculator indicator.
- Turbo E/F/Space with red target LEDs, one target at a time, selectable 25/50/100 target presses/second and no catch-up bursts.
- Forward-key hold (W on QWERTY / Z on AZERTY) with a green indicator. Physical target keys take over; Esc stops helpers, and Fn+Esc also unlocks Windows.
- Local white/red profiles, host profile, lighting toggle, global brightness and profile cycling.
- Optional startup wave, optional four-key white fallback and selectable white/dark idle fallback.
- Manual red-wave replay, RAM defaults and explicit Fn+F9 lighting-preference saving. Game helpers are never saved.
- A checked 30-binding Fn map and a backed-up, verified layer-1 installer with rollback attempts.
- Read-only controls diagnostics, a Windows native benchmark, read-only HID timing tools and a code audit.
- English landing page/changelog and a complete French README switch.

### Changed

- Bootloader entry now requires **Fn+Shift+Esc held for 2 seconds**. Fn+Esc alone is the immediate stop/unlock shortcut.
- Fn arrows now control brightness/profile navigation; the old standalone hue/saturation/speed bindings are replaced.
- Master brightness scales host colors and status indicators as well as local effects.
- Game Mode and game helpers clear on USB suspension/disconnection. Helpers never resume automatically.

### Verified / limitations

- Actual C protocol, controls, malformed-packet boundaries, helper ownership/release order, timer wrap, preferences and tooling recovery are tested.
- Firmware builds for the pinned Red Blade FS board. Native timing results are host-only; physical key latency remains unmeasured.
- This release has not yet been flashed and physically verified on the target keyboard. Version 0.1.0 hardware checks do not count as validation of the new features.

## 0.3.0 — 2026-11-04

- Added the red startup/resume wave, white idle fallback, four-media-key fallback and explicit USB-state handling.
- Added project artwork and native host tests. Build-tested; not flashed on the target keyboard at publication.

## 0.2.0 — 2026-11-04

- Added the Direct-mode RGB watchdog, startup sweep and read-only firmware diagnostics.
- Added timer-wrap, timeout and suspend/resume host tests. Build-tested; not flashed on the target keyboard at publication.

## 0.1.0 — 2026-11-04

- Initial SonixQMK + VIA + VialRGB integration for the 109-LED Red Blade FS.
- Added Windows setup, native OpenRGB/Aurora integration and physical Aurora mapping.
- Programming/checksum, VIA/VialRGB discovery, LED positions, typing and Aurora colors were checked on one keyboard. Hardware latency was not measured.
