#!/usr/bin/env python3
"""Kiem chung goi cai dat Task Tracker Pro v1.0.0 tren VM Linux.

1. Guard setup.bat / cac file .bat (CRLF, :log, mau nguy hiem) - dung chung
   ham cua build_package.py.
2. Mo phong dung CommandLineToArgvW (thuat toan MSDN) tren cac dong lenh that
   trong setup.bat: chung minh bay %~dp0 tai hien dung khi SRCDIR chua cat
   backslash, va parse dung khi da cat.
3. Giai nen payload tu chinh file exe, doi chieu tung file voi cay nguon.
4. Core build 0 loi + SmokeTest 52/52 PASS.
5. Guard nguoc: xoa 1 file bat buoc khoi ban sao cay nguon -> build phai FAIL
   va neu dung ten file.

Chay: python3 verify_packaging.py  (tu thu muc packaging/)
"""
import importlib.util
import os
import re
import shutil
import struct
import subprocess
import sys
import tempfile

PKG = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.dirname(PKG)
RELEASES = os.path.join(PROJECT, "releases", "v1.0.0")
EXE = os.path.join(RELEASES, "CaiDat-TaskTrackerPro-v1.0.0.exe")
ZIP = os.path.join(RELEASES, "TaskTrackerPro-v1.0.0-portable.zip")
DOTNET = os.path.expanduser("~/dotnet8/dotnet")

spec = importlib.util.spec_from_file_location(
    "build_package", os.path.join(PKG, "build_package.py"))
bp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(bp)

FAILS = []


def check(name, ok, extra=""):
    print(("PASS  " if ok else "FAIL  ") + name + (f" — {extra}" if extra else ""))
    if not ok:
        FAILS.append(name)


# ---------- 2. Mo phong CommandLineToArgvW (thuat toan MSDN) ----------
def argv_parse(cmdline):
    """Tra ve list argv theo dung quy tac CommandLineToArgvW cua Microsoft."""
    argv = []
    i, n = 0, len(cmdline)
    while i < n:
        while i < n and cmdline[i] in " \t":
            i += 1
        if i >= n:
            break
        arg = []
        in_quotes = False
        while i < n:
            c = cmdline[i]
            if c == "\\":
                num = 0
                while i < n and cmdline[i] == "\\":
                    num += 1
                    i += 1
                if i < n and cmdline[i] == '"':
                    arg.extend("\\" * (num // 2))
                    if num % 2 == 0:
                        in_quotes = not in_quotes
                    else:
                        arg.append('"')
                    i += 1
                else:
                    arg.extend("\\" * num)
            elif c == '"':
                in_quotes = not in_quotes
                i += 1
            elif c in " \t" and not in_quotes:
                break
            else:
                arg.append(c)
                i += 1
        argv.append("".join(arg))
    return argv


def test_argv():
    # Bay that trong AGENTS.md: truyen thu muc ket thuc bang backslash, vd
    # --srcdir "%SRCDIR%" voi SRCDIR = %~dp0 chua cat -> doi so nhan duoc
    # ket thuc bang ky tu quote le, chuong trinh ngoai bao thieu file.
    raw_dir = r"C:\Users\Tran\AppData\Local\Temp\ttp_setup" + "\\"
    cmd_raw = f'program.exe --srcdir "{raw_dir}"'
    argv_raw = argv_parse(cmd_raw)
    broken = (len(argv_raw) < 3 or argv_raw[2] != raw_dir)
    check("Mo phong CommandLineToArgvW: bay %~dp0 tai hien dung",
          broken, f"argv={argv_raw} (doi so nhan duoc le quote, khac thu muc that)")
    # Sau khi cat backslash (nhu setup.bat lam o dau file), parse phai dung.
    trimmed = raw_dir[:-1]
    cmd_ok = (f'dotnet publish "{trimmed}\\code\\src\\TaskTrackerPro.Wpf\\'
              f'TaskTrackerPro.Wpf.csproj" -c Release')
    argv_ok = argv_parse(cmd_ok)
    expect = (trimmed + "\\code\\src\\TaskTrackerPro.Wpf\\"
              "TaskTrackerPro.Wpf.csproj")
    check("Mo phong CommandLineToArgvW: SRCDIR da cat parse dung",
          len(argv_ok) >= 3 and argv_ok[2] == expect, f"argv={argv_ok}")
    # Truong hop --srcdir "%SRCDIR%\." (cach truyen thu muc an toan)
    cmd_dot = f'program.exe --srcdir "{trimmed}\\."'
    argv_dot = argv_parse(cmd_dot)
    check("Mo phong CommandLineToArgvW: --srcdir voi backslash + cham an toan",
          argv_dot[2] == trimmed + "\\.", f"argv={argv_dot}")


# ---------- 3. Giai nen payload tu exe ----------
def extract_payload(exe_path, out_dir):
    data = open(exe_path, "rb").read()
    assert data[:2] == b"MZ" and data[-4:] == b"MVSX"
    off = struct.unpack("<Q", data[-12:-4])[0]
    assert data[off:off + 4] == b"MVS1"
    p = off + 4
    n = struct.unpack("<I", data[p:p + 4])[0]
    p += 4
    files = {}
    for _ in range(n):
        nl = struct.unpack("<I", data[p:p + 4])[0]
        p += 4
        name = data[p:p + nl].decode("utf-8")
        p += nl
        dl = struct.unpack("<Q", data[p:p + 8])[0]
        p += 8
        files[name] = data[p:p + dl]
        p += dl
    assert p + 12 == len(data)
    for name, blob in files.items():
        dest = os.path.join(out_dir, *name.split("\\"))
        os.makedirs(os.path.dirname(dest), exist_ok=True)
        open(dest, "wb").write(blob)
    return files


def test_extract():
    tmp = tempfile.mkdtemp(prefix="ttpro_verify_")
    try:
        files = extract_payload(EXE, tmp)
        # doi chieu voi cay nguon
        import hashlib
        missing, diff = [], []
        for arc, blob in files.items():
            if arc.startswith("code\\"):
                src = os.path.join(PROJECT, *arc.split("\\"))
            elif arc.startswith("nuget\\"):
                src = os.path.join(PKG, *arc.split("\\"))
            else:
                src = os.path.join(PKG, arc)
            if not os.path.isfile(src):
                missing.append(arc)
            elif hashlib.sha256(open(src, "rb").read()).hexdigest() != \
                    hashlib.sha256(blob).hexdigest():
                diff.append(arc)
        check("Giai nen payload tu exe: du file, dung hash",
              not missing and not diff,
              f"thieu={missing} sai-hash={diff} tong={len(files)} file")
        check("Payload co setup.bat + csproj + app.ico + nuget",
              all(k in files for k in (
                  "setup.bat",
                  "code\\src\\TaskTrackerPro.Wpf\\TaskTrackerPro.Wpf.csproj",
                  "code\\src\\TaskTrackerPro.Wpf\\app.ico",
                  "nuget\\microsoft.data.sqlite.8.0.11.nupkg")))
        # stub temp dir rieng
        exe_data = open(EXE, "rb").read()
        check("Stub temp dir rieng ttp_setup, khong con mvs_setup",
              exe_data.count(b"ttp_setup") == 1 and b"mvs_setup" not in exe_data)
        # portable zip doi chieu nhanh
        import zipfile
        with zipfile.ZipFile(ZIP) as z:
            names = z.namelist()
        check("Portable zip co Chay bat + code + nuget + huong dan",
              "Chay-TaskTrackerPro.bat" in names
              and any(n.startswith("code/src/TaskTrackerPro.Wpf/")
                      for n in names)
              and any(n.startswith("nuget/") for n in names)
              and "HUONG-DAN.md" in names, f"{len(names)} file")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def test_dotnet():
    r = subprocess.run(
        "dotnet build src/TaskTrackerPro.Core/TaskTrackerPro.Core.csproj -c Release",
        shell=True, capture_output=True, text=True, cwd=os.path.join(PROJECT, "code"),
        env={**os.environ, "DOTNET_ROOT": os.path.expanduser("~/dotnet8"),
             "PATH": os.path.expanduser("~/dotnet8") + ":" + os.environ["PATH"]})
    check("Core build 0 warning 0 error",
          r.returncode == 0 and "0 Warning(s)" in r.stdout and "0 Error(s)" in r.stdout,
          (r.stdout.strip().splitlines() or [""])[-1])
    r = subprocess.run(
        "dotnet run --project tests/SmokeTest -c Release",
        shell=True, capture_output=True, text=True, cwd=os.path.join(PROJECT, "code"),
        env={**os.environ, "DOTNET_ROOT": os.path.expanduser("~/dotnet8"),
             "PATH": os.path.expanduser("~/dotnet8") + ":" + os.environ["PATH"]})
    n_pass = r.stdout.count("PASS")
    check("SmokeTest 52/52 PASS", "TẤT CẢ PASS" in r.stdout and n_pass >= 52,
          f"dem PASS={n_pass}")


# ---------- 5. Guard nguoc ----------
def test_guard_negative():
    tmp = tempfile.mkdtemp(prefix="ttpro_guard_")
    try:
        fake_pkg = os.path.join(tmp, "packaging")
        shutil.copytree(PKG, fake_pkg, ignore=shutil.ignore_patterns(
            "stub_ttpro.exe", "__pycache__"))
        fake_project = tmp
        fake_code = os.path.join(tmp, "code")
        shutil.copytree(os.path.join(PROJECT, "code"), fake_code,
                        ignore=shutil.ignore_patterns("bin", "obj", ".vs"))
        os.remove(os.path.join(fake_code, "src", "TaskTrackerPro.Wpf", "app.ico"))
        try:
            bp.collect_payload(code_root=fake_code, pkg_root=fake_pkg,
                               project_root=fake_project)
            check("Guard nguoc: thieu app.ico thi build FAIL", False,
                  "collect chay qua duoc")
        except RuntimeError as e:
            check("Guard nguoc: thieu app.ico thi build FAIL va neu ten",
                  "app.ico" in str(e), str(e))
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def main():
    print("=== KIEM CHUNG GOI CAI DAT TASK TRACKER PRO v1.0.0 ===")
    print("--- 1. Guard file .bat ---")
    for bat, need_log in (("setup.bat", True), ("TaskTrackerPro.bat", False),
                          ("uninstall.bat", False),
                          ("Chay-TaskTrackerPro.bat", False)):
        try:
            bp.check_bat(os.path.join(PKG, bat), need_log=need_log)
            check(f"Guard {bat}", True)
        except RuntimeError as e:
            check(f"Guard {bat}", False, str(e))
    print("--- 2. Mo phong CommandLineToArgvW ---")
    test_argv()
    print("--- 3. Giai nen payload tu exe ---")
    for f in (EXE, ZIP):
        check(f"Tep ton tai: {os.path.basename(f)}", os.path.isfile(f),
              f"{os.path.getsize(f)/1e6:.1f} MB" if os.path.isfile(f) else "")
    test_extract()
    print("--- 4. Core build + SmokeTest ---")
    test_dotnet()
    print("--- 5. Guard nguoc ---")
    test_guard_negative()
    print()
    if FAILS:
        print(f"KIEM CHUNG: {len(FAILS)} FAIL: {FAILS}")
        return 1
    print("KIEM CHUNG: TAT CA PASS")
    return 0


if __name__ == "__main__":
    sys.exit(main())
