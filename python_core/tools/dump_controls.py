"""Dumps the control tree of the running Emporium.exe (debug helper)."""
from __future__ import annotations

import ctypes
import subprocess
import time
from ctypes import wintypes
from pathlib import Path

EXE = Path(__file__).resolve().parents[1] / "dist" / "Emporium.exe"
CALLBACK = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)


def text_of(user32, hwnd):  # type: ignore[no-untyped-def]
    length = user32.GetWindowTextLengthW(hwnd)
    buffer = ctypes.create_unicode_buffer(length + 1)
    user32.GetWindowTextW(hwnd, buffer, length + 1)
    return buffer.value


def class_of(user32, hwnd):  # type: ignore[no-untyped-def]
    buffer = ctypes.create_unicode_buffer(256)
    user32.GetClassNameW(hwnd, buffer, 256)
    return buffer.value


def main() -> int:
    proc = subprocess.Popen([str(EXE)])
    user32 = ctypes.windll.user32
    try:
        hwnd = 0
        for _ in range(60):
            time.sleep(0.5)
            found = {"hwnd": 0}

            @CALLBACK
            def each(h, _l):  # type: ignore[no-untyped-def]
                if not user32.IsWindowVisible(h):
                    return True
                if "Emporium —" in text_of(user32, h) and "Python Core" in text_of(user32, h):
                    pid = wintypes.DWORD()
                    user32.GetWindowThreadProcessId(h, ctypes.byref(pid))
                    found["hwnd"] = int(h)
                    found["pid"] = int(pid.value)  # type: ignore[assignment]
                    return False
                return True

            user32.EnumWindows(each, 0)
            if found["hwnd"]:
                hwnd = found["hwnd"]
                print("owner pid:", found.get("pid"), "launcher pid:", proc.pid)
                break
        if not hwnd:
            print("no window")
            return 1
        print("window:", hwnd, repr(text_of(user32, hwnd)))

        children: list[tuple[int, int, str, str]] = []

        @CALLBACK
        def collect(h, _l):  # type: ignore[no-untyped-def]
            depth = 0
            parent = user32.GetParent(h)
            while parent:
                depth += 1
                parent = user32.GetParent(parent)
            children.append((int(h), depth, class_of(user32, h), text_of(user32, h)))
            return True

        user32.EnumChildWindows(hwnd, collect, 0)
        print(f"{len(children)} children")
        for entry in children:
            if entry[3].strip():
                print(entry)
        return 0
    finally:
        proc.terminate()
        try:
            proc.wait(timeout=5)
        except subprocess.TimeoutExpired:
            proc.kill()


if __name__ == "__main__":
    raise SystemExit(main())
