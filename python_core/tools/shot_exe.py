"""Launch the built exe and screenshot it (whole window, incl. our title bar).

The window is ours and borderless (``overrideredirect``), so a screen grab of
its rect shows exactly what a player sees.

Usage: python_core/tools/shot_exe.py [out.png]
"""
from __future__ import annotations

import ctypes
import subprocess
import sys
import time
from ctypes import wintypes
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
EXE = ROOT / "python_core" / "dist" / "Emporium.exe"
CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)


def _image_path(user32, kernel32, hwnd):  # type: ignore[no-untyped-def]
    pid = wintypes.DWORD()
    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
    handle = kernel32.OpenProcess(0x1000, False, pid.value) if pid.value else None
    if not handle:
        return ""
    try:
        buffer = ctypes.create_unicode_buffer(1024)
        size = wintypes.DWORD(len(buffer))
        kernel32.QueryFullProcessImageNameW(handle, 0, buffer, ctypes.byref(size))
        return buffer.value
    finally:
        kernel32.CloseHandle(handle)


def find_window():
    """Top-level window owned by dist\\Emporium.exe (borderless, so any class)."""
    user32 = ctypes.windll.user32
    kernel32 = ctypes.windll.kernel32
    found = {"hwnd": 0}

    @CALLBACK
    def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
        if not user32.IsWindowVisible(hwnd):
            return True
        path = _image_path(user32, kernel32, hwnd).replace("/", "\\").lower()
        if path.endswith("\\dist\\emporium.exe"):
            rect = wintypes.RECT()
            user32.GetWindowRect(hwnd, ctypes.byref(rect))
            if rect.right - rect.left > 400:  # the real window, not a splash
                found["hwnd"] = int(hwnd)
                return False
        return True

    user32.EnumWindows(each, 0)
    return found["hwnd"]


def main() -> int:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "python_core" / "build" / "exe.png"
    if not EXE.is_file():
        print(f"missing {EXE}")
        return 1
    from PIL import ImageGrab  # type: ignore[import-not-found]

    proc = subprocess.Popen([str(EXE)], cwd=str(EXE.parent))
    try:
        hwnd = 0
        for _ in range(60):
            time.sleep(0.5)
            hwnd = find_window()
            if hwnd:
                break
        if not hwnd:
            print("window not found")
            return 1
        user32 = ctypes.windll.user32
        user32.ShowWindow(hwnd, 9)
        user32.SetForegroundWindow(hwnd)
        time.sleep(3.5)
        rect = wintypes.RECT()
        user32.GetWindowRect(hwnd, ctypes.byref(rect))
        image = ImageGrab.grab(bbox=(rect.left, rect.top, rect.right, rect.bottom))
        out.parent.mkdir(parents=True, exist_ok=True)
        image.save(out)
        print(f"saved {out} ({image.width}x{image.height})")
        return 0
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
