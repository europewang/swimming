"""Per-Windows-user factory settings. Never bundle this file's runtime JSON."""
import base64
import http.client
import json
from pathlib import Path

DEFAULTS = dict(ssh_user="", ssh_password="", admin_user="admin", admin_password="",
                ssh_host="43.133.229.47", ssh_port=22, admin_port=8086,
                environment="production", venue_id="")


def write_config(path, data):
    tmp = path.with_suffix(".json.tmp")
    tmp.write_text(json.dumps(data, ensure_ascii=False, indent=2)+"\n",encoding="utf8")
    tmp.replace(path)


def load_config(path, protect):
    if not path.exists():
        write_config(path, DEFAULTS)
    raw = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(raw,dict) or set(raw)-set(DEFAULTS):
        raise ValueError("配置字段不正确，请按模板填写")
    data = {**DEFAULTS, **raw}
    if any(type(data[k]) is not type(v) for k,v in DEFAULTS.items()):
        raise ValueError("端口需要填写数字，其他字段请使用字符串")
    if data["environment"] not in ("production","test") or not all(
            1<=data[k]<=65535 for k in ("ssh_port","admin_port")):
        raise ValueError("环境或端口无效")
    saved = data.copy()
    # Bind each saved secret to its original destination and account.
    for key in ("ssh_password","admin_password"):
        value = data[key]
        if not value:
            continue
        scope = [key,data["ssh_host"],data["ssh_port"],data["ssh_user"]]
        if key=="admin_password":
            scope.extend([data["admin_user"],data["admin_port"]])
        if value.startswith("dpapi:"):
            bound,plain = json.loads(protect(base64.b64decode(value[6:],validate=True),True))
            if bound != scope:
                raise ValueError("连接信息已变更，请重新填写两项密码")
            data[key] = plain
        else:
            saved[key] = "dpapi:"+base64.b64encode(protect(json.dumps([scope,value]).encode())).decode()
    if saved != raw:
        write_config(path,saved)
    return data


class ChannelSocket:
    def __init__(self,channel):
        self.makefile=channel.makefile
        self.sendall=channel.sendall

    def close(self):
        pass


class TunnelHTTP(http.client.HTTPConnection):
    def __init__(self,transport,port):
        super().__init__("127.0.0.1",port,timeout=12)
        self.transport=transport

    def connect(self):
        self.channel=self.transport.open_channel("direct-tcpip",("127.0.0.1",self.port),
                                              ("127.0.0.1",0),timeout=self.timeout)
        self.channel.settimeout(self.timeout)
        # HTTPConnection may close its socket after reading the headers. Unlike
        # socket.makefile, Channel.makefile does not keep the channel alive.
        self.sock=ChannelSocket(self.channel)

    def close_channel(self):
        if hasattr(self,"channel"):
            self.channel.close()


class AdminTunnel:
    def __init__(self):
        self.client=None
        self.config=None

    def close(self):
        if self.client:
            self.client.close()
        self.client=self.config=None

    def open(self,cfg):
        import paramiko
        if self.client and self.config==cfg:
            current=self.client.get_transport()
            if current and current.is_authenticated():
                return current
        self.close()
        ssh=paramiko.SSHClient()
        try:
            ssh.load_host_keys(str(Path.home()/".ssh"/"known_hosts"))
            ssh.set_missing_host_key_policy(paramiko.RejectPolicy())
            ssh.connect(cfg["ssh_host"],port=cfg["ssh_port"],username=cfg["ssh_user"],
                        password=cfg["ssh_password"] or None,timeout=10,auth_timeout=12,banner_timeout=10,
                        look_for_keys=not cfg["ssh_password"],allow_agent=not cfg["ssh_password"])
            transport=ssh.get_transport()
            transport.set_keepalive(30)
        except Exception as e:
            ssh.close()
            if isinstance(e,paramiko.AuthenticationException):
                raise RuntimeError("SSH 登录失败，请核对服务器用户名和密码或本机密钥") from None
            raise RuntimeError("SSH 连接失败，请核对服务器地址、端口及本机 known_hosts 主机记录") from None
        self.client,self.config=ssh,cfg
        return transport
