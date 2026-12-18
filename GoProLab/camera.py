"""Open GoPro BLE controller. The PC never joins the camera's Wi-Fi."""
import argparse
import asyncio
import sys
import socket

from bleak import BleakClient, BleakScanner


def uuid(code):
    return f"b5f9{code}-aa8d-11e3-9046-0002a5d5c51b"


async def find_camera(target, timeout):
    found = {}

    def on_device(device, adv):
        name = adv.local_name or device.name or ""
        if not any(s.startswith("0000fea6-") for s in adv.service_uuids) and not name.lower().startswith("gopro"):
            return
        if target and target.casefold() not in (device.address.casefold(), name.casefold()):
            return
        if device.address not in found:
            print(f"发现 {name}  {device.address}  {adv.rssi} dBm", flush=True)
        found[device.address] = device

    async with BleakScanner(on_device):
        for _ in range(timeout):
            await asyncio.sleep(1)
            if target and found:
                break
    if not found:
        raise RuntimeError("未发现目标。请靠近电脑，进入相机的连接设备 / GoPro Quik App 配对页。")
    if len(found) != 1:
        raise RuntimeError("附近有多台相机，请用 --target 指定名称或地址。")
    return next(iter(found.values()))


async def command(client, code, value):
    responses = asyncio.Queue()

    def receive(_, data):
        if len(data) >= 3 and data[1] == code:
            responses.put_nowait(data[2])

    await client.start_notify(uuid("0073"), receive)
    try:
        await client.write_gatt_char(uuid("0072"), bytes([3, code, 1, value]), response=True)
        status = await asyncio.wait_for(responses.get(), 10)
        if status:
            raise RuntimeError(f"Command {code:#x} rejected: {status}")
    finally:
        await client.stop_notify(uuid("0073"))


async def open_ap(client):
    await command(client, 0x17, 1)
    print("Wi-Fi enable command accepted.")
    if args.show_password:
        if not sys.stdout.isatty():
            raise RuntimeError("仅允许在本机交互终端显示密码")
        secret = await client.read_gatt_char(uuid("0003"))
        print("本机查看，请勿分享或截图：", secret.decode().rstrip(chr(0)))
    print("手机可关闭蓝牙，连接相机 Wi-Fi 后打开 http://10.5.5.9:8080/gopro/media/list")
    print("按 Ctrl+C 断开电脑蓝牙。请在相机上确认热点状态。", flush=True)
    for _ in range(args.hold):
        if not client.is_connected:
            raise RuntimeError("蓝牙连接已断开")
        await asyncio.sleep(1)


async def main():
    if args.mode == "watch":
        await watch()
        return
    device = await find_camera(args.target, args.timeout)
    if args.mode == "scan":
        return
    for attempt in range(args.retries + 1):
        try:
            await session(device)
            return
        except Exception:
            if attempt >= args.retries or args.mode in ("start", "stop", "wifi-off"):
                raise
            print("Retrying the same camera in 3 seconds.", flush=True)
            await asyncio.sleep(3)
            device = await find_camera(device.address, args.timeout)


async def watch():
    while True:
        try:
            device = await find_camera(args.target, args.timeout)
            async with BleakClient(device, pair=True, timeout=45, winrt={"use_cached_services": False}) as client:
                ssid = await client.read_gatt_char(uuid("0002"))
                await command(client, 0x17, 1)
                print("Connected. Wi-Fi enabled:", ssid.decode().rstrip(chr(0)), flush=True)
                while client.is_connected:
                    await asyncio.sleep(1)
                print("Disconnected. Waiting for the same camera.", flush=True)
        except Exception as exc:
            print(f"Waiting: {type(exc).__name__}: {exc}", flush=True)
        await asyncio.sleep(5)


async def session(device):
    async with BleakClient(device, pair=True, timeout=45, winrt={"use_cached_services": False}) as client:
        ssid = await client.read_gatt_char(uuid("0002"))
        print("蓝牙连接成功，已读取相机热点名称：", ssid.decode().rstrip(chr(0)), flush=True)
        if args.mode == "wifi":
            await open_ap(client)
        elif args.mode == "wifi-off":
            await command(client, 0x17, 0)
            print("Wi-Fi disable command accepted.")
        elif args.mode in ("start", "stop"):
            await command(client, 0x01, int(args.mode == "start"))
            print("Shutter command accepted. Check recording state on the camera.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("mode", choices=["scan", "pair", "wifi", "wifi-off", "start", "stop", "watch"], default="scan", nargs="?")
    parser.add_argument("--target")
    parser.add_argument("--retries", type=int, default=2)
    parser.add_argument("--timeout", type=int, default=12)
    parser.add_argument("--hold", type=int, default=180)
    parser.add_argument("--show-password", action="store_true")
    args = parser.parse_args()
    if args.mode == "watch" and not args.target:
        parser.error("watch requires --target with your paired camera address")
    if args.timeout <= 0 or args.hold < 0 or not 0 <= args.retries <= 10:
        parser.error("timeout > 0, hold >= 0, retries between 0 and 10 required")
    instance = None
    if args.mode != "scan":
        instance = socket.socket()
        if sys.platform == "win32":
            instance.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        try:
            instance.bind(("127.0.0.1", 48763))
        except OSError:
            sys.exit("Another GoProLab controller is running. Close it before starting this one.")
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        print("已结束")
    except Exception as exc:
        sys.exit(f"{type(exc).__name__}: {exc}")
