"""Lists top-level windows with their process image path (debug helper)."""
from __future__ import annotations

import ctypes
import subprocess
import time
from ctypes import wintypes
from pathlib import Path

EXE = Path(__file__).resolve().parents[1] / "dist" / "Emporium.exe"
CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)


def main() -> int:
    user32 = ctypes.windll.user32
    kernel32 = ctypes.windll.kernel32
    proc = subprocess.Popen([str(EXE)], cwd=str(EXE.parent))
    time.sleep(12)
    try:
        @CALLBACK
        def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
            if not user32.IsWindowVisible(hwnd):
                return True
            pid = wintypes.DWORD()
            user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
            path = ""
            handle = kernel32.OpenProcess(0x1000, False, pid.value)
            if handle:
                buffer = ctypes.create_unicode_buffer(1024)
                size = wintypes.DWORD(len(buffer))
                if kernel32.QueryFullProcessImageNameW(handle, 0, buffer, ctypes.byref(size)):
                    path = buffer.value
                kernel32.CloseHandle(handle)
            if "emporium" in path.lower() or "Emporium" in _title(user32, hwnd):
                cls = ctypes.create_unicode_buffer(256)
                user32.GetClassNameW(hwnd, cls, 256)
                print(int(hwnd), pid.value, cls.value, repr(_title(user32, hwnd)), "|", path)
            return True

        user32.EnumWindows(each, 0)
        print("launcher pid", proc.pid)
        return 0
    finally:
        subprocess.run(["taskkill", "/F", "/IM", "Emporium.exe"], capture_output=True)


def _title(user32, hwnd):  # type: ignore[no-untyped-def]
    n = user32.GetWindowTextLengthW(hwnd)
    b = ctypes.create_unicode_buffer(n + 1)
    user32.GetWindowTextW(hwnd, b, n + 1)
    return b.value


if __name__ == "__main__":
    raise SystemExit(main())
