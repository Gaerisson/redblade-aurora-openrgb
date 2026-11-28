#pragma once
#include "quantum.h"
typedef struct { uint8_t report_id,buttons; int8_t x,y,v,h; } report_mouse_t;
typedef struct { uint8_t mods,keys[6]; } report_keyboard_t;
typedef struct { uint8_t mods,bits[32]; } report_nkro_t;
typedef struct { uint8_t report_id; uint16_t usage; } report_extra_t;
