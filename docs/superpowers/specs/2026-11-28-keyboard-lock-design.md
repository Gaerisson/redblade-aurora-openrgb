# Full keyboard lock

Add Fn+L to disable all keyboard-generated host input with a red background.
Fn+Shift+L selects a black background. L blinks red in both cases. Fn+L unlocks;
release all keys before input resumes. Suspend/reset clears this runtime state.
This is a cleaning/input lock, not a security boundary or a persisted setting.

Chosen implementation: a flash-resident host-driver proxy suppresses keyboard,
NKRO, mouse and consumer/system reports while forwarding Raw HID and host LED
reads. It covers deferred QMK actions as well as the existing controls hook.
Stop generated helpers, clear held reports and temporary layer state before swapping drivers. Preserve default layers and EEPROM; block release-triggered layer toggles during lock. On exit,
keep reports suppressed until physical keys are released and the ordinary
tapping term has elapsed, clear internal reports, then restore the real driver.
Use one state byte and one pointer; reuse the inactive boot timer for exit wait.

Lock LED colors override the final output copy in Full, including Aurora/native
effects and RGB Off. USB suspend still wins. Use a 64/255 red background or black;
L flashes 255/0 every 250 ms. No additional RGB buffer, interrupt or scan clock
change. The physical Fn+L recovery chord must remain usable even after VIA
remapping. Default Fn-layer L maps to RB_KEYBOARD_LOCK (0x7E63).

Alternatives considered: filtering only process_record_user misses some deferred
outputs; removing the whole host driver also drops Raw HID. The proxy retains
configuration/RGB compatibility while making the input boundary explicit.

Full/Studio 0.16.0, Core 0.12.1 retained. Preserve the 1696-byte profile schema.
Guide EN/FR, factory mapping/migration, shortcut images and source bundles must
include the new command. Keep at least 64 usable SRAM bytes after ARM linking.
