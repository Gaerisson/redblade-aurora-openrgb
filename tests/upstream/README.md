# Pinned QMK test sources

The color implementation, LED tables, `action_code.h` and `modifiers.h` are unmodified copies from `quantum/` in SonixQMK commit `62973ee48a976c6f7cc6d4f7b198bd48a2fdfe60`.

`layer_actions.inc` contains the original license and unmodified `ACT_LAYER` through `ACT_LAYER_TAP_EXT` switch cases from `quantum/action.c` in that commit. Firmware preparation verifies both action headers and the extracted cases against the pinned source. The keyboard-lock test executes real QMK held LT/LM/MO/TT actions and checks cleanup, blocked TG/TT actions and preservation of default layers, using the simple-layer (`NO_ACTION_ONESHOT`) build variant. One-shot clearing has separate coverage in the same test. MinGW builds of this test require `-mno-ms-bitfields` to match QMK's two-byte ARM `action_t` ABI; a static assertion catches a mismatched host layout. Linux GCC already uses the expected layout.

`sn32f2xx.c` is the unmodified `drivers/led/sn32f2xx.c` from the same commit.
The interrupt-visibility regression test applies the production driver patch
and compiles its actual flush function with the real Full rendering code.
Firmware preparation verifies that this fixture matches the pinned Git source.

They retain their upstream GPL-2.0-or-later notices. The native benchmark compiles this actual HSV → RGB implementation with `USE_CIE1931_CURVE`, matching the firmware build. The small `tests/stubs` headers replace host-incompatible platform attributes only. These files are used by host tests/benchmarks, not as a second firmware implementation.
