"""Screenshot a Tk window by content, not by screen coordinates.

``ImageGrab.grab(bbox=...)`` copies the *screen*, so any window on top (in this
case the browser showing the web build) ends up in the picture. ``PrintWindow``
asks the target window to paint itself into a memory DC, which is what we want.

Usage:
  python_core/tools/capture_window.py <exe-or-python> [--run] [out.png]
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
PW_RENDERFULLCONTENT = 0x00000002

TAB_ORDER = ["dashboard", "finances", "meta", "wasteland", "bondage_arena", "caravans", "hospital", "staff", "buildings", "salon", "regions"]


def _tab_name(index: int) -> str:
    return TAB_ORDER[index % len(TAB_ORDER)]


class BITMAPINFOHEADER(ctypes.Structure):
    _fields_ = [
        ("biSize", wintypes.DWORD),
        ("biWidth", wintypes.LONG),
        ("biHeight", wintypes.LONG),
        ("biPlanes", wintypes.WORD),
        ("biBitCount", wintypes.WORD),
        ("biCompression", wintypes.DWORD),
        ("biSizeImage", wintypes.DWORD),
        ("biXPelsPerMeter", wintypes.LONG),
        ("biYPelsPerMeter", wintypes.LONG),
        ("biClrUsed", wintypes.DWORD),
        ("biClrImportant", wintypes.DWORD),
    ]


def capture(hwnd: int, out: Path) -> int:
    from PIL import Image  # type: ignore[import-not-found]

    user32 = ctypes.windll.user32
    gdi32 = ctypes.windll.gdi32
    rect = wintypes.RECT()
    user32.GetClientRect(hwnd, ctypes.byref(rect))
    width, height = rect.right - rect.left, rect.bottom - rect.top
    if width <= 0 or height <= 0:
        print(f"empty client area {width}x{height}")
        return 1

    hdc_window = user32.GetDC(hwnd)
    hdc = gdi32.CreateCompatibleDC(hdc_window)
    bitmap = gdi32.CreateCompatibleBitmap(hdc_window, width, height)
    gdi32.SelectObject(hdc, bitmap)

    ok = user32.PrintWindow(hwnd, hdc, PW_RENDERFULLCONTENT)
    if not ok:
        ok = user32.PrintWindow(hwnd, hdc, 0)

    header = BITMAPINFOHEADER()
    header.biSize = ctypes.sizeof(BITMAPINFOHEADER)
    header.biWidth = width
    header.biHeight = -height  # top-down
    header.biPlanes = 1
    header.biBitCount = 32
    header.biCompression = 0  # BI_RGB

    buffer = ctypes.create_string_buffer(width * height * 4)
    gdi32.GetDIBits(hdc, bitmap, 0, height, buffer, ctypes.byref(header), 0)

    image = Image.frombuffer("RGBA", (width, height), buffer, "raw", "BGRA", 0, 1).convert("RGB")
    out.parent.mkdir(parents=True, exist_ok=True)
    image.save(out)

    gdi32.DeleteObject(bitmap)
    gdi32.DeleteDC(hdc)
    user32.ReleaseDC(hwnd, hdc_window)
    print(f"saved {out} ({width}x{height}, PrintWindow={bool(ok)})")
    return 0


def find_python_window(allow_exe: bool = False) -> int:
    """The Tk window owned by our python process (or by Emporium.exe)."""
    user32 = ctypes.windll.user32
    kernel32 = ctypes.windll.kernel32
    found = {"hwnd": 0}

    @CALLBACK
    def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
        if not user32.IsWindowVisible(hwnd):
            return True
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
            name = Path(buffer.value).name.lower()
            if "python" in name or (allow_exe and name == "emporium.exe"):
                found["hwnd"] = int(hwnd)
                return False
        finally:
            kernel32.CloseHandle(handle)
        return True

    user32.EnumWindows(each, 0)
    return found["hwnd"]


def main() -> int:
    args = [a for a in sys.argv[1:] if not a.startswith("--") and not a.startswith("tab=")]
    run = "--run" in sys.argv
    out = Path(args[0]) if args else ROOT / "python_core" / "build" / "window.png"

    env = dict(os.environ)
    env["PYTHONIOENCODING"] = "utf-8"
    if run:
        driver = ROOT / "python_core" / "build" / "_driver.py"
        driver.parent.mkdir(parents=True, exist_ok=True)
        tab = next((a[4:] for a in sys.argv[1:] if a.startswith("tab=")), "0")
        driver.write_text(
            "import sys\n"
            f"sys.path.insert(0, r'{SRC}')\n"
            "from emporium_core.gui import EmporiumApp\n"
            "app = EmporiumApp()\n"
            "def go():\n"
            "    pass\n"
            f"    app.select_tab('{_tab_name(int(tab))}')\n"
            "    app.update_idletasks()\n"
            "    app.after(300, app.update_idletasks)\n"
            "app.after(900, go)\n"
            "app.mainloop()\n",
            encoding="utf-8",
        )
        command = [sys.executable, str(driver)]
    else:
        command = [str(ROOT / "python_core" / "dist" / "Emporium.exe")]

    proc = subprocess.Popen(command, cwd=str(ROOT), env=env)
    try:
        hwnd = 0
        for _ in range(60):
            time.sleep(0.5)
            hwnd = find_python_window(allow_exe=not run)
            if hwnd:
                break
        if not hwnd:
            print("window not found")
            return 1
        time.sleep(3.0)  # startup / scheduled run + repaint
        return capture(hwnd, out)
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:  # pragma: no cover
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
