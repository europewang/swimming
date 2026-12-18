"""Authenticated administration client for the Windows manufacturing station."""
import http.client
from local_config import TunnelHTTP
import json
from urllib.parse import urlencode, urlsplit


class FactoryClient:
    def __init__(self, v, pin):
        parts = urlsplit(v["url"])
        if parts.scheme != "https" and not (parts.scheme == "http" and parts.hostname in ("localhost", "127.0.0.1")):
            raise ValueError("管理端仅支持 HTTPS 或本机 SSH 隧道")
        if parts.username is not None or parts.path.strip("/") or parts.query or parts.fragment or not parts.hostname:
            raise ValueError("请填写管理端根地址")
        if not v["user"] or not v["password"]:
            raise ValueError("请填写后台管理账号和密码")
        self.transport = v.get("ssh_transport")
        self.parts = parts
        self.pin = pin
        self.environment = v["environment"]
        self.token = None
        self.token = self.request("login", dict(account=v["user"], password=v["password"]))["token"]

    def request(self, path, data=None):
        conn = http.client.HTTPSConnection if self.parts.scheme == "https" else http.client.HTTPConnection
        client = (TunnelHTTP(self.transport,self.parts.port) if self.transport is not None
                  else conn(self.parts.hostname, self.parts.port, timeout=12))
        try:
            headers = {"Content-Type": "application/json"}
            if self.token:
                headers["Authorization"] = "Bearer " + self.token
            client.request("GET" if data is None else "POST", "/api/admin/" + path,
                           None if data is None else json.dumps(data).encode(), headers)
            res = client.getresponse()
            if res.status == 404:
                raise RuntimeError("管理接口不存在，请核对管理地址并部署新版 authorization.py")
            if res.status == 401:
                raise RuntimeError("管理账号或密码错误，或登录已过期")
            try:
                reply = json.loads(res.read())
            except ValueError:
                raise RuntimeError("管理地址未返回 JSON，请检查管理端口与隧道") from None
            if res.status != 200:
                raise RuntimeError(f"后台拒绝 ({res.status}) " + str(reply.get("message", ""))[:160])
            return reply
        except OSError as exc:
            raise RuntimeError("管理连接失败，请检查 HTTPS 或 SSH 隧道。若已提交，先查询再重试。 " + str(exc)) from exc
        finally:
            client.close()
            if self.transport is not None:
                client.close_channel()

    def info(self, sn="", chip=""):
        info = self.request("factory?" + urlencode(dict(sn=sn, chip=chip)))
        if self.pin != info["issuer"] or self.environment != info["environment"]:
            raise ValueError("后台签发公钥或环境与工位不匹配，请勿烧录")
        return info

    def create(self, fields):
        self.info()
        return self.request("factory/venues", dict(fields, environment=self.environment))["id"]

    def preflight(self, v):
        info = self.info(v["sn"], v["chip"])
        if not v["venue"] or not any(item["id"] == v["venue"] for item in info["venues"]):
            raise ValueError("请刷新并选择场馆")
        device = info["device"]
        if device:
            if any(v[key] != device[key] for key in ("chip", "model", "batch")):
                raise ValueError("设备身份、型号或批次与后台不同")
            if device["state"] == "pending" and device["owner"] is None and not device["venue_id"]:
                return
            if not (device["state"] == "active" and device["enabled"] == 1 and
                    device["owner"] is None and device["venue_id"] == v["venue"]):
                raise ValueError("设备停用、个人绑定或场馆不符，请先查询状态，工位不能解封或转移")
            if any(v[key] and v[key] != (device[key] or "") for key in ("pool", "lane")):
                raise ValueError("泳池或泳道与已绑定信息不同。请留空以保留原值，调拨请使用管理后台。")

    def provision(self, v, record):
        result = self.request("factory/provision", dict(record, venue=v["venue"], pool=v["pool"], lane=v["lane"]))
        d = self.info(v["sn"], v["chip"])["device"]
        if not (result.get("ok") and result["sn"] == v["sn"] and d and d["state"] == "active"
                and d["enabled"] == 1 and d["owner"] is None and d["venue_id"] == v["venue"]
                and all(d[k] == v[k] for k in ("sn", "chip", "model", "batch"))):
            raise RuntimeError("服务器回读不匹配，请先查询设备状态")
        return d


def describe(device):
    if not device:
        return "未登记，可使用「补登记并激活」"
    location = device["venue_name"] or ("个人绑定" if device["owner"] is not None else "未绑定")
    return " · ".join(str(x) for x in (device["sn"], device["state"],
                    "已启用" if device["enabled"] else "未启用", location,
                    device["pool"], device["lane"]) if x)
