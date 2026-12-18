#pragma once
// The phone only receives a fresh signed measurement. Never return the provisioning key.
static esp_err_t telemetry_handler(httpd_req_t *req) {
  if (!*unitSn())
    return httpd_resp_send_err(req,HTTPD_404_NOT_FOUND,"not provisioned");
  char query[64], nonce[34];
  if (httpd_req_get_url_query_str(req,query,sizeof(query)) != ESP_OK ||
      httpd_query_key_value(query,"nonce",nonce,sizeof(nonce)) != ESP_OK ||
      strlen(nonce)!=32 || strspn(nonce,"0123456789abcdef")!=32)
    return httpd_resp_send_err(req,HTTPD_400_BAD_REQUEST,"invalid nonce");
  char payload[224];
  int n = snprintf(payload,sizeof(payload),"v1|%s|%s|swim-2.0|%llu|%u|%u|%d|%d",
    nonce, unitSn(), (unsigned long long)esp_timer_get_time()/1000000ULL,
    unsigned(WiFi.softAPgetStationNum()), unsigned(ESP.getFreeHeap()),
    esp_camera_sensor_get() != nullptr, streamActive.load() ? 1 : 0);
  if(n<=0 || n>=int(sizeof(payload)))return ESP_FAIL;
  String hex=signBoard(payload);
  if(!hex.length())return ESP_FAIL;
  char json[448];
  snprintf(json,sizeof(json),"{\"payload\":\"%s\",\"signature\":\"%s\"}",payload,hex.c_str());
  httpd_resp_set_type(req,"application/json");
  httpd_resp_set_hdr(req,"Cache-Control","no-store");
  return httpd_resp_sendstr(req,json);
}
