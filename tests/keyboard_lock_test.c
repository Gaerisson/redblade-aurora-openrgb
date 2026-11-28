#include "qmk_fixture.h"
#include "host.h"
#include "store_flash_fixture.h"
#include <assert.h>
#include <stdio.h>
#include <string.h>
#define QMK_KEYBOARD_H "keymap_stub.h"
#include "../firmware/aurora_via/keymap.c"
layer_state_t layer_state;
#undef MOD_MASK_SHIFT
#undef MOD_MASK_GUI
#include "upstream/action_code.h"
_Static_assert(sizeof(action_t)==2,"QMK action ABI: MinGW tests need -mno-ms-bitfields");
#include "action_tapping.h"
static void layer_on(uint8_t n) { layer_state|=1UL<<n; }
static void layer_off(uint8_t n) { layer_state&=~(1UL<<n); }
static void layer_invert(uint8_t n) { layer_state^=1UL<<n; }
static void layer_move(uint8_t n) { layer_state=1UL<<n; }
extern void (*fixture_layer_clear)(void);
static void clear_layers(void) { layer_state=0; }
static void layer_and(layer_state_t bits) { layer_state&=bits; }
static void layer_or(layer_state_t bits) { layer_state|=bits; }
static void layer_xor(layer_state_t bits) { layer_state^=bits; }
static void layer_state_set(layer_state_t bits) { layer_state=bits; }
static layer_state_t default_layer_state;
static void default_layer_and(layer_state_t bits) { default_layer_state&=bits; }
static void default_layer_or(layer_state_t bits) { default_layer_state|=bits; }
static void default_layer_xor(layer_state_t bits) { default_layer_state^=bits; }
static void default_layer_set(layer_state_t bits) { default_layer_state=bits; }
static void register_mods(uint8_t m) { mods|=m;send_keyboard_report(); }
static void unregister_mods(uint8_t m) { mods&=~m;send_keyboard_report(); }
static void wait_ms(uint16_t delay) { now+=delay; }
#define ac_dprintf(...) ((void)0)
#define KC_CAPS_LOCK 0x39
#define TAP_HOLD_CAPS_DELAY 0
#define TAP_CODE_DELAY 0
// Compile the pinned QMK layer-action cases, including the real held LT path.
// The unrelated one-shot case uses QMK's simple-layer build variant here.
#define NO_ACTION_ONESHOT
static void resolved_layer_action(action_t action,bool down) {
    const struct { bool pressed; } event={down};const uint8_t tap_count=0;
    switch(action.kind.id) {
#include "upstream/layer_actions.inc"
        default: assert(false);
    }
}
#undef NO_ACTION_ONESHOT
void gpio_set_pin_output(uint32_t pin) { assert(pin==LED_FN_PIN); }
void rgb_matrix_set_suspend_state(bool suspend) { (void)suspend; }
static bool event(uint16_t code,uint8_t row,uint8_t col,bool down) {
    if(down)physical_matrix[row]|=1UL<<col;else physical_matrix[row]&=~(1UL<<col);
    keyrecord_t r={.event={.key={.row=row,.col=col},.pressed=down}};
    if (!pre_process_record_user(code,&r)) return false;
    const bool pass=process_record_user(code,&r);
    if(pass && code==QK_MOMENTARY+1)layer_state=layer_state_set_user(down?2:0);
    if(pass && code>=4 && code<=255) { if(down)register_code(code);else unregister_code(code);send_keyboard_report(); }
    return pass;
}
static void fn(bool down) { assert(event(QK_MOMENTARY+1,5,11,down)); }
static bool layer_event(uint16_t code,uint16_t action_code,uint8_t row,uint8_t col,bool down) {
    if(down)physical_matrix[row]|=1UL<<col;else physical_matrix[row]&=~(1UL<<col);
    keyrecord_t r={.event={.key={.row=row,.col=col},.pressed=down}};
    if(!pre_process_record_user(code,&r) || !process_record_user(code,&r))return false;
    resolved_layer_action((action_t){.code=action_code},down);return true;
}
static void tick(uint32_t ms) { now+=ms;usb_frame_number=(usb_frame_number+ms)&2047;housekeeping_task_user(); }
static void lock_press(void) { assert(!event(0x7e63,3,9,true)); }
static void lock_release(void) { assert(!event(0x7e63,3,9,false)); }
static void check_frame(uint8_t background) {
    const uint8_t pulse=((now/250)&1)?255:0;
    rgb_matrix_update_pwm_buffers();
    for(unsigned i=0;i<109;++i) {
        const rgb_t c=hardwareRGBcommitted[i];
        assert(c.r==(i==70?pulse:background) && c.g==0 && c.b==0);
    }
}
int main(void) {
    fixture_layer_clear=clear_layers;
    store_fixture_reset();now=100;usb_frame_number=1;enabled=true;value=255;
    keyboard_pre_init_user();keyboard_post_init_user();
    tick(2100);redblade_rgb_begin_frame();rgb_matrix_set_color_all(100,200,50);
    host_driver_t *original=host_get_driver();
    hsv_t hint;assert(redblade_controls_indicator(70,true,&hint));assert(hint.h==0 && hint.s==255 && hint.v==128);
    mods=1;weak_mods=2;fixture_oneshot_mods=4;fixture_oneshot_locked_mods=0x40;register_code(4);
    keyrecord_t helper={.event={.key={.row=2,.col=3},.pressed=true}};
    assert(!redblade_controls_process(RB_TURBO_E,&helper));assert(redblade_turbo_key());
    fn(true);
    // 0x7E63 is the next stable custom keycode, Fn+L in Full 0.16.
    lock_press();assert(redblade_keyboard_locked() && host_get_driver()!=original);
    assert(!redblade_turbo_key() && !redblade_auto_w() && !mods && !weak_mods && !key_down[4]);
    assert(!fixture_oneshot_mods && !fixture_oneshot_locked_mods);
    lock_release();fn(false);check_frame(64);tick(250);check_frame(64);
    // The final copy overrides host/native colors, without changing their raw source.
    for(unsigned frame=0;frame<10;++frame) {
        rgb_matrix_set_color_all(100,200,50);rgb_matrix_update_pwm_buffers();check_frame(64);
        assert(rendered[10].r==100 && rendered[10].g==200 && rendered[10].b==50);
    }
    const unsigned keyboard=delivered_keyboard_reports,nkro=delivered_nkro_reports,extra=delivered_extra_reports,mouse=mouse_reports;
    assert(!event(4,2,1,true));assert(!event(0x7001,1,2,true));
    // Deferred output is suppressed even if it bypasses process_record_user.
    fixture_oneshot_mods=8;fixture_oneshot_locked_mods=0x80;
    register_code(5);send_keyboard_report();report_nkro_t n={0};host_nkro_send(&n);
    host_consumer_send(0xa8);host_system_send(0x81);report_mouse_t m={.buttons=1};host_mouse_send(&m);
    assert(keyboard==delivered_keyboard_reports && nkro==delivered_nkro_reports && extra==delivered_extra_reports && mouse==mouse_reports);
    host_locks=(led_t){.caps_lock=true};assert(host_keyboard_led_state().caps_lock);
    const unsigned replies=responses;uint8_t packet[32]={0xfe,0x90,0};
    assert(via_command_kb(packet,32));assert(responses==replies+1); // Raw HID still responds.
    // Unlock retains suppression until every physical key is released.
    fn(true);lock_press();lock_release();fn(false);tick(1000);assert(redblade_keyboard_locked());
    assert(!event(4,2,1,false));assert(!event(0x7001,1,2,false));
    assert(keyboard==delivered_keyboard_reports && nkro==delivered_nkro_reports && extra==delivered_extra_reports && mouse==mouse_reports);
    tick(201);
    assert(!redblade_keyboard_locked() && host_get_driver()==original && !key_down[5]);
    assert(!fixture_oneshot_mods && !fixture_oneshot_locked_mods);
    assert(event(0x0f,3,9,true));assert(event(0x0f,3,9,false)); // No stale consumed L release.
    // Black mode and a fixed physical recovery chord after remapping Fn and L.
    fn(true);mods=2;lock_press();lock_release();fn(false);check_frame(0);tick(250);check_frame(0);
    assert(!event(0x04,5,11,true));assert(!event(0x7001,3,9,true));
    assert(!event(0x7001,3,9,false));assert(!event(0x04,5,11,false));tick(201);
    assert(!redblade_keyboard_locked() && host_get_driver()==original);
    // Visibility is independent of ordinary RGB Off/global brightness. Suspend wins.
    fn(true);lock_press();lock_release();fn(false);enabled=false;value=0;
    redblade_rgb_runtime(RB_PROFILE_OFF,0,7);tick(250);check_frame(64);
    suspend_power_down_user();assert(!redblade_keyboard_locked() && host_get_driver()==original);
    for(unsigned i=0;i<109;++i)assert(!hardwareRGBcommitted[i].r && !hardwareRGBcommitted[i].g && !hardwareRGBcommitted[i].b);
    tick(1);assert(!redblade_keyboard_locked());
    // Lock acquisition clears temporary LT/LM/MO/TT layers, preserving the
    // configured default. Their blocked releases cannot leave a stale layer.
    default_layer_state=1UL<<3;
    const uint16_t codes[]={0x412c,0x5021,QK_MOMENTARY+2,0x52c1};
    const uint16_t actions[]={ACTION_LAYER_TAP_KEY(1,0x2c),ACTION_LAYER_MODS(1,1),ACTION_LAYER_ON_OFF(2),ACTION_LAYER_TAP_TOGGLE(1)};
    for(unsigned i=0;i<4;++i) {
        const uint8_t row=i==2?1:5,col=i==2?7:11,layer=i==2?2:1;
        assert(layer_event(codes[i],actions[i],row,col,true));tick(201);
        if(i==2)assert(layer_event(QK_MOMENTARY+1,ACTION_LAYER_ON_OFF(1),5,11,true));
        assert(layer_state & (1UL<<layer));lock_press();
        assert(layer_state==0 && default_layer_state==(1UL<<3));lock_release();
        layer_event(codes[i],actions[i],row,col,false);
        assert(!(layer_state & (1UL<<layer)));
        if(i!=2)assert(!layer_event(codes[i],actions[i],5,11,true));
        lock_press();lock_release();
        if(i==2)layer_event(QK_MOMENTARY+1,ACTION_LAYER_ON_OFF(1),5,11,false);
        else layer_event(codes[i],actions[i],5,11,false);
        tick(201);assert(!redblade_keyboard_locked() && layer_state==0 && host_get_driver()==original);
    }
    // A blocked press must not run a release-triggered layer toggle.
    fn(true);lock_press();lock_release();fn(false);
    const uint16_t toggles[]={0x5262,0x52c2};
    const uint16_t toggle_actions[]={ACTION_LAYER_TOGGLE(2),ACTION_LAYER_TAP_TOGGLE(2)};
    for(unsigned i=0;i<2;++i) {
        layer_event(toggles[i],toggle_actions[i],1,7,true);
        layer_event(toggles[i],toggle_actions[i],1,7,false);
        assert(layer_state==0);
    }
    fn(true);lock_press();lock_release();fn(false);tick(201);
    assert(!redblade_keyboard_locked() && layer_state==0);
    assert(default_layer_state==(1UL<<3));
    puts("PASS: input proxy, Raw HID/LED passthrough, red/black blink, RGB priority, physical recovery, held-key drain, LT/LM/MO/TT cleanup, blocked TG/TT, default-layer preservation and suspend reset");
}
