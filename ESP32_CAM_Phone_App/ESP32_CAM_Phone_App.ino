#include <WiFi.h>
#include "esp_camera.h"
#include "board_config.h"

// Functions implemented in app_httpd.cpp
void startCameraServer();
void stopCameraServer();
void setupLedFlash();

static const char *AP_SSID = "ESP32-CAM";
static const char *AP_PASSWORD = "";
static const IPAddress AP_IP(192, 168, 4, 1);
static const IPAddress AP_GATEWAY(192, 168, 4, 1);
static const IPAddress AP_SUBNET(255, 255, 255, 0);

static bool cameraServerStarted = false;
static unsigned long lastStatusLogAt = 0;
static int lastStationCount = -1;

static void logStatus(const String &message) {
  Serial.printf("[ESP32-CAM-AP][%lu ms] %s\n", millis(), message.c_str());
}

static void initCamera() {
  camera_config_t config;
  config.ledc_channel = LEDC_CHANNEL_0;
  config.ledc_timer = LEDC_TIMER_0;
  config.pin_d0 = Y2_GPIO_NUM;
  config.pin_d1 = Y3_GPIO_NUM;
  config.pin_d2 = Y4_GPIO_NUM;
  config.pin_d3 = Y5_GPIO_NUM;
  config.pin_d4 = Y6_GPIO_NUM;
  config.pin_d5 = Y7_GPIO_NUM;
  config.pin_d6 = Y8_GPIO_NUM;
  config.pin_d7 = Y9_GPIO_NUM;
  config.pin_xclk = XCLK_GPIO_NUM;
  config.pin_pclk = PCLK_GPIO_NUM;
  config.pin_vsync = VSYNC_GPIO_NUM;
  config.pin_href = HREF_GPIO_NUM;
  config.pin_sccb_sda = SIOD_GPIO_NUM;
  config.pin_sccb_scl = SIOC_GPIO_NUM;
  config.pin_pwdn = PWDN_GPIO_NUM;
  config.pin_reset = RESET_GPIO_NUM;
  config.xclk_freq_hz = 20000000;
  config.pixel_format = PIXFORMAT_JPEG;

  if (psramFound()) {
    config.frame_size = FRAMESIZE_VGA;
    config.jpeg_quality = 12;
    config.fb_count = 2;
    config.grab_mode = CAMERA_GRAB_LATEST;
    config.fb_location = CAMERA_FB_IN_PSRAM;
  } else {
    config.frame_size = FRAMESIZE_QVGA;
    config.jpeg_quality = 14;
    config.fb_count = 1;
    config.grab_mode = CAMERA_GRAB_WHEN_EMPTY;
    config.fb_location = CAMERA_FB_IN_DRAM;
  }

  esp_err_t err = esp_camera_init(&config);
  if (err != ESP_OK) {
    Serial.printf("Camera init failed with error 0x%x\n", err);
    delay(3000);
    ESP.restart();
  }

  sensor_t *sensor = esp_camera_sensor_get();
  if (sensor != nullptr && sensor->pixformat == PIXFORMAT_JPEG) {
    sensor->set_framesize(sensor, FRAMESIZE_QVGA);
    sensor->set_quality(sensor, 12);
  }

#if defined(LED_GPIO_NUM)
  setupLedFlash();
#endif
  logStatus("Camera initialized");
}

static void startAccessPoint() {
  WiFi.mode(WIFI_AP);
  WiFi.setSleep(false);
  WiFi.softAPConfig(AP_IP, AP_GATEWAY, AP_SUBNET);

  bool started = false;
  if (strlen(AP_PASSWORD) >= 8) {
    started = WiFi.softAP(AP_SSID, AP_PASSWORD);
  } else {
    started = WiFi.softAP(AP_SSID);
  }

  if (!started) {
    logStatus("Failed to start Wi-Fi AP, restarting");
    delay(3000);
    ESP.restart();
  }

  Serial.println("========================================");
  Serial.printf("Wi-Fi SSID : %s\n", AP_SSID);
  Serial.printf("Password   : %s\n", strlen(AP_PASSWORD) >= 8 ? AP_PASSWORD : "<open network>");
  Serial.printf("Device IP  : %s\n", WiFi.softAPIP().toString().c_str());
  Serial.printf("Web page   : http://%s/\n", WiFi.softAPIP().toString().c_str());
  Serial.printf("Snapshot   : http://%s/capture\n", WiFi.softAPIP().toString().c_str());
  Serial.printf("Stream     : http://%s:81/stream\n", WiFi.softAPIP().toString().c_str());
  Serial.printf("Status     : http://%s/status\n", WiFi.softAPIP().toString().c_str());
  Serial.println("========================================");
}

static void startCameraSubsystem() {
  if (cameraServerStarted) {
    return;
  }
  initCamera();
  startCameraServer();
  cameraServerStarted = true;
  logStatus("Camera HTTP/MJPEG server started");
}

void setup() {
  Serial.begin(115200);
  Serial.setDebugOutput(true);
  delay(500);

  logStatus("Booting in fixed AP mode; BLE and phone-hotspot STA mode are disabled");
  startAccessPoint();
  startCameraSubsystem();
}

void loop() {
  const int stationCount = WiFi.softAPgetStationNum();
  if (stationCount != lastStationCount) {
    lastStationCount = stationCount;
    logStatus(String("Connected Wi-Fi clients: ") + stationCount);
  }

  if (millis() - lastStatusLogAt > 10000UL) {
    lastStatusLogAt = millis();
    logStatus(
      String("AP online, ip=") + WiFi.softAPIP().toString() +
      ", clients=" + stationCount +
      ", stream=http://192.168.4.1:81/stream"
    );
  }
  delay(500);
}
