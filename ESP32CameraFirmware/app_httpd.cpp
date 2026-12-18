// Copyright 2015-2016 Espressif Systems (Shanghai) PTE LTD
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

#include "Arduino.h"
#include "esp_http_server.h"
#include <WiFi.h>
#include <atomic>
#include "esp_timer.h"
#include "esp_camera.h"
#include "esp32-hal-ledc.h"
#include "sdkconfig.h"
#include "board_config.h"

#if defined(ARDUINO_ARCH_ESP32) && defined(CONFIG_ARDUHAL_ESP_LOG)
#include "esp32-hal-log.h"
#endif

// LED FLASH setup
#if defined(LED_GPIO_NUM)
#define CONFIG_LED_MAX_INTENSITY 255

int led_duty = 0;
bool isStreaming = false;

#endif

typedef struct {
  httpd_req_t *req;
  size_t len;
} jpg_chunking_t;

#define PART_BOUNDARY "123456789000000000000987654321"
static const char *_STREAM_CONTENT_TYPE = "multipart/x-mixed-replace;boundary=" PART_BOUNDARY;
static const char *_STREAM_BOUNDARY = "\r\n--" PART_BOUNDARY "\r\n";
static const char *_STREAM_PART = "Content-Type: image/jpeg\r\nContent-Length: %u\r\nX-Timestamp: %d.%06d\r\n\r\n";

httpd_handle_t stream_httpd = NULL;
httpd_handle_t camera_httpd = NULL;

static int lastMotionFound = 0;
static float lastMotionCenterX = 0.0f;
static float lastMotionCenterY = 0.0f;
static float lastMotionDx = 0.0f;
static float lastMotionDy = 0.0f;
static float lastMotionDxNorm = 0.0f;
static float lastMotionDyNorm = 0.0f;
static float lastMotionScale = 1.0f;
static float lastMotionForward = 0.0f;
static float lastMotionBoxWidth = 0.0f;
static float lastMotionBoxHeight = 0.0f;
static uint32_t lastMotionAtMs = 0;

#if defined(LED_GPIO_NUM)
void enable_led(bool en) {  // Turn LED On or Off
  int duty = en ? led_duty : 0;
  if (en && isStreaming && (led_duty > CONFIG_LED_MAX_INTENSITY)) {
    duty = CONFIG_LED_MAX_INTENSITY;
  }
  ledcWrite(LED_GPIO_NUM, duty);
  //ledc_set_duty(CONFIG_LED_LEDC_SPEED_MODE, CONFIG_LED_LEDC_CHANNEL, duty);
  //ledc_update_duty(CONFIG_LED_LEDC_SPEED_MODE, CONFIG_LED_LEDC_CHANNEL);
  log_i("Set LED intensity to %d", duty);
}
#endif

#include "identity.h"
#include "gopro_controller.h"
static esp_err_t capture_handler(httpd_req_t *req) {
  if(!cameraAllowed(req,false))return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"busy");
  camera_fb_t *fb = NULL;

#if defined(LED_GPIO_NUM)
  const bool flash = led_duty > 0 && !isStreaming;
  if (flash) {
    enable_led(true);
    vTaskDelay(pdMS_TO_TICKS(150));
  }
#endif
  fb = esp_camera_fb_get();
#if defined(LED_GPIO_NUM)
  if (flash) enable_led(false);
#endif
  if (fb && !cameraAllowed(req,false)) {
    esp_camera_fb_return(fb);
    return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"busy");
  }
  if (!fb) {
    log_e("Camera capture failed");
    httpd_resp_send_500(req);
    return ESP_FAIL;
  }

  httpd_resp_set_type(req, "image/jpeg");
  httpd_resp_set_hdr(req, "Content-Disposition", "inline; filename=capture.jpg");
  httpd_resp_set_hdr(req, "Access-Control-Allow-Origin", "*");

  char ts[32];
  snprintf(ts, 32, "%" PRIu32 ".%06" PRIu32, (uint32_t)fb->timestamp.tv_sec, (uint32_t)fb->timestamp.tv_usec);
  httpd_resp_set_hdr(req, "X-Timestamp", (const char *)ts);

  esp_err_t res = httpd_resp_send(req, (const char *)fb->buf, fb->len);
  esp_camera_fb_return(fb);
  return res;
}

static std::atomic<bool> streamActive(false);
static bool previewRoute = true;
#include "venue_link.h"

static esp_err_t stream_handler(httpd_req_t *req) {
  camera_fb_t *fb = NULL;
  char key[33]={};
  const bool preview = req->user_ctx == &previewRoute;
  uint32_t ip=peerIP(req);
  if(httpd_req_get_hdr_value_str(req,"X-Swim-Key",key,sizeof(key))!=ESP_OK ||
     strlen(key)!=32 || strspn(key,"0123456789abcdef")!=32 || !streamAllowed(key,ip,preview))
    return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"busy");
  struct timeval _timestamp;
  esp_err_t res = ESP_OK;
  char part_buf[128];

  res = httpd_resp_set_type(req, _STREAM_CONTENT_TYPE);
  if (res != ESP_OK) {
    return res;
  }

  httpd_resp_set_hdr(req, "Access-Control-Allow-Origin", "*");
  httpd_resp_set_hdr(req, "Cache-Control", "no-store");

#if defined(LED_GPIO_NUM)
  isStreaming = true;
  enable_led(true);
#endif

  streamActive.store(!preview);
  while (streamAllowed(key,ip,preview)) {
    fb = esp_camera_fb_get();
    if (!fb) {
      log_e("Camera capture failed");
      res = ESP_FAIL;
    } else {
      if (!streamAllowed(key,ip,preview)) {
        esp_camera_fb_return(fb);
        break;
      }
      _timestamp.tv_sec = fb->timestamp.tv_sec;
      _timestamp.tv_usec = fb->timestamp.tv_usec;
    }
    if (res == ESP_OK) {
      const size_t jpgLen = fb->len;
      res = httpd_resp_send_chunk(req, _STREAM_BOUNDARY, strlen(_STREAM_BOUNDARY));
      if (res == ESP_OK) {
        size_t hlen = snprintf((char *)part_buf, 128, _STREAM_PART, jpgLen, _timestamp.tv_sec, _timestamp.tv_usec);
        res = httpd_resp_send_chunk(req, (const char *)part_buf, hlen);
      }
      if (res == ESP_OK) {
        res = httpd_resp_send_chunk(req, (const char *)fb->buf, jpgLen);
      }
    }
    if (fb) {
      esp_camera_fb_return(fb);
      fb = NULL;
    }
    if (res != ESP_OK) {
      log_e("Send frame failed");
      break;
    }
  }

#if defined(LED_GPIO_NUM)
  isStreaming = false;
  enable_led(false);
#endif
  streamActive.store(false);
  // Close an interrupted multipart response and release the HTTP worker.
  return ESP_FAIL;
}

static esp_err_t parse_get(httpd_req_t *req, char **obuf) {
  char *buf = NULL;
  size_t buf_len = 0;

  buf_len = httpd_req_get_url_query_len(req) + 1;
  if (buf_len > 1) {
    buf = (char *)malloc(buf_len);
    if (!buf) {
      httpd_resp_send_500(req);
      return ESP_FAIL;
    }
    if (httpd_req_get_url_query_str(req, buf, buf_len) == ESP_OK) {
      *obuf = buf;
      return ESP_OK;
    }
    free(buf);
  }
  httpd_resp_send_404(req);
  return ESP_FAIL;
}

static esp_err_t cmd_handler(httpd_req_t *req) {
  if(!cameraAllowed(req,true))return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"busy");
  char *buf = NULL;
  char variable[32];
  char value[32];

  if (parse_get(req, &buf) != ESP_OK) {
    return ESP_FAIL;
  }
  if (httpd_query_key_value(buf, "var", variable, sizeof(variable)) != ESP_OK || httpd_query_key_value(buf, "val", value, sizeof(value)) != ESP_OK) {
    free(buf);
    httpd_resp_send_404(req);
    return ESP_FAIL;
  }
  free(buf);

  int val = atoi(value);
  log_i("%s = %d", variable, val);
  sensor_t *s = esp_camera_sensor_get();
  int res = 0;

  if (!strcmp(variable, "framesize")) {
    if (s->pixformat == PIXFORMAT_JPEG) {
      res = s->set_framesize(s, (framesize_t)val);
    }
  } else if (!strcmp(variable, "quality")) {
    res = s->set_quality(s, val);
  } else if (!strcmp(variable, "hmirror")) {
    res = s->set_hmirror(s, val);
  } else if (!strcmp(variable, "vflip")) {
    res = s->set_vflip(s, val);
  }
#if defined(LED_GPIO_NUM)
  else if (!strcmp(variable, "led_intensity")) {
    led_duty = val;
    if (isStreaming) {
      enable_led(true);
    }
  }
#endif
  else {
    log_i("Unknown command: %s", variable);
    res = -1;
  }

  if (res < 0) {
    return httpd_resp_send_500(req);
  }

  httpd_resp_set_hdr(req, "Access-Control-Allow-Origin", "*");
  return httpd_resp_send(req, NULL, 0);
}

static bool query_float_value(const char *buf, const char *key, float *out) {
  char value[32];
  if (httpd_query_key_value(buf, key, value, sizeof(value)) != ESP_OK) {
    return false;
  }
  *out = atof(value);
  return true;
}

static esp_err_t motion_handler(httpd_req_t *req) {
  if(!cameraAllowed(req,true))return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"busy");
  char *buf = NULL;
  char foundValue[8];

  if (parse_get(req, &buf) != ESP_OK) {
    return ESP_FAIL;
  }

  if (httpd_query_key_value(buf, "found", foundValue, sizeof(foundValue)) != ESP_OK) {
    free(buf);
    httpd_resp_send_404(req);
    return ESP_FAIL;
  }

  lastMotionFound = atoi(foundValue);
  if (lastMotionFound) {
    query_float_value(buf, "cx", &lastMotionCenterX);
    query_float_value(buf, "cy", &lastMotionCenterY);
    query_float_value(buf, "dx", &lastMotionDx);
    query_float_value(buf, "dy", &lastMotionDy);
    query_float_value(buf, "dxn", &lastMotionDxNorm);
    query_float_value(buf, "dyn", &lastMotionDyNorm);
    query_float_value(buf, "scale", &lastMotionScale);
    query_float_value(buf, "forward", &lastMotionForward);
    query_float_value(buf, "bw", &lastMotionBoxWidth);
    query_float_value(buf, "bh", &lastMotionBoxHeight);
  }
  free(buf);

  lastMotionAtMs = millis();
  Serial.printf(
    "[MOTION] found=%d cx=%.1f cy=%.1f dx=%.1f dy=%.1f dxn=%.4f dyn=%.4f scale=%.4f forward=%.4f box=%.1fx%.1f\n",
    lastMotionFound,
    lastMotionCenterX,
    lastMotionCenterY,
    lastMotionDx,
    lastMotionDy,
    lastMotionDxNorm,
    lastMotionDyNorm,
    lastMotionScale,
    lastMotionForward,
    lastMotionBoxWidth,
    lastMotionBoxHeight
  );

  static char json_response[256];
  snprintf(
    json_response,
    sizeof(json_response),
    "{\"ok\":true,\"found\":%d,\"dx\":%.4f,\"dy\":%.4f,\"scale\":%.4f,\"forward\":%.4f,\"age_ms\":0}",
    lastMotionFound,
    lastMotionDx,
    lastMotionDy,
    lastMotionScale,
    lastMotionForward
  );
  httpd_resp_set_type(req, "application/json");
  httpd_resp_set_hdr(req, "Access-Control-Allow-Origin", "*");
  return httpd_resp_send(req, json_response, strlen(json_response));
}

static esp_err_t status_handler(httpd_req_t *req) {
  static char json_response[512];

  sensor_t *s = esp_camera_sensor_get();
  char *p = json_response;
  char *end = json_response + sizeof(json_response);
  *p++ = '{';
  p += snprintf(
    p,
    end - p,
    "\"ok\":true,\"framesize\":%u,\"quality\":%u,\"hmirror\":%u,\"vflip\":%u,\"stream_port\":81,"
    "\"motion\":{\"found\":%d,\"dx\":%.4f,\"dy\":%.4f,\"scale\":%.4f,\"forward\":%.4f,\"age_ms\":%lu}",
    s->status.framesize,
    s->status.quality,
    s->status.hmirror,
    s->status.vflip,
    lastMotionFound,
    lastMotionDx,
    lastMotionDy,
    lastMotionScale,
    lastMotionForward,
    (unsigned long)(millis() - lastMotionAtMs)
  );
  *p++ = '}';
  *p++ = 0;
  httpd_resp_set_type(req, "application/json");
  httpd_resp_set_hdr(req, "Access-Control-Allow-Origin", "*");
  return httpd_resp_send(req, json_response, strlen(json_response));
}

static esp_err_t gopro_status_handler(httpd_req_t *req) {
  if (!cameraAllowed(req, true)) {
    return httpd_resp_send_err(req, HTTPD_403_FORBIDDEN, "active session required");
  }
  static char json_response[256];
  const uint8_t battery = goproBatteryPercent();
  snprintf(json_response, sizeof(json_response),
           "{\"ok\":true,\"enabled\":%s,\"connected\":%s,\"wifi_enabled\":%s,\"battery_percent\":%s,\"bound\":%s,\"model\":\"%s\"}",
           SWIM_GOPRO_BLE_ENABLED ? "true" : "false",
           goproConnected() ? "true" : "false",
           goproWifiEnabled() ? "true" : "false",
           battery <= 100 ? String(battery).c_str() : "null",
           goproBindingAddress().length() ? "true" : "false",
           goproModel());
  httpd_resp_set_type(req, "application/json");
  return httpd_resp_send(req, json_response, strlen(json_response));
}

static String gopro_admin_body(httpd_req_t *req) {
  if (req->content_len < 1 || req->content_len > 96) return "";
  String body; body.reserve(req->content_len);
  char buf[97]; int read = 0;
  while (read < req->content_len) {
    int n = httpd_req_recv(req, buf, min(96, int(req->content_len - read)));
    if (n <= 0) return "";
    buf[n] = 0; body += buf; read += n;
  }
  return body;
}

static esp_err_t gopro_admin_scan_handler(httpd_req_t *req) {
  if (!cameraAllowed(req, false)) return httpd_resp_send_err(req, HTTPD_403_FORBIDDEN, "device busy");
  String json;
  if (!goproAdminScan(json)) return httpd_resp_send_err(req, HTTPD_500_INTERNAL_SERVER_ERROR, "GoPro BLE disabled");
  httpd_resp_set_type(req, "application/json");
  return httpd_resp_sendstr(req, json.c_str());
}

static esp_err_t gopro_admin_bind_handler(httpd_req_t *req) {
  if (!cameraAllowed(req, false)) return httpd_resp_send_err(req, HTTPD_403_FORBIDDEN, "device busy");
  String address = gopro_admin_body(req); address.trim();
  if (!goproBindAddress(address)) return httpd_resp_send_err(req, HTTPD_400_BAD_REQUEST, "invalid camera address");
  return httpd_resp_sendstr(req, "OK");
}

static esp_err_t gopro_admin_unbind_handler(httpd_req_t *req) {
  if (!cameraAllowed(req, false)) return httpd_resp_send_err(req, HTTPD_403_FORBIDDEN, "device busy");
  goproUnbind();
  return httpd_resp_sendstr(req, "OK");
}

void startCameraServer() {
  httpd_config_t config = HTTPD_DEFAULT_CONFIG();
  config.max_uri_handlers = 16; // 12 control routes, including GoPro management.
  config.stack_size = 14336;
  httpd_uri_t info_uri = {};
  info_uri.uri="/identity"; info_uri.method=HTTP_GET; info_uri.handler=identityInfo;
  httpd_uri_t proof_uri = {};
  proof_uri.uri="/proof"; proof_uri.method=HTTP_POST; proof_uri.handler=authProof;
  httpd_uri_t telemetry_uri = {};
  telemetry_uri.uri = "/telemetry";
  telemetry_uri.method = HTTP_GET;
  telemetry_uri.handler = telemetry_handler;

  httpd_uri_t status_uri = {
    .uri = "/status",
    .method = HTTP_GET,
    .handler = status_handler,
    .user_ctx = NULL
#ifdef CONFIG_HTTPD_WS_SUPPORT
    ,
    .is_websocket = true,
    .handle_ws_control_frames = false,
    .supported_subprotocol = NULL
#endif
  };

  httpd_uri_t gopro_status_uri = {};
  gopro_status_uri.uri = "/gopro/status";
  gopro_status_uri.method = HTTP_GET;
  gopro_status_uri.handler = gopro_status_handler;
  httpd_uri_t gopro_scan_uri = {};
  gopro_scan_uri.uri = "/gopro/admin/scan"; gopro_scan_uri.method = HTTP_POST; gopro_scan_uri.handler = gopro_admin_scan_handler;
  httpd_uri_t gopro_bind_uri = {};
  gopro_bind_uri.uri = "/gopro/admin/bind"; gopro_bind_uri.method = HTTP_POST; gopro_bind_uri.handler = gopro_admin_bind_handler;
  httpd_uri_t gopro_unbind_uri = {};
  gopro_unbind_uri.uri = "/gopro/admin/unbind"; gopro_unbind_uri.method = HTTP_POST; gopro_unbind_uri.handler = gopro_admin_unbind_handler;

  httpd_uri_t cmd_uri = {
    .uri = "/control",
    .method = HTTP_GET,
    .handler = cmd_handler,
    .user_ctx = NULL
#ifdef CONFIG_HTTPD_WS_SUPPORT
    ,
    .is_websocket = true,
    .handle_ws_control_frames = false,
    .supported_subprotocol = NULL
#endif
  };

  httpd_uri_t capture_uri = {
    .uri = "/capture",
    .method = HTTP_GET,
    .handler = capture_handler,
    .user_ctx = NULL
#ifdef CONFIG_HTTPD_WS_SUPPORT
    ,
    .is_websocket = true,
    .handle_ws_control_frames = false,
    .supported_subprotocol = NULL
#endif
  };

  httpd_uri_t motion_uri = {
    .uri = "/motion",
    .method = HTTP_GET,
    .handler = motion_handler,
    .user_ctx = NULL
#ifdef CONFIG_HTTPD_WS_SUPPORT
    ,
    .is_websocket = true,
    .handle_ws_control_frames = false,
    .supported_subprotocol = NULL
#endif
  };

  httpd_uri_t stream_uri = {
    .uri = "/stream",
    .method = HTTP_GET,
    .handler = stream_handler,
    .user_ctx = NULL
#ifdef CONFIG_HTTPD_WS_SUPPORT
    ,
    .is_websocket = true,
    .handle_ws_control_frames = false,
    .supported_subprotocol = NULL
#endif
  };

  log_i("Starting web server on port: '%u'", config.server_port);
  if (httpd_start(&camera_httpd, &config) == ESP_OK) {
    httpd_uri_t session = {};
    session.uri="/lease"; session.method=HTTP_POST; session.handler=sessionHandler;
    httpd_register_uri_handler(camera_httpd,&session);
    httpd_register_uri_handler(camera_httpd, &info_uri);
    httpd_register_uri_handler(camera_httpd, &proof_uri);
    httpd_register_uri_handler(camera_httpd, &telemetry_uri);
    httpd_register_uri_handler(camera_httpd, &cmd_uri);
    httpd_register_uri_handler(camera_httpd, &status_uri);
    httpd_register_uri_handler(camera_httpd, &gopro_status_uri);
    httpd_register_uri_handler(camera_httpd, &gopro_scan_uri);
    httpd_register_uri_handler(camera_httpd, &gopro_bind_uri);
    httpd_register_uri_handler(camera_httpd, &gopro_unbind_uri);
    httpd_register_uri_handler(camera_httpd, &motion_uri);
    httpd_register_uri_handler(camera_httpd, &capture_uri);
  }

  config.send_wait_timeout = 1;
  config.server_port += 1;
  config.ctrl_port += 1;
  log_i("Starting stream server on port: '%u'", config.server_port);
  if (httpd_start(&stream_httpd, &config) == ESP_OK) {
    httpd_register_uri_handler(stream_httpd, &stream_uri);
    httpd_uri_t preview_uri = stream_uri;
    preview_uri.uri = "/preview";
    preview_uri.user_ctx = &previewRoute;
    httpd_register_uri_handler(stream_httpd, &preview_uri);
  }
}

void stopCameraServer() {
  if (stream_httpd != NULL) {
    httpd_stop(stream_httpd);
    stream_httpd = NULL;
  }
  if (camera_httpd != NULL) {
    httpd_stop(camera_httpd);
    camera_httpd = NULL;
  }
}

void setupLedFlash() {
#if defined(LED_GPIO_NUM)
  ledcAttach(LED_GPIO_NUM, 5000, 8);
#else
  log_i("LED flash is disabled -> LED_GPIO_NUM undefined");
#endif
}
