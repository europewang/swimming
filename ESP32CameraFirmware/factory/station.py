"""Swim manufacturing utility. No private keys are bundled or read from a device."""
import base64
import ctypes
import datetime
import hashlib
import json
import os
import queue
import re
import secrets
import subprocess
import sys
import threading
import time
import tkinter as tk
from tkinter import ttk, messagebox
from pathlib import Path
import serial
from serial.tools import list_ports
from cryptography.hazmat.primitives import hashes, serialization
from cryptography.hazmat.primitives.asymmetric import ec

BASE = Path(getattr(sys, "_MEIPASS", Path(__file__).parent))
DATA = Path(os.environ["LOCALAPPDATA"]) / "SwimFactory" / "records"
DATA.mkdir(parents=True, exist_ok=True)
BINS = [("0x1000","ESP32CameraFirmware.ino.bootloader.bin"),
        ("0x8000","ESP32CameraFirmware.ino.partitions.bin"),
        ("0xe000","boot_app0.bin"),("0x10000","ESP32CameraFirmware.ino.bin")]
PIN = (BASE/"issuer.der").read_bytes().hex()
events=queue.Queue()


def protect(value, unlock=False):
    class Blob(ctypes.Structure):
        _fields_=[("length",ctypes.c_ulong),("addr",ctypes.c_void_p)]
    buf=ctypes.create_string_buffer(value)
    src,dst=Blob(len(value),ctypes.addressof(buf)),Blob()
    api=ctypes.windll.crypt32
    call=api.CryptUnprotectData if unlock else api.CryptProtectData
    if not call(ctypes.byref(src),None,None,None,None,1,ctypes.byref(dst)):
        raise ctypes.WinError()
    try:
        return ctypes.string_at(dst.addr,dst.length)
    finally:
        ctypes.windll.kernel32.LocalFree(ctypes.c_void_p(dst.addr))


def esp(port,*args):
    cmd=[str(BASE/"esptool.exe"),"--chip","esp32","--port",port,"--baud","460800",*args]
    result=subprocess.run(cmd,cwd=BASE,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,
        timeout=180,creationflags=subprocess.CREATE_NO_WINDOW)
    output=result.stdout.decode("utf8","replace")
    if result.returncode:
        raise RuntimeError("请检查串口和下载模式。\n"+output[-450:])
    return output


def probe(port):
    match=re.search(r"(?:Base )?MAC:\s*((?:[a-f0-9]{2}:){5}[a-f0-9]{2})",esp(port,"read-mac"),re.I)
    if not match: raise ValueError("没有读到 ESP32 的芯片标识")
    return match[1].lower().replace(":","")


def read_line(board,cmd,timeout=6):
    board.reset_input_buffer()
    board.write((cmd+"\n").encode())
    deadline=time.monotonic()+timeout
    while time.monotonic()<deadline:
        raw=board.readline().decode(errors="ignore").strip()
        if raw.startswith("SWIM:"):
            value=raw[5:]
            if cmd=="IDENTIFY" or value in ("SAVED","REFUSED"):
                return value
        if not raw and cmd=="IDENTIFY":board.write(b"IDENTIFY\n")
    raise RuntimeError("未收到固件响应。取下 IO0 与 GND 的短接，复位后点「验机 / 补录」。")


def validate(proof,sn,chip):
    payload,signature=proof.rsplit("|",1)
    version,serial_no,mac,pub,pin,fw,jpeg=payload.split("|")
    if (version,serial_no,mac,pin,fw,jpeg)!=("factory1",sn,chip,PIN,"swim-2.0","1"):
        raise ValueError("芯片、编号、签发方或摄像头自检不匹配，不予登记。")
    serialization.load_der_public_key(bytes.fromhex(pub)).verify(
        bytes.fromhex(signature),payload.encode(),ec.ECDSA(hashes.SHA256()))


from factory_api import FactoryClient, describe
from local_config import AdminTunnel, load_config, write_config

CONFIG=DATA.parent/"factory.json"
tunnel=AdminTunnel()

SETTINGS = DATA.parent / "operator.dpapi"


def load_settings():
    if not SETTINGS.exists() or "--self-test" in sys.argv:
        return {}
    try:
        return json.loads(protect(SETTINGS.read_bytes(),True))
    except Exception:
        return {}


def save_settings(v):
    if v.get("config"):
        return
    data = {k:v[k] for k in ("url","user","environment")}
    if v["remember"]:
        data["password"] = v["password"]
    tmp = SETTINGS.with_suffix(".tmp")
    tmp.write_bytes(protect(json.dumps(data).encode()))
    tmp.replace(SETTINGS)


def online(mode,v):
    # Credentials stay bound to the exact operator and management URL.
    if v.get("config"):
        events.put(("status","正在通过 SSH 连接管理后台…"))
        v["ssh_transport"]=tunnel.open(v["config"])
    client = FactoryClient(v,PIN)
    if mode in ("refresh","create","query"):
        selected = v["venue"] or (v.get("config") or {}).get("venue_id","")
        if mode == "create":
            selected = client.create(v["new"])
        info = client.info(v["sn"] if mode=="query" else "")
        save_settings(v)
        events.put(("venues",(info["venues"], selected)))
        events.put(("status",describe(info["device"]) if mode=="query" else
                    ("新场馆已创建并选中" if mode=="create" else "已连接管理端，请选择场馆或新建")))
        return
    record = DATA/(v["sn"]+".json")
    if mode=="import":
        if not record.exists():
            raise ValueError("没有该编号的本地签名记录，请先读板并验机")
        body=json.loads(record.read_text())
        chip=body["proof"].split("|")[2]
        validate(body["proof"],v["sn"],chip)
        if body["environment"] != v["environment"]:
            raise ValueError("记录环境与工位不一致")
        v.update(chip=chip,model=body["model"],batch=body["batch"])
    client.preflight(v)
    save_settings(v)
    if mode=="import":
        device=client.provision(v,body)
        events.put(("status","签名补登记完成 · "+describe(device)))
    return client


def worker(mode,v):
    try:
        if mode in ("refresh","create","query","import"):
            online(mode,v)
            return
        port=v["port"]
        if not re.fullmatch("COM[0-9]+",port):raise ValueError("请选择串口")
        if mode=="probe":
            chip=probe(port)
            cached=DATA/(chip+".dpapi")
            item=json.loads(protect(cached.read_bytes(),True)) if cached.exists() else dict(
                sn="SW-"+chip.upper(),wifi=secrets.token_hex(8))
            events.put(("fill",{**item,"chip":chip}))
            events.put(("status","读板完成。请确认芯片、编号、批次及板型。"))
            return
        chip=v["chip"]
        sn=v["sn"]
        if not re.fullmatch("[0-9a-f]{12}",chip):raise ValueError("请先读取芯片")
        if not re.fullmatch("[A-Z0-9_-]{1,32}",sn):raise ValueError("编号只允许 1–32 位大写英文、数字、- 或 _")
        if not re.fullmatch("[a-zA-Z0-9_-]{12,32}",v["wifi"]):raise ValueError("请先重新读取主板")
        if not all(re.fullmatch("[A-Za-z0-9_.-]{1,40}",v[k]) for k in ("model","batch")):
            raise ValueError("型号、批次仅限英文、数字、点、短横线、下划线")
        cached=DATA/(chip+".dpapi")
        record=DATA/(sn+".json")
        item={k:v[k] for k in ("sn","wifi","batch","model","environment")}
        if record.exists() and json.loads(record.read_text())["proof"].split("|")[2]!=chip:
            raise ValueError("该编号已被另一块主板使用")
        for file in DATA.glob("*.dpapi"):
            previous=json.loads(protect(file.read_bytes(),True))
            if (file!=cached and previous["sn"]==sn) or (file==cached and item!=previous):
                raise ValueError("编号重复或与生产记录冲突。请重新读板，不可覆盖。")
        if len(v["pool"])>60 or len(v["lane"])>60:
            raise ValueError("泳池、泳道最多 60 个字符")
        client = None if mode=="offline" else online(mode,v)
        if mode in ("flash","offline"):
            if probe(port)!=chip:raise ValueError("已换板，请重新读取")
            events.put(("status","烧写并校验中，请勿拔线…"))
            parts = BINS[-1:] if record.exists() and cached.exists() else BINS
            args=[s for pair in parts for s in pair]
            esp(port,"write-flash",*args)
            esp(port,"verify-flash",*args)
            events.put(("status","校验通过，请解除下载模式并复位。正在等待摄像头自检…"))
        # CH340 auto-download carriers may hold GPIO0 low on a default serial open.
        with serial.Serial(None,115200,timeout=.6) as board:
            board.port=port
            board.dtr=board.rts=False
            board.open()
            board.dtr=False
            board.rts=True
            time.sleep(.15)
            board.rts=False
            time.sleep(1.5)
            proof=read_line(board,"IDENTIFY",22)
            if proof=="BLANK|"+chip+"|1":
                if record.exists():
                    raise ValueError("已存档的设备返回空白身份，请隔离复核，禁止重新生成密钥")
                if not cached.exists():cached.write_bytes(protect(json.dumps(item).encode()))
                if read_line(board,"ENROLL|"+sn+"|"+v["wifi"]+"|"+PIN)!="SAVED":
                    raise ValueError("设备拒绝配置")
                time.sleep(3)
                proof=read_line(board,"IDENTIFY",14)
            elif not cached.exists():
                raise ValueError("非本工位已登记板，请通过原工位恢复档案，禁止覆盖身份")
            validate(proof,sn,chip)
        body=dict(action="register",proof=proof,model=v["model"],batch=v["batch"],environment=v["environment"])
        if record.exists() and json.loads(record.read_text())["proof"].split("|")[3]!=proof.split("|")[3]:
            raise ValueError("公钥已变化，请隔离复核")
        temp=record.with_suffix(".tmp")
        temp.write_text(json.dumps(body,indent=2))
        temp.replace(record)
        if client:
            events.put(("status","已保存签名凭据，正在登记、激活和回读…"))
            device=client.provision(v,body)
            events.put(("status","已验签并确认 · "+describe(device)))
        else:
            events.put(("status","离线烧录完成 · 待补登记，不可出货\n"+str(record)))
    except Exception as exc:
        events.put(("error",str(exc) or type(exc).__name__))
    finally:events.put(("done",None))


def main():
    root=tk.Tk()
    root.title("SWIM   /   小车生产工作台")
    saved=load_settings()
    config=None
    startup_error=""
    if "--self-test" not in sys.argv:
        try:
            cfg=load_config(CONFIG,protect)
            if cfg["ssh_user"] and cfg["admin_user"] and cfg["admin_password"]:
                config=cfg
                saved=dict(user=cfg["admin_user"],password=cfg["admin_password"],
                           environment=cfg["environment"],url="http://127.0.0.1:"+str(cfg["admin_port"]))
            elif cfg["ssh_user"] or cfg["ssh_password"] or cfg["admin_password"]:
                startup_error="请在本地 JSON 补全 ssh_user、admin_user 和 admin_password，再重开工具。"
        except Exception:
            startup_error="无法读取本地 JSON，请检查格式、用户名及密码，修改后重开工具。"

    root.geometry(f"755x{min(830,root.winfo_screenheight()-90)}")
    root.configure(bg="#f4f6fa")
    root.option_add("*Font",("Microsoft YaHei UI",10))
    style=ttk.Style(root)
    style.theme_use("clam")
    style.configure("TButton",padding=8)
    style.configure("TEntry",padding=6)
    canvas=tk.Canvas(root,highlightthickness=0,bg="#f4f6fa")
    scroll=ttk.Scrollbar(root,orient="vertical",command=canvas.yview)
    scroll.pack(side="right",fill="y")
    canvas.configure(yscrollcommand=scroll.set)
    canvas.pack(fill="both",expand=True)
    frame=tk.Frame(canvas,bg="#f4f6fa",padx=22,pady=10)
    item=canvas.create_window((0,0),window=frame,anchor="nw")
    frame.bind("<Configure>",lambda e:canvas.configure(scrollregion=canvas.bbox("all")))
    canvas.bind("<Configure>",lambda e:canvas.itemconfigure(item,width=e.width))
    root.bind("<MouseWheel>",lambda e:canvas.yview_scroll(-int(e.delta/120),"units"))
    frame.columnconfigure(1,weight=1)
    def label(title,row,top=False):
        tk.Label(frame,text=title,fg="#162b46",bg="#f4f6fa",
                 font=("Microsoft YaHei UI",16 if top else 10,"bold" if top else "normal")).grid(
                     row=row,column=0,columnspan=3 if top else 1,sticky="w",pady=4,padx=6)
    label("SWIM    /    小车烧录与出厂登记",0,True)
    label("AI Thinker ESP32-CAM   ·   4 MB   /   swim-2.0    ·    不清空 NVS",1)
    fields={}
    controls=[]
    def entry(row,key,text,value="",options=None,hidden=False):
        label(text,row)
        var=tk.StringVar(value=value)
        fields[key]=var
        if options is not None:
            w=ttk.Combobox(frame,textvariable=var,values=options,state="readonly")
        else:
            w=ttk.Entry(frame,textvariable=var,show="*" if hidden else "",state="readonly" if key=="chip" else "normal")
        w.grid(row=row,column=1,columnspan=1 if key in ("port","wifi") else 2,sticky="ew",pady=3)
        controls.append((w,w.cget("state")))
        return w
    frame.grid_slaves(row=1)[0].grid_configure(columnspan=3)
    port=entry(2,"port","串口",options=[])
    def scan():
        ports=[p.device for p in list_ports.comports()]
        port["values"]=ports
        fields["port"].set(ports[0] if len(ports)==1 else "")
        fields["chip"].set("")
    def button(parent,title,fn):
        b=ttk.Button(parent,text=title,command=fn)
        controls.append((b,"normal"))
        return b
    button(frame,"刷新串口",scan).grid(row=2,column=2,padx=5)
    port.bind("<<ComboboxSelected>>",lambda e:fields["chip"].set(""))
    entry(3,"chip","芯片标识")
    scan()
    history=entry(4,"sn","设备 SN / 本机档案",options=[])
    history.configure(state="normal",postcommand=lambda:history.configure(
        values=sorted(p.stem for p in DATA.glob("*.json") if re.fullmatch("[A-Z0-9_-]{1,32}",p.stem))))
    controls[-1]=(history,"normal")
    def choose_record(event):
        fields["chip"].set("")
        fields["wifi"].set("")
        try:
            record=json.loads((DATA/(fields["sn"].get()+".json")).read_text())
            for key in ("batch","model","environment"):
                if fields[key].get()!=record[key]:fields[key].set(record[key])
            status.set("已选本机档案，可直接补登记。烧录前请重新读取主板。")
        except (OSError,ValueError,KeyError):
            status.set("记录不可读，请核对本机档案")
    history.bind("<<ComboboxSelected>>",choose_record)
    entry(5,"model","产品型号","SW-S1")
    entry(6,"batch","生产批次",datetime.date.today().strftime("B%Y%m%d"))
    entry(7,"environment","环境",saved.get("environment","production"),["production","test"])
    fields["wifi"]=tk.StringVar()
    entry(8,"url","SSH 远端管理地址" if config else "管理端根地址",saved.get("url","http://127.0.0.1:18086"))
    entry(9,"user","管理账号",saved.get("user",""))
    entry(10,"password","管理密码",saved.get("password",""),hidden=True)
    if config:
        for w,state in controls[-3:]:
            w.configure(state="readonly")
        controls[-3:]=[(w,"readonly") for w,_ in controls[-3:]]
    remember=tk.BooleanVar(value=bool(saved.get("password")))
    def forget():
        nonlocal config
        if not messagebox.askokcancel("清除凭据","清除 JSON 中的两项密码与原登录缓存？"):return
        tunnel.close()
        if CONFIG.exists():
            try:
                copy=json.loads(CONFIG.read_text(encoding="utf-8-sig"))
                copy.update(ssh_password="",admin_password="")
                write_config(CONFIG,copy)
            except Exception:
                messagebox.showerror("清除失败","无法修改 JSON，请手动检查文件。")
                return
        SETTINGS.unlink(missing_ok=True)
        if config:
            root.destroy()
            return
        remember.set(False)
        fields["password"].set("")
        status.set("已清除本机保存的管理登录信息")
    options=ttk.Frame(frame)
    options.grid(row=11,column=0,columnspan=3,sticky="ew",pady=4)
    save=ttk.Checkbutton(options,text="本机加密记住密码",variable=remember,
        command=lambda: SETTINGS.unlink(missing_ok=True) if not remember.get() else None)
    if not config:
        save.pack(side="left")
        controls.append((save,"normal"))
    else:
        ttk.Label(options,text="SSH · "+config["ssh_host"]).pack(side="left")
    button(options,"本地 JSON",lambda:subprocess.Popen([str(Path(os.environ["SystemRoot"])/"System32/notepad.exe"),str(CONFIG)])).pack(side="left")
    button(options,"忘记凭据",forget).pack(side="left",padx=6)
    button(options,"登录并刷新场馆",lambda:start("refresh")).pack(side="right")
    add="＋ 新建场馆…"
    venues={}
    choice=entry(12,"site","所属场馆",options=[add])
    entry(13,"pool","泳池（可选）")
    entry(14,"lane","泳道（可选）")
    status=tk.StringVar(value="先登录管理端，选择或新建场馆。已有工位签名记录可直接补登记。")
    tk.Label(frame,textvariable=status,anchor="w",justify="left",bg="#e2edff",fg="#18488c",
             wraplength=635,padx=10,pady=6).grid(row=15,column=0,columnspan=3,sticky="ew",pady=6)
    panel=ttk.Frame(frame)
    panel.grid(row=16,column=0,columnspan=3,sticky="ew")
    busy=False

    def invalidate(*args):
        venues.clear()
        choice["values"]=[add]
        fields["site"].set("")
    def clear_login(*args):
        fields["password"].set("")
        invalidate()
    for key in ("url","user"):
        fields[key].trace_add("write",clear_login)
    fields["environment"].trace_add("write",invalidate)

    def start(mode,new=None):
        nonlocal busy
        if busy:return
        values={k:v.get().strip() for k,v in fields.items()}
        values.update(password=fields["password"].get(),remember=remember.get(),config=config,
                      venue=venues.get(values["site"],""),new=new)
        if mode in ("flash","check","import") and not values["venue"]:
            messagebox.showwarning("请选场馆","先登录刷新场馆列表，或在下拉框中新建场馆。")
            return
        if mode in ("import","query","check","flash","offline") and not re.fullmatch("[A-Z0-9_-]{1,32}",values["sn"]):
            messagebox.showwarning("设备编号","请读板或填写有效设备 SN。")
            return
        if mode in ("import","check","flash","offline") and re.fullmatch(r"CON|AUX|PRN|NUL|(?:COM|LPT)[1-9]",values["sn"]):
            messagebox.showwarning("设备编号","不能使用 Windows 保留文件名")
            return
        if mode in ("flash","check","import","offline"):
            task={"flash":"写入固件并激活，请确认已断开动力并备份。",
                  "check":"读取实板并激活。空白板将首次写入设备身份。",
                  "import":"使用本机已签名档案激活，无需插板，不写固件。",
                  "offline":"仅烧录和保存凭据，不联网、不激活，不可出货。"}[mode]
            site=values["site"] if mode!="offline" else "离线模式"
            if not messagebox.askokcancel("确认操作",f"{values['sn']}   {values['environment']}   {site}\n{task}"):return
        busy=True
        for w,_ in controls:w.configure(state="disabled")
        status.set("正在处理，请勿断电…")
        threading.Thread(target=worker,args=(mode,values),daemon=True).start()

    def new_site(event):
        if fields["site"].get()!=add:return
        fields["site"].set("")
        top=tk.Toplevel(root)
        top.title("新建游泳场馆")
        top.transient(root)
        top.grab_set()
        form={}
        for i,(key,title) in enumerate([("name","场馆名称"),("address","详细地址"),
                 ("latitude","纬度 WGS84"),("longitude","经度 WGS84"),("hours","营业时间（可选）")]):
            ttk.Label(top,text=title).grid(row=i,column=0,padx=10,pady=6,sticky="w")
            form[key]=ttk.Entry(top,width=38)
            form[key].grid(row=i,column=1,padx=12,pady=6)
        published=tk.BooleanVar()
        ttk.Checkbutton(top,text="在 App「附近」公开场馆位置",variable=published).grid(row=5,columnspan=2)
        def submit():
            data={k:w.get().strip() for k,w in form.items()}
            try:
                if not (data["name"] and data["address"] and -90<=float(data["latitude"])<=90
                        and -180<=float(data["longitude"])<=180):raise ValueError()
            except ValueError:
                messagebox.showerror("资料不完整","请输入名称、地址和有效经纬度。",parent=top)
                return
            data["published"]=published.get()
            top.destroy()
            start("create",data)
        ttk.Button(top,text="取消",command=top.destroy).grid(row=6,column=0,pady=12)
        ttk.Button(top,text="保存到服务器并选中",command=submit).grid(row=6,column=1,pady=12)
        form["name"].focus_set()
    choice.bind("<<ComboboxSelected>>",new_site)
    for i,(text,cmd) in enumerate([("读取主板","probe"),("烧录并激活","flash"),("实板验机并激活","check"),
                                    ("补登记并激活","import"),("查询设备状态","query"),("仅离线烧录","offline")]):
        button(panel,text,lambda cmd=cmd:start(cmd)).grid(row=i//3,column=i%3,padx=3,pady=3,sticky="ew")
        panel.columnconfigure(i%3,weight=1)
    button(panel,"生产记录",lambda:os.startfile(DATA)).grid(row=0,column=3,rowspan=2,padx=3,sticky="ns")
    def poll():
        nonlocal busy
        while not events.empty():
            kind,data=events.get()
            if kind=="fill":
                for k,v in data.items():
                    if fields[k].get()!=v:fields[k].set(v)
            elif kind=="venues":
                rows,selected=data
                venues.clear()
                for row in rows:
                    label=f"{row['name']} · {row['address']}  [{row['id']}]"
                    venues[label]=row["id"]
                choice["values"]=[add,*venues]
                fields["site"].set(next((name for name,key in venues.items() if key==selected),""))
            elif kind=="status":status.set(data)
            elif kind=="error":
                status.set("未完成 · 不可出货")
                messagebox.showerror("未完成",data)
            else:
                busy=False
                for w,state in controls:w.configure(state=state)
        root.after(100,poll)
    poll()
    if startup_error:
        status.set(startup_error)
    elif config:
        root.after(100,lambda:start("refresh"))
    root.protocol("WM_DELETE_WINDOW",lambda:None if busy else root.destroy())
    if "--self-test" in sys.argv:
        import paramiko
        assert paramiko.SSHClient
        assert protect(protect(b"test"),True)==b"test"
        assert all((BASE/name).exists() for _,name in BINS) and len(PIN)==182
        subprocess.run([str(BASE/"esptool.exe"),"version"],check=True,creationflags=subprocess.CREATE_NO_WINDOW)
        root.after(400,root.destroy)
    try:
        root.mainloop()
    finally:
        tunnel.close()


if __name__=="__main__":
    if "--self-test" in sys.argv:
        try: main()
        except Exception:
            import traceback
            (DATA.parent/"factory-test.log").write_text(traceback.format_exc(),encoding="utf8")
            sys.exit(1)
    else: main()
