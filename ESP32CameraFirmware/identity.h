#pragma once
#include <Arduino.h>
#include <esp_camera.h>
#include <esp_mac.h>
#include <esp_random.h>
#include <Preferences.h>
#include "esp_http_server.h"
#include "mbedtls/pk.h"
#include "mbedtls/sha256.h"

void identityBegin();
void factoryPoll(bool jpeg);
const char *unitSn();
const char *unitWifiKey();
String signBoard(const char *msg);
esp_err_t authProof(httpd_req_t *req);
esp_err_t identityInfo(httpd_req_t *req);

esp_err_t sessionHandler(httpd_req_t *req);
bool cameraAllowed(httpd_req_t *req,bool requireOwner);
bool streamAllowed(const char *key, uint32_t ip, bool preview);
uint32_t peerIP(httpd_req_t *req);
