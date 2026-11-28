#pragma once
#include "report.h"
#define RAW_ENABLE
typedef struct {
    uint8_t (*keyboard_leds)(void);
    void (*send_keyboard)(report_keyboard_t *);
    void (*send_nkro)(report_nkro_t *);
    void (*send_mouse)(report_mouse_t *);
    void (*send_extra)(report_extra_t *);
    void (*send_raw_hid)(uint8_t *,uint8_t);
} host_driver_t;
void host_set_driver(host_driver_t *driver);
host_driver_t *host_get_driver(void);
void host_keyboard_send(report_keyboard_t *report);
void host_nkro_send(report_nkro_t *report);
void host_mouse_send(report_mouse_t *report);
void host_consumer_send(uint16_t usage);
void host_system_send(uint16_t usage);
