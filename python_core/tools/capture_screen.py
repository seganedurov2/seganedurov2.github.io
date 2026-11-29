"""Capture a window the way a player sees it: whole window incl. caption.

Uses screen-grab of the window rect after bringing it to the foreground (the
window is ours, so nothing overlaps it). PrintWindow draws only the client
area and silently drops the DWM caption — which is why the dark title bar kept
looking blue in earlier shots.

Usage: python_core/tools/capture_screen.py [out.png]
"""
from __future__ import annotations

import ctypes
import os
import subprocess
import sys
import time
from ctypes import wintypes
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "python_core" / "src"
CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)


def find_python_window() -> int:
    user32 = ctypes.windll.user32
    found = {"hwnd": 0}

    @CALLBACK
    def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
        if not user32.IsWindowVisible(hwnd):
            return True
        cls = ctypes.create_unicode_buffer(64)
        user32.GetClassNameW(hwnd, cls, 64)
        if cls.value == "TkTopLevel":
            n = user32.GetWindowTextLengthW(hwnd)
            b = ctypes.create_unicode_buffer(n + 1)
            user32.GetWindowTextW(hwnd, b, n + 1)
            if "Python Core" in b.value:
                found["hwnd"] = int(hwnd)
                return False
        return True

    user32.EnumWindows(each, 0)
    return found["hwnd"]


def main() -> int:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "python_core" / "build" / "screen.png"
    env = dict(os.environ)
    env["PYTHONIOENCODING"] = "utf-8"
    driver = ROOT / "python_core" / "build" / "_driver.py"
    driver.write_text(
        "import sys\n"
        f"sys.path.insert(0, r'{SRC}')\n"
        "from emporium_core.gui import EmporiumApp\n"
        "app = EmporiumApp()\n"
        "app.mainloop()\n",
        encoding="utf-8",
    )
    proc = subprocess.Popen([sys.executable, str(driver)], cwd=str(ROOT), env=env)
    try:
        from PIL import ImageGrab  # type: ignore[import-not-found]

        hwnd = 0
        for _ in range(40):
            time.sleep(0.5)
            hwnd = find_python_window()
            if hwnd:
                break
        if not hwnd:
            print("window not found")
            return 1
        user32 = ctypes.windll.user32
        user32.ShowWindow(hwnd, 9)
        user32.SetForegroundWindow(hwnd)
        time.sleep(3.0)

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
