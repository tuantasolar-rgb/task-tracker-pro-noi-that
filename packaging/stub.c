/* Stub tu giai nen cho bo cai dat Task Tracker Pro 3.0.0 (ban xay lai).
 * Bien dich tren runner Windows (MSVC):
 *   cl /O2 packaging\stub.c /Fe:packaging\stub.exe /link /SUBSYSTEM:WINDOWS
 * (zig cc -target x86_64-windows-gnu cung bien dich duoc, nhung runner dung MSVC
 *  co san de khoi tai them zig. Thu muc giai nen tam RIENG: tt3_setup.)
 * Dinh dang payload (noi vao cuoi file .exe):
 *   [4B "MVS1"][u32 so file]([u32 dai ten][ten][u64 dai data][data])...
 *   Footer 12B cuoi file: [u64 offset payload][4B "MVSX"]
 */
#include <windows.h>
#include <stdint.h>
#include <string.h>
#include <stdio.h>

static int read_exact(HANDLE h, void *buf, DWORD len) {
    DWORD got = 0, r = 0;
    char *p = (char *)buf;
    while (got < len) {
        if (!ReadFile(h, p + got, len - got, &r, NULL) || r == 0) return 0;
        got += r;
    }
    return 1;
}

static uint32_t read_u32(HANDLE h, int *ok) {
    uint32_t v = 0;
    *ok = read_exact(h, &v, 4);
    return v;
}

static uint64_t read_u64(HANDLE h, int *ok) {
    uint64_t v = 0;
    *ok = read_exact(h, &v, 8);
    return v;
}

int WINAPI WinMain(HINSTANCE hi, HINSTANCE hp, LPSTR cmd, int show) {
    (void)hi; (void)hp; (void)cmd; (void)show;
    char exePath[MAX_PATH];
    GetModuleFileNameA(NULL, exePath, MAX_PATH);

    HANDLE h = CreateFileA(exePath, GENERIC_READ, FILE_SHARE_READ,
                           NULL, OPEN_EXISTING, 0, NULL);
    if (h == INVALID_HANDLE_VALUE) {
        MessageBoxA(NULL, "Khong mo duoc file cai dat.", "Loi", MB_ICONERROR);
        return 1;
    }

    LARGE_INTEGER fsize;
    GetFileSizeEx(h, &fsize);
    if (fsize.QuadPart < 12) { CloseHandle(h); return 1; }

    /* doc footer */
    LARGE_INTEGER p;
    p.QuadPart = fsize.QuadPart - 12;
    SetFilePointerEx(h, p, NULL, FILE_BEGIN);
    char footer[12];
    DWORD r;
    if (!read_exact(h, footer, 12)) { CloseHandle(h); return 1; }
    if (memcmp(footer + 8, "MVSX", 4) != 0) {
        CloseHandle(h);
        MessageBoxA(NULL, "File cai dat bi hong (thieu du lieu). Hay tai lai.",
                    "Loi", MB_ICONERROR);
        return 1;
    }
    uint64_t payloadOff;
    memcpy(&payloadOff, footer, 8);

    /* thu muc giai nen */
    char tmp[MAX_PATH], outDir[MAX_PATH];
    GetTempPathA(MAX_PATH, tmp);
    snprintf(outDir, MAX_PATH, "%stt3_setup", tmp);
    CreateDirectoryA(outDir, NULL);

    /* giai nen payload */
    p.QuadPart = (LONGLONG)payloadOff;
    SetFilePointerEx(h, p, NULL, FILE_BEGIN);
    char magic[4];
    int ok;
    if (!read_exact(h, magic, 4) || memcmp(magic, "MVS1", 4) != 0) {
        CloseHandle(h);
        MessageBoxA(NULL, "Du lieu cai dat khong hop le.", "Loi", MB_ICONERROR);
        return 1;
    }
    uint32_t nfiles = read_u32(h, &ok);
    if (!ok || nfiles > 10000) { CloseHandle(h); return 1; }

    for (uint32_t i = 0; i < nfiles; i++) {
        uint32_t nl = read_u32(h, &ok);
        if (!ok || nl == 0 || nl > 512) { CloseHandle(h); return 1; }
        char name[513];
        if (!read_exact(h, name, nl)) { CloseHandle(h); return 1; }
        name[nl] = 0;
        /* chan path traversal */
        if (strstr(name, "..") || name[0] == '/' || name[0] == '\\'
            || (nl > 1 && name[1] == ':')) { CloseHandle(h); return 1; }

        uint64_t dl = read_u64(h, &ok);
        if (!ok || dl > (uint64_t)1 << 31) { CloseHandle(h); return 1; }

        char fpath[MAX_PATH * 2];
        snprintf(fpath, sizeof(fpath), "%s\\%s", outDir, name);
        /* tao thu muc cha */
        for (char *s = fpath + strlen(outDir) + 1; *s; s++) {
            if (*s == '\\' || *s == '/') {
                *s = 0;
                CreateDirectoryA(fpath, NULL);
                *s = '\\';
            }
        }
        HANDLE wh = CreateFileA(fpath, GENERIC_WRITE, 0, NULL,
                                CREATE_ALWAYS, 0, NULL);
        if (wh == INVALID_HANDLE_VALUE) { CloseHandle(h); return 1; }
        uint64_t left = dl;
        char buf[65536];
        while (left > 0) {
            DWORD chunk = left > sizeof(buf) ? sizeof(buf) : (DWORD)left;
            DWORD rr;
            if (!read_exact(h, buf, chunk)) { CloseHandle(wh); CloseHandle(h); return 1; }
            DWORD ww;
            WriteFile(wh, buf, chunk, &ww, NULL);
            left -= chunk;
        }
        CloseHandle(wh);
    }
    CloseHandle(h);

    /* chay setup.bat va doi */
    char batPath[MAX_PATH * 2], cmdLine[MAX_PATH * 2 + 16];
    snprintf(batPath, sizeof(batPath), "%s\\setup.bat", outDir);
    snprintf(cmdLine, sizeof(cmdLine), "cmd /c \"%s\"", batPath);
    STARTUPINFOA si;
    PROCESS_INFORMATION pi;
    ZeroMemory(&si, sizeof(si));
    si.cb = sizeof(si);
    ZeroMemory(&pi, sizeof(pi));
    if (!CreateProcessA(NULL, cmdLine, NULL, NULL, FALSE, 0,
                        NULL, outDir, &si, &pi)) {
        MessageBoxA(NULL, "Khong chay duoc trinh cai dat.", "Loi", MB_ICONERROR);
        return 1;
    }
    WaitForSingleObject(pi.hProcess, INFINITE);
    DWORD code = 0;
    GetExitCodeProcess(pi.hProcess, &code);
    CloseHandle(pi.hProcess);
    CloseHandle(pi.hThread);
    return (int)code;
}
