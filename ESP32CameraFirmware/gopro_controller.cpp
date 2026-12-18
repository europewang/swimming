#include "gopro_controller.h"
#include <Preferences.h>

#if SWIM_GOPRO_BLE_ENABLED
#include <NimBLEDevice.h>

namespace {
constexpr char kServiceUuid[] = "0000FEA6-0000-1000-8000-00805F9B34FB";
constexpr char kCommandUuid[] = "b5f90072-aa8d-11e3-9046-0002a5d5c51b";
constexpr char kNotifyUuid[] = "b5f90073-aa8d-11e3-9046-0002a5d5c51b";
constexpr char kSsidUuid[] = "b5f90002-aa8d-11e3-9046-0002a5d5c51b";
constexpr uint8_t kSetShutter = 0x01;
constexpr uint8_t kSetWifi = 0x17;

NimBLEClient *client = nullptr;
NimBLERemoteCharacteristic *commandCharacteristic = nullptr;
NimBLERemoteCharacteristic *notifyCharacteristic = nullptr;
bool connected = false;
bool wifiEnabled = false;
bool sessionActive = false;
uint32_t lastScanAt = 0;
uint8_t batteryPercent = 255;
String model;
Preferences prefs;
String boundAddress;

void loadBinding() {
  prefs.begin("gopro", true);
  boundAddress = prefs.getString("addr", "");
  prefs.end();
}

bool addressMatches(const NimBLEAdvertisedDevice *device) {
  if (boundAddress.isEmpty()) return true;
  String found(device->getAddress().toString().c_str());
  return found.equalsIgnoreCase(boundAddress);
}

void onNotify(NimBLERemoteCharacteristic *, uint8_t *, size_t, bool) {}

bool writeCommand(uint8_t command, bool value) {
  if (!connected || commandCharacteristic == nullptr) return false;
  uint8_t packet[] = {0x03, command, 0x01, static_cast<uint8_t>(value)};
  return commandCharacteristic->writeValue(packet, sizeof(packet), true);
}

bool connectToAdvertisedCamera() {
  NimBLEScan *scan = NimBLEDevice::getScan();
  scan->setActiveScan(true);
  NimBLEScanResults results = scan->getResults(5000, false);
  for (int i = 0; i < results.getCount(); i++) {
    const NimBLEAdvertisedDevice *advertised = results.getDevice(i);
    if (!advertised->isAdvertisingService(NimBLEUUID(kServiceUuid)) || !addressMatches(advertised)) continue;
    if (client == nullptr) client = NimBLEDevice::createClient();
    if (!client->connect(advertised)) continue;
    NimBLERemoteService *service = client->getService(NimBLEUUID(kServiceUuid));
    if (service == nullptr) {
      client->disconnect();
      continue;
    }
    commandCharacteristic = service->getCharacteristic(NimBLEUUID(kCommandUuid));
    notifyCharacteristic = service->getCharacteristic(NimBLEUUID(kNotifyUuid));
    if (commandCharacteristic == nullptr || notifyCharacteristic == nullptr ||
        !notifyCharacteristic->subscribe(true, onNotify)) {
      client->disconnect();
      commandCharacteristic = nullptr;
      notifyCharacteristic = nullptr;
      continue;
    }
    NimBLERemoteCharacteristic *ssid = service->getCharacteristic(NimBLEUUID(kSsidUuid));
    if (ssid != nullptr) model = String(ssid->readValue().c_str());
    connected = true;
    return true;
  }
  return false;
}
}  // namespace

void goproBegin() {
  loadBinding();
  NimBLEDevice::init("swim-esp32");
  NimBLEDevice::setPower(ESP_PWR_LVL_P9);
}

void goproLoop() {
  if (!sessionActive) {
    if (client != nullptr && client->isConnected()) client->disconnect();
    connected = false;
    commandCharacteristic = nullptr;
    notifyCharacteristic = nullptr;
    return;
  }
  if (connected && client != nullptr && client->isConnected()) return;
  if (millis() - lastScanAt < 5000) return;
  lastScanAt = millis();
  connected = false;
  commandCharacteristic = nullptr;
  notifyCharacteristic = nullptr;
  connectToAdvertisedCamera();
}

void goproSetSessionActive(bool active) {
  sessionActive = active;
  if (!active && client != nullptr && client->isConnected()) client->disconnect();
}

bool goproConnected() { return connected; }
bool goproWifiEnabled() { return wifiEnabled; }
const char *goproModel() { return model.c_str(); }
uint8_t goproBatteryPercent() { return batteryPercent; }
bool goproSetWifi(bool enabled) {
  if (!writeCommand(kSetWifi, enabled)) return false;
  wifiEnabled = enabled;
  return true;
}
bool goproSetRecording(bool recording) { return writeCommand(kSetShutter, recording); }

bool goproAdminScan(String &json) {
  json = "[";
  NimBLEScan *scan = NimBLEDevice::getScan();
  scan->setActiveScan(true);
  NimBLEScanResults results = scan->getResults(4000, false);
  bool first = true;
  for (int i = 0; i < results.getCount() && i < 12; i++) {
    const NimBLEAdvertisedDevice *device = results.getDevice(i);
    if (!device->isAdvertisingService(NimBLEUUID(kServiceUuid))) continue;
    String address(device->getAddress().toString().c_str());
    String name = String(device->getName().c_str());
    name.replace("\\", "\\\\"); name.replace("\"", "\\\"");
    if (!first) json += ",";
    json += "{\"address\":\"" + address + "\",\"name\":\"" + name + "\",\"rssi\":" + String(device->getRSSI()) + "}";
    first = false;
  }
  json += "]";
  scan->clearResults();
  return true;
}

bool goproBindAddress(const String &address) {
  if (address.length() < 11 || address.length() > 20) return false;
  for (size_t i = 0; i < address.length(); ++i) {
    char c = address[i];
    if (!isxdigit(c) && c != ':') return false;
  }
  if (client != nullptr && client->isConnected()) client->disconnect();
  prefs.begin("gopro", false);
  bool ok = prefs.putString("addr", address) > 0;
  prefs.end();
  if (ok) boundAddress = address;
  return ok;
}

void goproUnbind() {
  if (client != nullptr && client->isConnected()) client->disconnect();
  prefs.begin("gopro", false); prefs.clear(); prefs.end();
  boundAddress = ""; connected = false; commandCharacteristic = nullptr; notifyCharacteristic = nullptr;
}

String goproBindingAddress() { return boundAddress; }

#else

void goproBegin() {}
void goproLoop() {}
void goproSetSessionActive(bool) {}
bool goproConnected() { return false; }
bool goproWifiEnabled() { return false; }
const char *goproModel() { return "disabled"; }
uint8_t goproBatteryPercent() { return 255; }
bool goproSetWifi(bool) { return false; }
bool goproSetRecording(bool) { return false; }
bool goproAdminScan(String &json) { json = "[]"; return false; }
bool goproBindAddress(const String &) { return false; }
void goproUnbind() {}
String goproBindingAddress() { return ""; }

#endif
