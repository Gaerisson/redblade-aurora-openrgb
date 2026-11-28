/* Copyright 2024 Dimitris Mantzouranis <d3xter93@gmail.com>
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 2 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <http://www.gnu.org/licenses/>.
 */

#include QMK_KEYBOARD_H
#include "redblade_rgb.h"
#include "redblade_controls.h"
#include "redblade_recorder.h"
#include "redblade_store.h"
#include "usb_device_state.h"
#include "color.h"
#include "redblade_usb_watchdog.h"

static bool rgb_ready;
static redblade_usb_watchdog_t usb_lighting;

static void usb_lighting_set(bool active) {
    if (active == usb_lighting.active) return;
    usb_lighting.active = active;
    if (active) redblade_rgb_wake();
    else {
        redblade_controls_suspend();
        redblade_rgb_suspend();
        gpio_write_pin_high(LED_FN_PIN);
    }
    rgb_matrix_set_suspend_state(!active);
    if (!active) redblade_usb_blank();
}


const uint16_t PROGMEM keymaps[][MATRIX_ROWS][MATRIX_COLS] = {
    /*
     * ┌───┐   ┌───┬───┬───┬───┐ ┌───┬───┬───┬───┐ ┌───┬───┬───┬───┐ ┌───┬───┬───┐ ┌───┬───┬───┬───┐
     * │Esc│   │F1 │F2 │F3 │F4 │ │F5 │F6 │F7 │F8 │ │F9 │F10│F11│F12│ │PSc│Scr│Pse│ │Clc│VMT│VDN│VUP│
     * └───┘   └───┴───┴───┴───┘ └───┴───┴───┴───┘ └───┴───┴───┴───┘ └───┴───┴───┘ └───┴───┴───┴───┘
     * ┌───┬───┬───┬───┬───┬───┬───┬───┬───┬───┬───┬───┬───┬───────┐ ┌───┬───┬───┐ ┌───┬───┬───┬───┐
     * │ ` │ 1 │ 2 │ 3 │ 4 │ 5 │ 6 │ 7 │ 8 │ 9 │ 0 │ - │ = │ Backsp│ │Ins│Hom│PgU│ │Num│ / │ * │ - │
     * ├───┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─────┤ ├───┼───┼───┤ ├───┼───┼───┼───┤
     * │ Tab │ Q │ W │ E │ R │ T │ Y │ U │ I │ O │ P │ [ │ ] │     │ │Del│End│PgD│ │ 7 │ 8 │ 9 │   │
     * ├─────┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┬──┴┐ Ent│ └───┴───┴───┘ ├───┼───┼───┤ + │
     * │ Caps │ A │ S │ D │ F │ G │ H │ J │ K │ L │ ; │ ' │ # │    │               │ 4 │ 5 │ 6 │   │
     * ├────┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴─┬─┴───┴────┤     ┌───┐     ├───┼───┼───┼───┤
     * │Shft│ \ │ Z │ X │ C │ V │ B │ N │ M │ , │ . │ / │    Shift │     │ ↑ │     │ 1 │ 2 │ 3 │   │
     * ├────┼───┴┬──┴─┬─┴───┴───┴───┴───┴───┴──┬┴───┼───┴┬────┬────┤ ┌───┼───┼───┐ ├───┴───┼───┤Ent│
     * │Ctrl│GUI │Alt │                        │ Alt│ GUI│Menu│Ctrl│ │ ← │ ↓ │ → │ │   0   │ . │   │
     * └────┴────┴────┴────────────────────────┴────┴────┴────┴────┘ └───┴───┴───┘ └───────┴───┴───┘
     */
    [0] = LAYOUT_fullsize_extended_iso(
        KC_ESC,           KC_F1,   KC_F2,   KC_F3,   KC_F4,   KC_F5,   KC_F6,   KC_F7,   KC_F8,   KC_F9,   KC_F10,  KC_F11,  KC_F12,     KC_PSCR, KC_SCRL, KC_PAUS,    KC_CALC, KC_MUTE, KC_VOLD, KC_VOLU,

        KC_GRV,  KC_1,    KC_2,    KC_3,    KC_4,    KC_5,    KC_6,    KC_7,    KC_8,    KC_9,    KC_0,    KC_MINS, KC_EQL,  KC_BSPC,    KC_INS,  KC_HOME, KC_PGUP,    KC_NUM,  KC_PSLS, KC_PAST, KC_PMNS,
        KC_TAB,  KC_Q,    KC_W,    KC_E,    KC_R,    KC_T,    KC_Y,    KC_U,    KC_I,    KC_O,    KC_P,    KC_LBRC, KC_RBRC,             KC_DEL,  KC_END,  KC_PGDN,    KC_P7,   KC_P8,   KC_P9,   KC_PPLS,
        KC_CAPS, KC_A,    KC_S,    KC_D,    KC_F,    KC_G,    KC_H,    KC_J,    KC_K,    KC_L,    KC_SCLN, KC_QUOT, KC_NUHS, KC_ENT,                                   KC_P4,   KC_P5,   KC_P6,
        KC_LSFT, KC_NUBS, KC_Z,    KC_X,    KC_C,    KC_V,    KC_B,    KC_N,    KC_M,    KC_COMM, KC_DOT,  KC_SLSH,          KC_RSFT,             KC_UP,               KC_P1,   KC_P2,   KC_P3,   KC_PENT,
        KC_LCTL, KC_LGUI, KC_LALT,                            KC_SPC,                             KC_RALT, KC_RGUI, MO(1) ,  KC_RCTL,    KC_LEFT, KC_DOWN, KC_RGHT,    KC_P0,            KC_PDOT
    ),

    [1] = LAYOUT_fullsize_extended_iso(
    RB_BOOT,          RB_HOST, RB_WHITE,RB_RED,  RB_DARK, RB_ANIMATION,RB_MEDIA_FALLBACK,RB_IDLE_FALLBACK,RB_DEFAULTS,RB_SAVE, _______, _______, _______,    _______, _______, KC_MSTP,    RB_REC_ARM, RB_PLAY, RB_PREV, RB_NEXT,

        _______, RB_REC_1,RB_REC_2,RB_REC_3,_______, _______, _______, _______, _______, _______, _______, _______, _______, RB_LIGHT_TOGGLE, _______, _______, RB_BRIGHTER, _______, _______, _______, RB_TURBO_SLOWER,
        _______, _______, RB_AUTO_W,RB_TURBO_E,RB_TURBO_RATE,RB_TURBO_SELECT,_______,_______,RB_ANTI_AFK,_______,_______,_______,_______,             _______, _______, RB_DIMMER,  _______, _______, _______, RB_TURBO_FASTER,
        RB_CAPS_WORD, _______, _______, _______, RB_TURBO_F,_______,_______,_______,_______,RB_KEYBOARD_LOCK,_______,_______,_______, _______,                                       _______, _______, _______,
        _______, _______, _______, _______, _______, _______, _______, _______, _______, _______, _______, _______,          _______,             _______,             _______, _______, _______, _______,
        _______, RB_GAME, _______,                            RB_TURBO_SPACE,                    _______, RB_GAME, _______, _______,    RB_DIMMER,_______,RB_BRIGHTER, _______, _______
    ),
};

void keyboard_pre_init_user(void) {
    gpio_set_pin_output(LED_FN_PIN);
    gpio_write_pin_high(LED_FN_PIN);
}

void keyboard_post_init_user(void) {
    redblade_store_init();
    redblade_controls_init();
    const bool active = usb_device_state_get_configure_state() == USB_DEVICE_STATE_CONFIGURED;
    redblade_usb_watchdog_init(&usb_lighting, active, timer_read32());
    redblade_rgb_init(active);
    rgb_ready = true;
    rgb_matrix_set_suspend_state(!active);
    if (!active) redblade_usb_blank();
}

void notify_usb_device_state_change_user(struct usb_device_state state) {
    if (!rgb_ready) return;
    const bool configured = state.configure_state == USB_DEVICE_STATE_CONFIGURED;
    const bool active = redblade_usb_watchdog_poll(&usb_lighting, configured, timer_read32());
    usb_lighting_set(active);
    if (!configured && state.configure_state != USB_DEVICE_STATE_SUSPEND) redblade_recorder_init();
}

void suspend_power_down_user(void) {
    usb_lighting_set(false);
    gpio_write_pin_high(LED_FN_PIN);
}

bool process_record_user(uint16_t keycode, keyrecord_t *record) {
    // A powered keyboard may still be scanned after the host stops SOFs.
    // Keep normal QMK key releases working, but do not re-arm local helpers
    // or light the dedicated Windows indicator while the bus is inactive.
    if (!usb_lighting.active) return true;
    return redblade_controls_process(keycode, record);
}

bool pre_process_record_user(uint16_t keycode,keyrecord_t *record) {
    return !usb_lighting.active || redblade_controls_pre_process(keycode,record);
}

void housekeeping_task_user(void) {
    const bool configured = usb_device_state_get_configure_state() == USB_DEVICE_STATE_CONFIGURED;
    usb_lighting_set(redblade_usb_watchdog_poll(&usb_lighting, configured, timer_read32()));
    if (usb_lighting.active) redblade_controls_task(layer_state_is(1));
    redblade_store_task();
}

bool rgb_matrix_indicators_advanced_user(uint8_t led_min, uint8_t led_max) {
    redblade_controls_render(led_min, led_max, layer_state_is(1));
    return true;
}

void suspend_wakeup_init_user(void) {
    // SOF progress, not a key press or a host LED notification, re-enables RGB.
    const bool configured = usb_device_state_get_configure_state() == USB_DEVICE_STATE_CONFIGURED;
    usb_lighting_set(redblade_usb_watchdog_poll(&usb_lighting, configured, timer_read32()));
}

layer_state_t layer_state_set_user(layer_state_t state) {
    // Fn has RGB hints; the separate Windows indicator belongs to Game Mode.
    return state;
}
