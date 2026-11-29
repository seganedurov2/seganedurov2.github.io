"""Launches the built Emporium.exe, drives the GUI and saves screenshots.

Usage:  python_core/tools/screenshot_exe.py [out.png] [--run]

Exit codes: 0 ok, 1 window not found, 2 no PIL.

Why the window is found by process *name path* and not by title: the browser
open on this machine shows the web build with the same "Emporium" title, and on
the first attempts it was that window which got photographed.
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
EXE = ROOT / "python_core" / "dist" / "Emporium.exe"
CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)

WM_CHAR = 0x0102
WM_KEYDOWN = 0x0100
WM_KEYUP = 0x0101
VK_RETURN = 0x0D
BM_CLICK = 0x00F5
PROCESS_QUERY_LIMITED_INFORMATION = 0x1000


def text_of(user32, hwnd):  # type: ignore[no-untyped-def]
    length = user32.GetWindowTextLengthW(hwnd)
    buffer = ctypes.create_unicode_buffer(length + 1)
    user32.GetWindowTextW(hwnd, buffer, length + 1)
    return buffer.value


def class_of(user32, hwnd):  # type: ignore[no-untyped-def]
    buffer = ctypes.create_unicode_buffer(256)
    user32.GetClassNameW(hwnd, buffer, 256)
    return buffer.value


def image_path_of(user32, kernel32, hwnd):  # type: ignore[no-untyped-def]
    pid = wintypes.DWORD()
    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
    if not pid.value:
        return ""
    handle = kernel32.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, False, pid.value)
    if not handle:
        return ""
    try:
        buffer = ctypes.create_unicode_buffer(1024)
        size = wintypes.DWORD(len(buffer))
        if kernel32.QueryFullProcessImageNameW(handle, 0, buffer, ctypes.byref(size)):
            return buffer.value
    finally:
        kernel32.CloseHandle(handle)
    return ""


def is_our_window(user32, kernel32, hwnd) -> bool:  # type: ignore[no-untyped-def]
    if not user32.IsWindowVisible(hwnd):
        return False
    path = image_path_of(user32, kernel32, hwnd).replace("/", "\\").lower()
    return path.endswith("\\dist\\emporium.exe")


def find_window():  # type: ignore[no-untyped-def]
    """The main window that belongs to ``python_core/dist/Emporium.exe``."""
    user32 = ctypes.windll.user32
    kernel32 = ctypes.windll.kernel32
    found = {"hwnd": 0}

    @CALLBACK
    def each(hwnd, _lparam):  # type: ignore[no-untyped-def]
        if not is_our_window(user32, kernel32, hwnd):
            return True
        if class_of(user32, hwnd) == "TkTopLevel" and text_of(user32, hwnd):
            found["hwnd"] = int(hwnd)
            return False
        return True

    user32.EnumWindows(each, 0)
    return found["hwnd"]


def click_button(window: int, label: str) -> bool:
    """Clicks our button by Tk widget path.

    Tk creates a native ``Button`` window per ttk button; when it has no text
    (ttk paints the label on the parent canvas), the label is matched by
    enumerating the typed children in creation order. ``Button 1`` is
    ``Запустить`` in the form bar (see ``EmporiumGUI._build_form``).
    """
    user32 = ctypes.windll.user32
    buttons = {"ids": []}

    @CALLBACK
    def each(child, _lparam):  # type: ignore[no-untyped-def]
        if class_of(user32, child) == "Button":
            buttons["ids"].append(int(child))
        return True

    user32.EnumChildWindows(window, each, 0)
    for hwnd in buttons["ids"]:
        if text_of(user32, hwnd).strip() == label:
            user32.SendMessageW(hwnd, BM_CLICK, 0, 0)
            return True
    return False


def press_enter(window: int) -> None:
    """Fallback: the seed entry runs the simulation on Return."""
    user32 = ctypes.windll.user32
    user32.SetForegroundWindow(window)
    time.sleep(0.5)
    for _ in range(2):
        user32.PostMessageW(window, WM_KEYDOWN, VK_RETURN, 0x001C0001)
        user32.PostMessageW(window, WM_KEYUP, VK_RETURN, 0xC01C0001)
        user32.PostMessageW(window, WM_CHAR, 0x000D, 0x001C0001)
        time.sleep(0.3)


def snapshot(window: int, out: Path) -> int:
    from PIL import ImageGrab  # type: ignore[import-not-found]

    user32 = ctypes.windll.user32
    rect = wintypes.RECT()
    user32.GetWindowRect(window, ctypes.byref(rect))
    image = ImageGrab.grab(bbox=(rect.left, rect.top, rect.right, rect.bottom))
    out.parent.mkdir(parents=True, exist_ok=True)
    image.save(out)
    print(f"saved {out} ({image.width}x{image.height})")
    return 0


def run_app(*, run: bool, out: Path) -> int:
    env = dict(os.environ)
    env["PYTHONIOENCODING"] = "utf-8"
    proc = subprocess.Popen([str(EXE)], cwd=str(EXE.parent), env=env)
    try:
        window = 0
        for _ in range(90):
            time.sleep(0.5)
            window = find_window()
            if window:
                break
        if not window:
            print("window not found")
            return 1
        print(f"window {window} ({class_of(ctypes.windll.user32, window)}) {text_of(ctypes.windll.user32, window)!r}")
        ctypes.windll.user32.ShowWindow(window, 9)  # SW_RESTORE
        ctypes.windll.user32.SetForegroundWindow(window)
        time.sleep(2.5)
        if run:
            clicked = click_button(window, "Запустить")
            print("clicked Запустить" if clicked else "button not found, pressing Enter")
            if not clicked:
                press_enter(window)
            time.sleep(2.5)
        return snapshot(window, out)
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:  # pragma: no cover
            proc.kill()


def main() -> int:
    args = [arg for arg in sys.argv[1:] if not arg.startswith("--")]
    run = "--run" in sys.argv
    out = (
        Path(args[0])
        if args
        else ROOT / "python_core" / "build" / ("screenshot_run.png" if run else "screenshot.png")
    )
    if not EXE.is_file():
        print(f"missing {EXE}")
        return 1
    try:
        import PIL  # noqa: F401  # type: ignore[import-not-found]
    except Exception as exc:  # pragma: no cover
        print(f"screenshot unavailable: {exc}")
        return 2
    return run_app(run=run, out=out)


if __name__ == "__main__":
    raise SystemExit(main())
