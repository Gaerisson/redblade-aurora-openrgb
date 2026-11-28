# Keyboard lock Implementation Plan

> **For agentic workers:** Use superpowers:executing-plans for the firmware and coordinated delivery; isolated Studio/guide work may be delegated under the user's AGENTS instructions.

**Goal:** Fn keyboard lock with red/black feedback and recoverable unlocking.
**Architecture:** Flash host-driver proxy plus final RGB-copy override; one state byte and one pointer; reuse the boot timer for key-release/tapping drain.
**Tech Stack:** SonixQMK C, .NET/WebView2, JavaScript, generated SVG/PNG guides.
**Spec:** `docs/superpowers/specs/2026-11-28-keyboard-lock-design.md`.

## Global Constraints

- Fn+L red; Fn+Shift+L black; L blinks every 250 ms; Fn+L then release unlocks.
- Runtime-only; helpers/reports stopped; USB suspend/reset clears lock.
- Full/Studio 0.16.0; Core 0.12.1 retained; schema remains 1696 bytes.
- Raw HID and lock-key recovery preserved; no extra RGB frame/timer/interrupt.
- ARM SRAM remaining >=64 bytes.

## Review Focus

- Modifiers, media, advanced/deferred QMK actions and Turbo cannot leak input.
- Unlock while another key is held must not type it or leave it stuck.
- Aurora, RGB Off, zero master and native effects cannot hide lock feedback.
- VIA remapping must not remove physical recovery; custom bindings retained.
- Suspend/configuration lifecycle restores the real host driver exactly once.

## Tasks

- [x] Add failing production-hook/output tests, then implement lock/proxy/drain/LED priority and factory mapping.
- [x] Add Studio migration/guide tests and implement bilingual guidance and regenerated shortcut images.
- [x] Run relevant full suites, ARM resource guard and consolidated Sol review.
- [ ] Commit/push, final Studio build/CI, package and publish stable release with BIN and matching sources. Report physical installation separately.

Validated locally: 19 native C suites plus the patched Sonix flush observer, 15 Python tests and 28 JavaScript tests. Full uses 49,326 program bytes and retains 64 usable SRAM bytes; Core's published BIN is unchanged. Sol's held-layer/release-toggle finding was reproduced and fixed by clearing temporary layers at lock acquisition while preserving default layers. The targeted follow-up found no remaining significant issue. No target flash or physical acceptance has been performed.
