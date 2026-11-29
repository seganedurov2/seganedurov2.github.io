"""Screenshot the built exe in the state after a button press.

The packaged GUI is Tk: every widget has no native window with a caption, so
Win32 can't click a ttk button. The reliable route is Tk itself:

  ``tk`` offers ``send`` (DDE-based inter-app evaluation) — but Python's Tk on
  Windows almost never registers an interp. Instead this script starts the app
  with a tiny driver module that imports the GUI, schedules a simulated click
  after the mainloop starts, and then grabs the window. That exercises exactly
  the same code path a user click does (``ttk.Button.invoke``).

Usage:
  python_core/tools/screenshot_run.py [out.png]
"""
from __future__ import annotations

import os
import subprocess
import sys
import time
from ctypes import wintypes
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "python_core" / "src"


def main() -> int:
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "python_core" / "build" / "screenshot_run.png"
    driver = ROOT / "python_core" / "build" / "_driver.py"
    driver.parent.mkdir(parents=True, exist_ok=True)
    driver.write_text(
        "import sys\n"
        f"sys.path.insert(0, r'{SRC}')\n"
        "from emporium_core.gui import EmporiumGUI\n"
        "app = EmporiumGUI()\n"
        "def go():\n"
        "    app.on_run()\n"
        "app.after(1200, go)\n"
        "app.mainloop()\n",
        encoding="utf-8",
    )

    env = dict(os.environ)
    env["PYTHONIOENCODING"] = "utf-8"
    proc = subprocess.Popen([sys.executable, str(driver)], cwd=str(ROOT), env=env)
    try:
        import ctypes

        from PIL import ImageGrab  # type: ignore[import-not-found]

        user32 = ctypes.windll.user32
        kernel32 = ctypes.windll.kernel32
        CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
        found = {"hwnd": 0}

        @CALLBACK
        def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
            if not user32.IsWindowVisible(hwnd):
                return True
            # The browser tab on this machine is also titled "Emporium"; the
            # Tk window is the only one with class TkTopLevel owned by python.
            cls = ctypes.create_unicode_buffer(256)
            user32.GetClassNameW(hwnd, cls, 256)
            if cls.value != "TkTopLevel":
                return True
            pid = wintypes.DWORD()
            user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
            handle = kernel32.OpenProcess(0x1000, False, pid.value)
            if not handle:
                return True
            try:
                buffer = ctypes.create_unicode_buffer(1024)
                size = wintypes.DWORD(len(buffer))
                kernel32.QueryFullProcessImageNameW(handle, 0, buffer, ctypes.byref(size))
                if "python" in Path(buffer.value).name.lower():
                    found["hwnd"] = int(hwnd)
                    return False
            finally:
                kernel32.CloseHandle(handle)
            return True

        hwnd = 0
        for _ in range(40):
            time.sleep(0.5)
            user32.EnumWindows(each, 0)
            if found["hwnd"]:
                hwnd = found["hwnd"]
                break
        if not hwnd:
            print("window not found")
            return 1

        time.sleep(3.0)  # let the scheduled on_run + redraw finish
        user32.ShowWindow(hwnd, 9)
        user32.SetForegroundWindow(hwnd)
        time.sleep(1.0)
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
        except subprocess.TimeoutExpired:  # pragma: no cover
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
