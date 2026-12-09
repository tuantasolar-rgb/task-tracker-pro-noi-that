#!/usr/bin/env python3
"""Build CaiDat-TaskTrackerPro-v1.0.0.exe + TaskTrackerPro-v1.0.0-portable.zip.

- Patch stub.exe: temp dir mvs_setup -> ttp_setup (rieng, cung do dai 9).
- Payload suy ra tu duyet cay nguon code/ (khong giu danh sach tay) + cac file
  dong goi + goi NuGet sqlite kem san. Guard: thieu file bat buoc thi build
  FAIL va neu dung ten file.
- Footer 12B: [u64 payload_offset][4B "MVSX"] (nhu stub.c).
- Kiem chung: build_package.py tu verify cau truc exe sau khi build.

Chay: python3 build_package.py  (tu thu muc packaging/)
"""
import hashlib
import os
import re
import shutil
import struct
import sys
import zipfile

PKG = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(PKG)
CODE = os.path.join(PROJECT, "code")
RELEASES = os.path.join(PROJECT, "releases", "v1.0.0")
STUB_SRC = os.path.expanduser("~/workspace/installer-exe/stub.exe")
STUB = os.path.join(PKG, "stub_ttpro.exe")  # patched: temp dir ttp_setup
OUT_EXE = os.path.join(RELEASES, "CaiDat-TaskTrackerPro-v1.0.0.exe")
OUT_ZIP = os.path.join(RELEASES, "TaskTrackerPro-v1.0.0-portable.zip")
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
    "code\\TaskTrackerPro.sln",
    "code\\src\\TaskTrackerPro.Wpf\\TaskTrackerPro.Wpf.csproj",
    "code\\src\\TaskTrackerPro.Wpf\\app.ico",
    "code\\src\\TaskTrackerPro.Wpf\\App.xaml.cs",
    "code\\src\\TaskTrackerPro.Core\\TaskTrackerPro.Core.csproj",
    "code\\src\\TaskTrackerPro.Web\\wwwroot\\index.html",
    "code\\src\\TaskTrackerPro.Web\\wwwroot\\app.js",
    "nuget\\microsoft.data.sqlite.8.0.11.nupkg",
    "nuget\\microsoft.data.sqlite.core.8.0.11.nupkg",
    "nuget\\sqlitepclraw.bundle_e_sqlite3.2.1.6.nupkg",
    "nuget\\sqlitepclraw.core.2.1.6.nupkg",
    "nuget\\sqlitepclraw.lib.e_sqlite3.2.1.6.nupkg",
    "nuget\\sqlitepclraw.provider.e_sqlite3.2.1.6.nupkg",
    "nuget\\system.memory.4.5.3.nupkg",
]

SKIP_DIRS = {"bin", "obj", ".vs", "__pycache__"}


def fail(msg):
    raise RuntimeError(msg)


# ---------- guard setup.bat ----------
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
        if re.search(r'"%SRCDIR%"(?!\\)', l):
            fail(f"{path}:{i+1}: truyen thu muc SRCDIR tran: {l!r}")
        if re.search(r'xcopy\b[^"]*"%[^"]*\\"', l, re.IGNORECASE):
            fail(f"{path}:{i+1}: xcopy dich co backslash truoc quote dong: {l!r}")
    print(f"guard OK: {os.path.basename(path)}")


def patch_stub():
    with open(STUB_SRC, "rb") as f:
        data = f.read()
    if data[:2] != b"MZ":
        fail("stub goc khong phai PE")
    if data.count(b"mvs_setup") != 1:
        fail("khong tim thay dung 1 chuoi mvs_setup trong stub")
    data = data.replace(b"mvs_setup", b"ttp_setup")
    with open(STUB, "wb") as f:
        f.write(data)
    print(f"patched stub -> {STUB} (temp dir ttp_setup)")


def collect_payload(code_root=CODE, pkg_root=PKG, project_root=PROJECT):
    """Duyet cay nguon code/ + file dong goi. Tra ve [(arcname, src_path)]."""
    entries = []
    for name in ("setup.bat", "TaskTrackerPro.bat", "uninstall.bat",
                 "create_shortcuts.ps1", "version.txt", "HUONG-DAN.md"):
        src = os.path.join(pkg_root, name)
        if not os.path.isfile(src):
            fail(f"thieu file dong goi bat buoc: {src}")
        entries.append((name, src))
    for root, dirs, files in os.walk(code_root):
        dirs[:] = sorted(d for d in dirs if d not in SKIP_DIRS)
        for fn in sorted(files):
            src = os.path.join(root, fn)
            rel = os.path.relpath(src, project_root).replace(os.sep, "\\")
            entries.append((rel, src))
    for name in sorted(os.listdir(os.path.join(pkg_root, "nuget"))):
        if not name.endswith(".nupkg"):
            continue
        entries.append((f"nuget\\{name}",
                        os.path.join(pkg_root, "nuget", name)))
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
    patch_stub()
    with open(STUB, "rb") as f:
        stub = f.read()
    if stub.count(b"ttp_setup") != 1 or b"mvs_setup" in stub:
        fail("stub patch khong dung (ttp_setup)")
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


def build_portable_zip(entries):
    # Portable: code/ + nuget + Chay bat + huong dan (khong can setup.bat/stub).
    with zipfile.ZipFile(OUT_ZIP, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for arc, src in entries:
            if arc in ("setup.bat", "TaskTrackerPro.bat", "uninstall.bat",
                       "create_shortcuts.ps1"):
                continue
            z.write(src, arc.replace("\\", "/"))
        z.write(os.path.join(PKG, "Chay-TaskTrackerPro.bat"),
                "Chay-TaskTrackerPro.bat")
    total = os.path.getsize(OUT_ZIP)
    print(f"WROTE {OUT_ZIP} ({total/1e6:.1f} MB)")
    return total


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            h.update(chunk)
    return h.hexdigest()


def main():
    print(f"Task Tracker Pro v{VERSION} - build goi cai dat")
    for bat, need_log in (("setup.bat", True), ("TaskTrackerPro.bat", False),
                           ("uninstall.bat", False), ("Chay-TaskTrackerPro.bat", False)):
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
    build_portable_zip(entries)
    with open(os.path.join(RELEASES, "SHA256SUMS.txt"), "w", encoding="utf-8") as f:
        for path in (OUT_EXE, OUT_ZIP):
            f.write(f"{sha256(path)}  {os.path.basename(path)}\n")
    print("SHA256SUMS.txt written")
    print("BUILD XONG")


if __name__ == "__main__":
    try:
        main()
    except RuntimeError as e:
        print(f"BUILD FAIL: {e}", file=sys.stderr)
        sys.exit(1)
