#!/usr/bin/env python3
"""Generate a crisp 128x128 pixel-art Terraria-style golden chest + sort arrows icon.png.

Uses only the Python standard library (struct + zlib).
"""
from __future__ import annotations

import struct
import zlib
from pathlib import Path

SIZE = 32
SCALE = 4  # 32 * 4 = 128x128
OUT = Path(__file__).resolve().parents[1] / "mod" / "icon.png"

# RGBA Palette
T = (0, 0, 0, 0)              # Transparent
BK = (20, 14, 18, 255)        # Dark outline
BG1 = (24, 34, 62, 255)       # Deep navy badge background
BG2 = (34, 49, 88, 255)       # Inner badge sheen
BD1 = (118, 134, 182, 255)    # Badge border highlight
BD2 = (58, 72, 118, 255)      # Badge border shadow

# Golden chest wood/gold tones
G1 = (255, 238, 148, 255)     # Bright gold highlight
G2 = (242, 194, 68, 255)      # Main gold
G3 = (196, 136, 36, 255)      # Mid shadow gold
G4 = (138, 86, 22, 255)       # Dark gold / trim
W1 = (176, 108, 44, 255)      # Warm chest wood highlight
W2 = (136, 76, 28, 255)       # Chest wood mid
W3 = (92, 48, 18, 255)        # Chest wood shadow
LK = (232, 240, 255, 255)     # Lock sheen
SD = (12, 18, 36, 180)        # Drop shadow under chest

# Glowing cyan/teal sort arrows
C1 = (172, 252, 255, 255)     # Arrow bright highlight
C2 = (66, 218, 245, 255)      # Arrow main cyan
C3 = (22, 136, 184, 255)      # Arrow shadow teal
SP = (255, 255, 210, 255)     # Sparkle


def set_px(grid: list[list[tuple[int, int, int, int]]], x: int, y: int, c: tuple[int, int, int, int]) -> None:
    if 0 <= x < SIZE and 0 <= y < SIZE:
        grid[y][x] = c


def draw_rect(grid, x0: int, y0: int, x1: int, y1: int, c) -> None:
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            set_px(grid, x, y, c)


def make_grid() -> list[list[tuple[int, int, int, int]]]:
    g = [[T for _ in range(SIZE)] for _ in range(SIZE)]

    # Rounded badge background (32x32)
    for y in range(SIZE):
        for x in range(SIZE):
            # Rounded corners of radius 5
            corners = (
                (x < 4 and y < 4 and (4 - x) + (4 - y) > 5)
                or (x > 27 and y < 4 and (x - 27) + (4 - y) > 5)
                or (x < 4 and y > 27 and (4 - x) + (y - 27) > 5)
                or (x > 27 and y > 27 and (x - 27) + (y - 27) > 5)
            )
            if corners:
                continue
            if x == 0 or y == 0 or x == 31 or y == 31:
                g[y][x] = BK
            elif x == 1 or y == 1:
                g[y][x] = BD1
            elif x == 30 or y == 30:
                g[y][x] = BD2
            elif (x + y < 28) and (x > 2 and y > 2):
                g[y][x] = BG2
            else:
                g[y][x] = BG1

    # Inner rounded corner outline polish
    for cx, cy in [(1, 4), (4, 1), (30, 4), (27, 1), (1, 27), (4, 30), (30, 27), (27, 30)]:
        set_px(g, cx, cy, BK)

    # Subtle drop shadow below chest
    draw_rect(g, 6, 26, 25, 27, SD)

    # --- Terraria Golden Chest (x: 6..25, y: 11..25) ---
    # Chest outline
    draw_rect(g, 6, 11, 25, 25, BK)
    # Round top corners of lid
    set_px(g, 6, 11, BG2)
    set_px(g, 25, 11, BG1)

    # Lid interior (y: 12..16)
    draw_rect(g, 7, 12, 24, 16, W2)
    draw_rect(g, 8, 12, 23, 13, W1)
    draw_rect(g, 7, 15, 24, 16, W3)

    # Lid golden top & sides trim
    draw_rect(g, 8, 12, 23, 12, G1)
    draw_rect(g, 7, 12, 8, 16, G2)
    draw_rect(g, 23, 12, 24, 16, G3)
    # Lid middle strap
    draw_rect(g, 11, 12, 12, 16, G2)
    draw_rect(g, 19, 12, 20, 16, G3)
    set_px(g, 11, 12, G1)
    set_px(g, 19, 12, G1)

    # Lid-body seam (y: 17)
    draw_rect(g, 7, 17, 24, 17, BK)
    draw_rect(g, 7, 18, 24, 18, G4)

    # Body interior (y: 18..24)
    draw_rect(g, 7, 19, 24, 24, W2)
    draw_rect(g, 8, 19, 23, 20, W1)
    draw_rect(g, 7, 23, 24, 24, W3)

    # Body gold trim
    draw_rect(g, 7, 18, 8, 24, G2)
    draw_rect(g, 23, 18, 24, 24, G3)
    draw_rect(g, 7, 24, 24, 24, G4)
    draw_rect(g, 11, 19, 12, 24, G2)
    draw_rect(g, 19, 19, 20, 24, G3)
    set_px(g, 7, 18, G1)
    set_px(g, 11, 18, G2)
    set_px(g, 19, 18, G3)

    # Vertical wood plank highlights
    for x in (14, 17):
        for y in (13, 14, 20, 21, 22):
            set_px(g, x, y, W3)

    # Center golden clasp/lock (x: 14..17, y: 16..20)
    draw_rect(g, 13, 15, 18, 20, BK)
    draw_rect(g, 14, 16, 17, 19, G2)
    draw_rect(g, 14, 16, 16, 16, G1)
    draw_rect(g, 16, 18, 17, 19, G3)
    set_px(g, 15, 17, LK)
    set_px(g, 15, 18, BK)

    # --- Glowing Cyan Auto-Sort Arrows above chest (y: 3..10) ---
    # Up-right / left-to-right twin circular sort arrows
    # Top arrow pointing RIGHT (y: 4..6)
    draw_rect(g, 9, 4, 21, 6, BK)
    draw_rect(g, 10, 5, 20, 5, C2)
    draw_rect(g, 10, 5, 17, 5, C1)
    # Arrowhead RIGHT
    draw_rect(g, 19, 3, 21, 7, BK)
    set_px(g, 20, 4, C1)
    set_px(g, 20, 5, C1)
    set_px(g, 21, 5, C2)
    set_px(g, 20, 6, C3)
    set_px(g, 19, 5, C1)
    # Cut diagonal corners of arrowhead outline
    set_px(g, 21, 3, BG1)
    set_px(g, 21, 7, BG1)
    set_px(g, 19, 3, BK)
    set_px(g, 19, 7, BK)
    set_px(g, 22, 5, BK)

    # Lower arrow pointing LEFT (y: 7..9)
    draw_rect(g, 10, 8, 22, 10, BK)
    draw_rect(g, 11, 9, 21, 9, C2)
    draw_rect(g, 16, 9, 21, 9, C3)
    # Arrowhead LEFT
    draw_rect(g, 10, 7, 12, 11, BK)
    set_px(g, 11, 8, C1)
    set_px(g, 11, 9, C1)
    set_px(g, 10, 9, C2)
    set_px(g, 11, 10, C3)
    set_px(g, 12, 9, C2)
    set_px(g, 10, 7, BG2)
    set_px(g, 10, 11, BG2)
    set_px(g, 9, 9, BK)

    # Ensure outer corner pixels of top arrow stay tidy
    set_px(g, 10, 4, BK)
    set_px(g, 10, 6, BK)

    # Tiny sparkles for magic auto-sort vibe
    set_px(g, 5, 6, SP)
    set_px(g, 6, 6, C1)
    set_px(g, 4, 6, C1)
    set_px(g, 5, 5, C1)
    set_px(g, 5, 7, C1)

    set_px(g, 26, 7, SP)
    set_px(g, 27, 7, G1)
    set_px(g, 25, 7, G1)
    set_px(g, 26, 6, G1)
    set_px(g, 26, 8, G1)

    return g


def write_png(path: Path, grid: list[list[tuple[int, int, int, int]]]) -> tuple[int, int]:
    w = SIZE * SCALE
    h = SIZE * SCALE
    raw = bytearray()
    for y in range(SIZE):
        row = bytearray([0])  # filter type 0 (None)
        for x in range(SIZE):
            px = bytes(grid[y][x])
            row.extend(px * SCALE)
        for _ in range(SCALE):
            raw.extend(row)

    def chunk(tag: bytes, data: bytes) -> bytes:
        crc = zlib.crc32(tag + data) & 0xFFFFFFFF
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", crc)

    ihdr = struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)  # 8-bit RGBA
    idat = zlib.compress(bytes(raw), level=9)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", ihdr) + chunk(b"IDAT", idat) + chunk(b"IEND", b"")

    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(png)
    return w, h


def main() -> None:
    w, h = write_png(OUT, make_grid())
    print(f"Generated {OUT} ({w}x{h}, {OUT.stat().st_size} bytes)")


if __name__ == "__main__":
    main()
