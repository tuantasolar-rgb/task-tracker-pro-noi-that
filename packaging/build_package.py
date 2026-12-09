#!/usr/bin/env python3
"""Build CaiDat-TaskTrackerPro-v3.0.0.exe (ban xay lai, stub + setup.bat).

Chay TREN RUNNER WINDOWS, tu thu muc goc cua repo (sau khi publish):
    dotnet publish code/src/TaskTrackerPro.Wpf/TaskTrackerPro.Wpf.csproj -c Release -r win-x64 --self-contained true -o publish
    cl /O2 packaging\\stub.c /Fe:packaging\\stub.exe /link /SUBSYSTEM:WINDOWS
    python packaging\\build_package.py

- Stub: build tu packaging/stub.c bang MSVC (cl co san tren runner).
  Thu muc giai nen tam RIENG: tt3_setup (9 ky tu, khong dung chung voi
  san pham khac). Kiem tra stub nhi phan chua dung 1 chuoi tt3_setup.
- Payload suy ra tu duyet thu muc publish/ (khong giu danh sach tay) + cac file
  dong goi. Guard: thieu file bat buoc thi build FAIL va neu dung ten file.
- Footer 12B: [u64 payload_offset][4B "MVSX"] (nhu stub.c).
- Kiem tra 3 noi ghi phien ban khop nhau: AppInfo.cs (Version), iss
  (MyAppVersion), version.txt — lech la FAIL.
- Kiem chung: tu verify cau truc exe sau khi build + doi chieu hash payload.
"""
import hashlib
import os
import re
import struct
import sys

PKG = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(PKG)
PUBLISH = os.path.join(PROJECT, "publish")
RELEASES = os.path.join(PROJECT, "releases", "v3.0.0")
STUB = os.path.join(PKG, "stub.exe")
OUT_EXE = os.path.join(RELEASES, "CaiDat-TaskTrackerPro-v3.0.0.exe")
VERSION = open(os.path.join(PKG, "version.txt"), encoding="utf-8").read().strip()

# File bat buoc phai co trong payload (ten arcname, duong dan tuyet doi trong
# stub dung backslash). Thieu bat ky file nao -> build FAIL va neu ten.
REQUIRED = [
    "setup.bat",
    "TaskTrackerPro.bat",
    "uninstall.bat",
    "create_shortcuts.ps1",
    "version.txt",
    "HUONG-DAN.md",
    "LICENSES.md",
    "app\\TaskTrackerPro.exe",
    "app\\TaskTrackerPro.dll",
]

SKIP_DIRS = {"bin", "obj", ".vs", "__pycache__"}


def fail(msg):
    raise RuntimeError(msg)


# ---------- guard setup.bat (chuẩn nhà, xem skill windows_installer_packaging) ----------
def check_bat(path, need_log=True):
    data = open(path, "rb").read()
    if re.search(rb"(?<!\r)\n", data):
        fail(f"{path}: co bare-LF (phai CRLF)")
    text = data.decode("utf-8")
    lines = text.split("\r\n")
    if need_log:
        # :log dung %* (khong chi %~1)
        log_start = next((i for i, l in enumerate(lines) if l.strip() == ":log"), None)
        if log_start is None:
            fail(f"{path}: khong tim thay nhan :log")
        log_end = next((i for i in range(log_start + 1, len(lines))
                        if lines[i].startswith(":")), len(lines))
        log_sec = lines[log_start:log_end]
        if not any("%*" in l for l in log_sec):
            fail(f"{path}: :log khong dung %*")
        # :log khong co khoi ngoac don
        for l in log_sec:
            if "(" in l or ")" in l:
                fail(f"{path}: :log chua dau ngoac: {l!r}")
        # chuoi log khong chua ngoac don
        for i, l in enumerate(lines):
            s = l.strip()
            if s.startswith("REM"):
                continue
            m = re.search(r'call :log "(.*)"', l)
            if m and ("(" in m.group(1) or ")" in m.group(1)):
                fail(f"{path}:{i+1}: chuoi log chua ngoac: {l!r}")
    # cat backslash cuoi SRCDIR ngay dau (chi setup.bat dung SRCDIR)
    if need_log and not any('if "%SRCDIR:~-1%"=="\\"' in l for l in lines):
        fail(f"{path}: thieu dong cat backslash cuoi SRCDIR")
    # mau nguy hiem (bo qua dong REM): truyen thu muc tran cho chuong trinh ngoai
    for i, l in enumerate(lines):
        s = l.strip()
        if s.startswith("REM"):
            continue
        if re.search(r'"%SRCDIR%"(?!\\\\)', l):
            fail(f"{path}:{i+1}: truyen thu muc SRCDIR tran: {l!r}")
        if re.search(r'xcopy\b[^"]*"%[^"]*\\\\"', l, re.IGNORECASE):
            fail(f"{path}:{i+1}: xcopy dich co backslash truoc quote dong: {l!r}")
    print(f"guard OK: {os.path.basename(path)}")


def check_version_sync():
    """3 noi ghi phien ban phai khop: AppInfo.cs, iss, version.txt."""
    core = os.path.join(PROJECT, "code", "src", "TaskTrackerPro.Core", "AppInfo.cs")
    text = open(core, encoding="utf-8").read()
    m = re.search(r'Version\s*=\s*"([^"]+)"', text)
    if not m or m.group(1) != VERSION:
        fail(f"AppInfo.Version ({m.group(1) if m else '?'}) khac version.txt ({VERSION})")
    iss = open(os.path.join(PKG, "TaskTrackerPro.iss"), encoding="utf-8").read()
    m2 = re.search(r'#define MyAppVersion\s*"([^"]+)"', iss)
    if not m2 or m2.group(1) != VERSION:
        fail(f"iss MyAppVersion ({m2.group(1) if m2 else '?'}) khac version.txt ({VERSION})")
    m3 = re.search(r'VersionInfoVersion=([0-9.]+)', iss)
    if not m3 or m3.group(1) != VERSION + ".0":
        fail(f"iss VersionInfoVersion ({m3.group(1) if m3 else '?'}) khac {VERSION}.0")
    print(f"version sync OK: {VERSION}")


def check_stub():
    if not os.path.isfile(STUB):
        fail(f"thieu stub da build: {STUB} (build truoc: cl /O2 packaging\\stub.c /Fe:packaging\\stub.exe /link /SUBSYSTEM:WINDOWS)")
    with open(STUB, "rb") as f:
        data = f.read()
    if data[:2] != b"MZ":
        fail("stub khong phai PE")
    if data.count(b"tt3_setup") != 1:
        fail(f"stub phai chua dung 1 chuoi tt3_setup, thay {data.count(b'tt3_setup')}")
    if b"mvs_setup" in data:
        fail("stub van chua chuoi mvs_setup cu (thu muc tam dung chung)")
    print("stub OK: temp dir tt3_setup, PE hop le")


def collect_payload(publish_root=PUBLISH, pkg_root=PKG):
    """Duyet publish/ + file dong goi. Tra ve [(arcname, src_path)]."""
    entries = []
    for name in ("setup.bat", "TaskTrackerPro.bat", "uninstall.bat",
                 "create_shortcuts.ps1", "version.txt", "HUONG-DAN.md"):
        src = os.path.join(pkg_root, name)
        if not os.path.isfile(src):
            fail(f"thieu file dong goi bat buoc: {src}")
        entries.append((name, src))
    entries.append(("LICENSES.md", os.path.join(PROJECT, "docs", "LICENSES.md")))
    if not os.path.isdir(publish_root):
        fail(f"thieu thu muc publish: {publish_root} (dotnet publish truoc)")
    for root, dirs, files in os.walk(publish_root):
        dirs[:] = sorted(d for d in dirs if d not in SKIP_DIRS)
        for fn in sorted(files):
            src = os.path.join(root, fn)
            rel = os.path.relpath(src, publish_root).replace(os.sep, "\\")
            entries.append((f"app\\{rel}", src))
    # guard: du file bat buoc
    have = {arc for arc, _ in entries}
    for req in REQUIRED:
        if req not in have:
            fail(f"thieu file bat buoc trong payload: {req}")
    # guard: arcname an toan
    for arc, _ in entries:
        if ".." in arc or arc.startswith(("\\", "/")) or len(arc) > 200:
            fail(f"unsafe arcname: {arc}")
    return entries


def build_exe(entries):
    with open(STUB, "rb") as f:
        stub = f.read()
    payload = bytearray()
    payload += b"MVS1"
    payload += struct.pack("<I", len(entries))
    total_raw = 0
    for arc, src in entries:
        name_b = arc.encode("utf-8")
        data = open(src, "rb").read()
        total_raw += len(data)
        payload += struct.pack("<I", len(name_b))
        payload += name_b
        payload += struct.pack("<Q", len(data))
        payload += data
    payload_off = len(stub)
    footer = struct.pack("<Q", payload_off) + b"MVSX"
    os.makedirs(RELEASES, exist_ok=True)
    with open(OUT_EXE, "wb") as f:
        f.write(stub)
        f.write(payload)
        f.write(footer)
    total = os.path.getsize(OUT_EXE)
    print(f"WROTE {OUT_EXE} ({total/1e6:.1f} MB; stub={len(stub)}, "
          f"payload={len(payload)/1e6:.1f} MB, raw={total_raw/1e6:.1f} MB)")
    return total


def verify_exe():
    data = open(OUT_EXE, "rb").read()
    assert data[:2] == b"MZ", "not a PE"
    assert data[-4:] == b"MVSX", "bad footer magic"
    payload_off = struct.unpack("<Q", data[-12:-4])[0]
    assert data[payload_off:payload_off + 4] == b"MVS1", "bad payload magic"
    p = payload_off + 4
    n = struct.unpack("<I", data[p:p + 4])[0]
    p += 4
    names = []
    blobs = {}
    for _ in range(n):
        nl = struct.unpack("<I", data[p:p + 4])[0]
        p += 4
        name = data[p:p + nl].decode("utf-8")
        p += nl
        dl = struct.unpack("<Q", data[p:p + 8])[0]
        p += 8
        blobs[name] = data[p:p + dl]
        p += dl
        names.append(name)
    assert p + 12 == len(data), f"trailing bytes mismatch: {p+12} vs {len(data)}"
    for req in REQUIRED:
        assert req in names, f"MISSING in payload: {req}"
    print(f"VERIFY OK: {n} files, payload parses cleanly, du {len(REQUIRED)} file bat buoc")
    return blobs


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    print(f"Task Tracker Pro v{VERSION} - build goi cai dat (stub + setup.bat)")
    check_version_sync()
    check_stub()
    for bat, need_log in (("setup.bat", True), ("TaskTrackerPro.bat", False),
                           ("uninstall.bat", False)):
        check_bat(os.path.join(PKG, bat), need_log=need_log)
    entries = collect_payload()
    print(f"payload files: {len(entries)}")
    build_exe(entries)
    blobs = verify_exe()
    # doi chieu hash payload voi nguon (chong drift)
    src_map = dict(entries)
    for arc, blob in blobs.items():
        h1 = hashlib.sha256(blob).hexdigest()
        h2 = sha256(src_map[arc])
        assert h1 == h2, f"hash khac nhau: {arc}"
    print("payload hash khop 100% voi nguon")
    with open(os.path.join(RELEASES, "SHA256SUMS.txt"), "w", encoding="utf-8") as f:
        f.write(f"{sha256(OUT_EXE)}  {os.path.basename(OUT_EXE)}\n")
    print("SHA256SUMS.txt written")
    print("BUILD XONG")


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as e:
        print(f"BUILD FAIL: {e}", file=sys.stderr)
        sys.exit(1)
