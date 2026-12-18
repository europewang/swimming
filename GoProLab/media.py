"""Independent Wi-Fi-only media test. Run on the client connected to GoPro."""
import argparse
import hashlib
import json
import re
import sys
import time
from pathlib import Path
from urllib.request import ProxyHandler, build_opener

BASE = "http://10.5.5.9:8080"
http = build_opener(ProxyHandler({}))


def list_movies():
    with http.open(BASE + "/gopro/media/list", timeout=12) as response:
        entries = json.load(response)["media"]
    movies = []
    for folder in entries:
        for file in folder["fs"]:
            path = folder["d"] + "/" + file["n"]
            if re.fullmatch(r"[a-zA-Z0-9_-]+/[a-zA-Z0-9_-]+\.mp4", path, re.I):
                movies.append(path)
    return movies


def download(movie):
    dest = Path("downloads") / movie
    dest.parent.mkdir(parents=True, exist_ok=True)
    if dest.exists():
        raise FileExistsError(dest)
    temp = dest.with_suffix(".mp4.part")
    start = time.monotonic()
    with http.open(BASE + "/videos/DCIM/" + movie, timeout=20) as response:
        if response.status != 200:
            raise ValueError(f"HTTP {response.status}")
        expected = int(response.headers["Content-Length"])
        with temp.open("xb") as out:
            try:
                while chunk := response.read(1024 * 512):
                    out.write(chunk)
                if not expected or out.tell() != expected:
                    raise ValueError("文件长度不符")
            except BaseException:
                out.close()
                temp.unlink(missing_ok=True)
                raise
    with temp.open("rb") as downloaded:
        digest = hashlib.file_digest(downloaded, "sha256").hexdigest()
    temp.rename(dest)
    seconds = time.monotonic() - start
    print("Local SHA-256:", digest)
    print(f"{dest}  {seconds:.2f} 秒  {expected / seconds / 1e6:.2f} MB/s")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--get", help="完整相对路径，例如 100GOPRO/GX010001.MP4")
    args = parser.parse_args()
    movies = list_movies()
    print(f"相机返回 {len(movies)} 个 MP4 文件")
    if args.get:
        if args.get not in movies:
            raise ValueError("指定视频未出现在列表中")
        download(args.get)
    else:
        for movie in movies:
            print(movie)


if __name__ == "__main__":
    try:
        main()
    except Exception as exc:
        sys.exit(f"{type(exc).__name__}: {exc}")
