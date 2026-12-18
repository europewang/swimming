#include "identity.h"
#include "gopro_controller.h"

// One NVS record. Never replace a provisioned identity via a serial command.
struct Record {
  uint32_t version;
  char sn[33], pass[33];
  unsigned char issuer[91], priv[160];
  uint16_t len;
};
static Record rec = {};
static bool valid = false;
static bool occupied = false;
static const char *fw = "swim-2.0";
static int rng(void *, unsigned char *p, size_t n) { esp_fill_random(p,n); return 0; }
static String hexOf(const unsigned char *data, size_t n) {
  const char *digits="0123456789abcdef";
  String out; out.reserve(2*n);
  for (size_t i=0;i<n;i++) {out+=digits[data[i]>>4]; out+=digits[data[i]&15];}
  return out;
}
static bool decode(const String &x, unsigned char *out,size_t n) {
  if (x.length()!=n*2 || strspn(x.c_str(),"0123456789abcdef")!=n*2) return false;
  for(size_t i=0;i<n;i++)out[i]=strtoul(x.substring(2*i,2*i+2).c_str(),nullptr,16);
  return true;
}
static String chipId() {
  uint8_t mac[6]; esp_efuse_mac_get_default(mac); return hexOf(mac,6);
}
const char *unitSn(){return valid ? rec.sn : "";}
const char *unitWifiKey(){return valid ? rec.pass : "";}
static bool loadKey(mbedtls_pk_context *pk) {
  return valid && !mbedtls_pk_parse_key(pk,rec.priv,rec.len,nullptr,0,rng,nullptr);
}
void identityBegin(){
  Preferences db;
  if(!db.begin("swim-prod",false)) { occupied=true; return; }
  occupied=db.isKey("identity");
  valid=occupied && db.getBytesLength("identity")==sizeof(rec) &&
    db.getBytes("identity",&rec,sizeof(rec))==sizeof(rec) && rec.version==1 &&
    rec.len && rec.len<=sizeof(rec.priv) && rec.sn[32]==0 && rec.pass[32]==0;
  db.end();
}
static String publicKey(){
  mbedtls_pk_context pk; mbedtls_pk_init(&pk);
  unsigned char der[128];
  int n=loadKey(&pk)?mbedtls_pk_write_pubkey_der(&pk,der,sizeof(der)):0;
  mbedtls_pk_free(&pk);
  return n==91?hexOf(der+sizeof(der)-n,n):String();
}
String signBoard(const char *msg){
  unsigned char hash[32],sig[96]; size_t n=0;
  mbedtls_pk_context pk; mbedtls_pk_init(&pk);
  bool ok=loadKey(&pk) && !mbedtls_sha256((const unsigned char*)msg,strlen(msg),hash,0) &&
    !mbedtls_pk_sign(&pk,MBEDTLS_MD_SHA256,hash,32,sig,sizeof(sig),&n,rng,nullptr);
  mbedtls_pk_free(&pk);
  return ok ? hexOf(sig,n):String();
}
static bool createIdentity(String line){
  if(occupied)return false;
  int i=line.indexOf('|'), j=line.indexOf('|',i+1);
  if(i<1 || j<0)return false;
  String sn=line.substring(0,i),pass=line.substring(i+1,j);
  if (sn.length()>32 || pass.length()<12 || pass.length()>32 ||
      strspn(sn.c_str(),"0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ-_")!=sn.length() ||
      strspn(pass.c_str(),"0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz-_")!=pass.length() ||
      !decode(line.substring(j+1),rec.issuer,sizeof(rec.issuer)))return false;
  mbedtls_pk_context pk; mbedtls_pk_init(&pk);
  bool ok=!mbedtls_pk_parse_public_key(&pk,rec.issuer,sizeof(rec.issuer)) &&
    mbedtls_pk_can_do(&pk,MBEDTLS_PK_ECDSA) && mbedtls_pk_get_bitlen(&pk)==256;
  mbedtls_pk_free(&pk);
  if(!ok)return false;
  mbedtls_pk_init(&pk);
  ok=!mbedtls_pk_setup(&pk,mbedtls_pk_info_from_type(MBEDTLS_PK_ECKEY)) &&
    !mbedtls_ecp_gen_key(MBEDTLS_ECP_DP_SECP256R1,mbedtls_pk_ec(pk),rng,nullptr);
  int n=ok?mbedtls_pk_write_key_der(&pk,rec.priv,sizeof(rec.priv)):0;
  mbedtls_pk_free(&pk);
  if(n<=0)return false;
  memmove(rec.priv,rec.priv+sizeof(rec.priv)-n,n);
  rec.len=n; rec.version=1;
  sn.toCharArray(rec.sn,sizeof(rec.sn)); pass.toCharArray(rec.pass,sizeof(rec.pass));
  Preferences db;
  if(!db.begin("swim-prod",false))return false;
  ok=!db.isKey("identity") && db.putBytes("identity",&rec,sizeof(rec))==sizeof(rec);
  db.end();
  return ok;
}
void factoryPoll(bool jpeg){
  if(!Serial.available())return;
  String cmd=Serial.readStringUntil('\n'); cmd.trim();
  if(cmd.startsWith("ENROLL|")){
    if(!jpeg || !createIdentity(cmd.substring(7))) {Serial.println("SWIM:REFUSED");return;}
    Serial.println("SWIM:SAVED");delay(150);ESP.restart();
  }
  if(cmd!="IDENTIFY")return;
  if(!valid){Serial.printf("SWIM:%s|%s|%d\n",occupied?"INVALID":"BLANK",chipId().c_str(),jpeg);return;}
  String msg=String("factory1|")+rec.sn+"|"+chipId()+"|"+publicKey()+"|"+hexOf(rec.issuer,91)+"|"+fw+"|"+(jpeg?"1":"0");
  Serial.printf("SWIM:%s|%s\n",msg.c_str(),signBoard(msg.c_str()).c_str());
}
#include <mutex>
#include <lwip/sockets.h>

// HTTP commands run in one server task; the separate MJPEG task also checks ownership.
static std::mutex gate;
static String salt,holder,pending,challenge,lastReceipt;
static uint32_t peer=0,expiresAt=0,lastBeat=0,pendingAt=0,pendingIP=0,challengeExpiry=0;

uint32_t peerIP(httpd_req_t *req){
  sockaddr_storage addr={}; socklen_t n=sizeof(addr);
  if(getpeername(httpd_req_to_sockfd(req),(sockaddr*)&addr,&n))return 0;
  if(addr.ss_family==AF_INET)return ((sockaddr_in*)&addr)->sin_addr.s_addr;
  uint32_t ip=0;
  if(addr.ss_family==AF_INET6)memcpy(&ip,((sockaddr_in6*)&addr)->sin6_addr.s6_addr+12,4);
  return ip;
}
static String keyOf(httpd_req_t *req){
  char key[33]={};
  if(httpd_req_get_hdr_value_str(req,"X-Swim-Key",key,sizeof(key))!=ESP_OK ||
      strlen(key)!=32 || strspn(key,"0123456789abcdef")!=32)return "";
  return String(key);
}
static String shaText(const String &s){
  unsigned char hash[32];
  mbedtls_sha256((const unsigned char*)s.c_str(),s.length(),hash,0);
  return hexOf(hash,32);
}
static void clearLease(){
  unsigned char buf[16];esp_fill_random(buf,sizeof(buf));salt=hexOf(buf,sizeof(buf));
  holder="";pending="";challenge="";lastReceipt="";peer=0;
  goproSetSessionActive(false);
}
static void tick(){
  uint32_t t=millis();
  if(!salt.length() || (holder.length() && (t-lastBeat>=15000 || int32_t(t-expiresAt)>=0)))clearLease();
  if(pending.length() && t-pendingAt>=25000){pending="";challenge="";}
}
bool streamAllowed(const char *key, uint32_t ip, bool preview){
  std::lock_guard<std::mutex> lock(gate);
  tick();
  if (preview) {
    // No lease or heartbeat is granted by reading a preview.
    return ip && !holder.length() && (!pending.length() || (pending==key && pendingIP==ip));
  }
  return ip && peer==ip && holder.length() && holder==key;
}
bool cameraAllowed(httpd_req_t *req,bool requireOwner){
  String k=keyOf(req);
  uint32_t ip=peerIP(req);
  std::lock_guard<std::mutex> lock(gate);
  tick();
  if(!ip || !k.length())return false;
  if(holder.length())return k==holder && peer==ip;
  return !requireOwner && (!pending.length() || (pending==k && ip==pendingIP));
}
esp_err_t identityInfo(httpd_req_t *req){
  if(!valid)return httpd_resp_send_err(req,HTTPD_404_NOT_FOUND,"not provisioned");
  String k=keyOf(req);
  uint32_t ip=peerIP(req);
  String json;
  {
    std::lock_guard<std::mutex> lock(gate);
    tick();
    bool busy=holder.length() ? (holder!=k || peer!=ip) : (pending.length() && (pending!=k || pendingIP!=ip));
    json=String("{\"code\":\"")+rec.sn+"\",\"fw\":\""+fw+"\",\"salt\":\""+salt+"\",\"busy\":"+(busy?"true}":"false}");
  }
  httpd_resp_set_type(req,"application/json");
  httpd_resp_set_hdr(req,"Cache-Control","no-store");
  return httpd_resp_sendstr(req,json.c_str());
}
static String receive(httpd_req_t *req){
  if(req->content_len<1 || req->content_len>512)return "";
  char buf[513];int n=0;
  while(n<int(req->content_len)){
    int count=httpd_req_recv(req,buf+n,req->content_len-n);
    if(count<=0)return "";
    n+=count;
  }
  buf[n]=0;return String(buf);
}
static bool issuerOK(String msg,String sig){
  unsigned char raw[80],hash[32];
  mbedtls_pk_context pk;mbedtls_pk_init(&pk);
  bool ok=sig.length()>=16 && sig.length()<=160 && decode(sig,raw,sig.length()/2) &&
    !mbedtls_pk_parse_public_key(&pk,rec.issuer,sizeof(rec.issuer)) &&
    !mbedtls_sha256((unsigned char*)msg.c_str(),msg.length(),hash,0) &&
    !mbedtls_pk_verify(&pk,MBEDTLS_MD_SHA256,hash,32,raw,sig.length()/2);
  mbedtls_pk_free(&pk);return ok;
}
static esp_err_t deny(httpd_req_t *req){
  return httpd_resp_send_err(req,HTTPD_403_FORBIDDEN,"device busy or invalid session");
}
esp_err_t authProof(httpd_req_t *req){
  String line=receive(req),k=keyOf(req);
  int i=line.lastIndexOf('\n');uint32_t ip=peerIP(req);
  if(!valid || i<1 || !ip || !k.length())return deny(req);
  String msg=line.substring(0,i);
  if(!msg.startsWith(String("swim1|")+rec.sn+"|") || !issuerOK(msg,line.substring(i+1)))return deny(req);
  {
    std::lock_guard<std::mutex> lock(gate);
    tick();
    int a=0;
    for(int n=0;n<4;n++){a=msg.indexOf('|',a)+1;if(!a)return deny(req);}
    if(msg.substring(a,a+33)!=shaText(salt+k).substring(0,32)+"|" ||
       (holder.length() && (holder!=k || peer!=ip)) ||
       (pending.length() && (pending!=k || pendingIP!=ip)))return deny(req);
    pending=k;pendingAt=millis();pendingIP=ip;challenge=shaText(msg);
    challengeExpiry=strtoul(msg.substring(msg.lastIndexOf('|')+1).c_str(),nullptr,10);
  }
  String proof=signBoard(msg.c_str());
  return httpd_resp_sendstr(req,proof.c_str());
}
esp_err_t sessionHandler(httpd_req_t *req){
  String body=receive(req),k=keyOf(req);uint32_t ip=peerIP(req);
  if(!valid || !k.length() || !ip)return deny(req);
  int split=body.lastIndexOf('\n');
  String receipt;
  if(split>0){
    receipt=body.substring(0,split);
    if(!issuerOK(receipt,body.substring(split+1)))return deny(req);
  }
  {
    std::lock_guard<std::mutex> lock(gate);
    tick();
    bool owner=holder==k && peer==ip;
    bool claiming=pending==k && pendingIP==ip;
    if(body=="end" && (owner || claiming))clearLease();
    else if(body=="beat" && owner)lastBeat=millis();
    else if(owner && receipt.length() && receipt==lastReceipt){ /* lost response; no extension */ }
    else if(claiming && challenge.length() && receipt.startsWith("grant1|"+challenge+"|")){
      uint32_t expiry=strtoul(receipt.c_str()+72,nullptr,10);
      int32_t seconds=int32_t(expiry-challengeExpiry)+60;
      if(seconds<=0 || seconds>360)return deny(req);
      expiresAt=pendingAt+min(seconds,int32_t(300))*1000U;
      if(int32_t(millis()-expiresAt)>=0)return deny(req);
      holder=k;peer=ip;lastBeat=millis();lastReceipt=receipt;pending="";challenge="";
      goproSetSessionActive(true);
    }else return deny(req);
  }
  return httpd_resp_sendstr(req,"OK");
}
