#!/usr/bin/env python3
"""Tao manifest NUL-delimited cho `github push-files` (xem snapshot-push.md).
Chay tu thu muc goc repo:  python3 packaging/make-push-manifest.py
Ghi ra /tmp/ttpro-push-manifest (ngoai source dir, dung cho --paths-file).

Loai tru:
- bin/, obj/, __pycache__/, nuget/, releases/, .git
- packaging/stub_ttpro.exe, packaging/setup.bat.DEPRECATED,
  packaging/build_package.py, packaging/verify_packaging.py (duong cu)
- code/src/TaskTrackerPro.Wpf/app.ico (nhi phan — push_files reject;
  workflow khoi phuc tu packaging/app.ico.b64)
- *.muse-github-snapshot-sync.json
"""
import os

SRC = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
OUT = '/tmp/ttpro-push-manifest'
EXCLUDE_FILES = {
    '.push-manifest',
    'packaging/stub_ttpro.exe',
    'packaging/setup.bat.DEPRECATED',
    'packaging/build_package.py',
    'packaging/verify_packaging.py',
    'code/src/TaskTrackerPro.Wpf/app.ico',
}
EXCLUDE_DIRS = {'bin', 'obj', '__pycache__', 'nuget', 'releases', '.git'}


def main():
    selected = []
    for root, dirs, files in os.walk(SRC):
        dirs[:] = sorted(d for d in dirs if d not in EXCLUDE_DIRS)
        for f in sorted(files):
            rel = os.path.relpath(os.path.join(root, f), SRC)
            if rel in EXCLUDE_FILES:
                continue
            if rel.endswith('.muse-github-snapshot-sync.json'):
                continue
            selected.append(rel)
    with open(OUT, 'wb') as fh:
        for rel in selected:
            fh.write(rel.encode('utf-8') + b'\x00')
    total = sum(os.path.getsize(os.path.join(SRC, r)) for r in selected)
    print(f'files: {len(selected)}, total bytes: {total}, manifest: {OUT}')


if __name__ == '__main__':
    main()
