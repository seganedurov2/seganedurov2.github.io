"""Smoke-launch the built Emporium.exe and report whether a window appears.

Prints the process id, the window handle, the window title and the exit code
after 8 seconds. Kills the process afterwards. Exit code 0 means the window
was found.
"""
from __future__ import annotations

import ctypes
import subprocess
import sys
import time
from pathlib import Path

EXE = Path(__file__).resolve().parents[1] / "dist" / "Emporium.exe"


def window_titles() -> list[tuple[int, str]]:
    user32 = ctypes.windll.user32
    found: list[tuple[int, str]] = []

    @ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
    def callback(hwnd, _lparam):  # type: ignore[no-untyped-def]
        length = user32.GetWindowTextLengthW(hwnd)
        if length:
            buffer = ctypes.create_unicode_buffer(length + 1)
            user32.GetWindowTextW(hwnd, buffer, length + 1)
            found.append((int(hwnd), buffer.value))
        return True

    user32.EnumWindows(callback, 0)
    return found


def main() -> int:
    if not EXE.is_file():
        print(f"missing {EXE}")
        return 1
    proc = subprocess.Popen([str(EXE)], cwd=str(EXE.parent))
    print(f"started pid={proc.pid}")
    try:
        deadline = time.time() + 20
        seen: list[tuple[int, str]] = []
        while time.time() < deadline:
            time.sleep(1)
            titles = window_titles()
            seen = [item for item in titles if "Emporium" in item[1]]
            alive = proc.poll() is None
            print(f"alive={alive} windows={len(titles)} emporium={seen}")
            if seen or not alive:
                break
        if not seen:
            print(f"no Emporium window; exit={proc.poll()}")
            return 1
        print(f"window ok: {seen}")
        return 0
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:  # pragma: no cover
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
