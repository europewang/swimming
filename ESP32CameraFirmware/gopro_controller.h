#pragma once
#include <stdint.h>
#include <Arduino.h>

// Keep this disabled until the GoPro BLE module has passed a bench build and
// the administrator binding flow is available. Enabling it changes radio use.
#ifndef SWIM_GOPRO_BLE_ENABLED
#define SWIM_GOPRO_BLE_ENABLED 0
#endif

void goproBegin();
void goproLoop();
void goproSetSessionActive(bool active);
bool goproConnected();
bool goproWifiEnabled();
const char *goproModel();
uint8_t goproBatteryPercent();
bool goproSetWifi(bool enabled);
bool goproSetRecording(bool recording);
bool goproAdminScan(String &json);
bool goproBindAddress(const String &address);
void goproUnbind();
String goproBindingAddress();
