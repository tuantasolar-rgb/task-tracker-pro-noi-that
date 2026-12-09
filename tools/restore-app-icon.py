#!/usr/bin/env python3
"""Khoi phuc app.ico tu packaging/app.ico.b64 (nhu buoc CI).

app.ico la file nhi phan, khong day qua API duoc nen luu dang base64.
Chay tu thu muc goc cua ban lam viec (rebuild):
    python3 tools/restore-app-icon.py
"""
import base64
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
B64 = os.path.join(ROOT, "packaging", "app.ico.b64")
OUT = os.path.join(ROOT, "code", "src", "TaskTrackerPro.Wpf", "app.ico")

data = base64.b64decode(open(B64, encoding="utf-8").read().strip())
if data[:4] != bytes([0, 0, 1, 0]):
    print("app.ico khong dung dinh dang ICO (magic bytes sai)", file=sys.stderr)
    sys.exit(1)
os.makedirs(os.path.dirname(OUT), exist_ok=True)
with open(OUT, "wb") as f:
    f.write(data)
print(f"app.ico OK: {len(data)} byte -> {OUT}")
