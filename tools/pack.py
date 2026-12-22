#!/usr/bin/env python3
"""Validate and deterministically package AutoChestOrganizer mod into a Bunny Loader v3 .bl archive."""
from __future__ import annotations

import hashlib
import io
import json
import re
import sys
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MOD_DIR = ROOT / "mod"
DIST_DIR = ROOT / "dist"

UUID_RE = re.compile(r"^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$")
MOD_ID_RE = re.compile(r"^[A-Za-z][A-Za-z0-9_]{0,63}$")
BL0001_RE = re.compile(
    r"(?:\bMain\.)?\bnetMode\s*(?:==|!=)\s*(?:NetmodeID\.Server|2)\b|"
    r"\b(?:NetmodeID\.Server|2)\s*(?:==|!=)\s*(?:\bMain\.)?\bnetMode\b"
)
TURN_TO_AIR_ARGS_RE = re.compile(r"\.TurnToAir\s*\(\s*[^)\s]")

SKIP_NAMES = {".DS_Store", "Thumbs.db", "desktop.ini"}
FORBIDDEN_SUFFIXES = {".csproj", ".sln", ".dll", ".pdb", ".user", ".suo"}
FORBIDDEN_DIRS = {"bin", "obj", ".vs", "__pycache__"}
FIXED_TIME = (2020, 1, 1, 0, 0, 0)
PNG_MAGIC = b"\x89PNG\r\n\x1a\n"


def fail(message: str) -> None:
    print(f"ERROR: {message}", file=sys.stderr)
    sys.exit(1)


def validate() -> dict:
    manifest_path = MOD_DIR / "manifest.json"
    if not manifest_path.is_file():
        fail(f"Missing {manifest_path}")

    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))

    uid = str(manifest.get("uid", ""))
    if not UUID_RE.match(uid):
        fail(f"Invalid uid '{uid}': must be a lowercase UUID")

    mod_id = str(manifest.get("id", ""))
    if not MOD_ID_RE.match(mod_id):
        fail(f"Invalid id '{mod_id}': must be a valid C# identifier")

    if manifest.get("blVersion") != 3:
        fail(f"manifest blVersion must be 3, got {manifest.get('blVersion')!r}")

    if "entry" in manifest:
        fail("Format 3 manifest must not contain legacy 'entry' field")

    entry_cs = MOD_DIR / f"{mod_id}.cs"
    if not entry_cs.is_file():
        fail(f"Missing root entry file {entry_cs}")

    icon_path = MOD_DIR / "icon.png"
    if not icon_path.is_file():
        fail(f"Missing icon file {icon_path}")
    if not icon_path.read_bytes().startswith(PNG_MAGIC):
        fail(f"{icon_path} is not a valid PNG file")

    # Validate files & forbidden artifacts
    cs_files: list[Path] = []
    hjson_files: list[Path] = []
    for path in sorted(MOD_DIR.rglob("*")):
        rel = path.relative_to(MOD_DIR)
        if any(part in FORBIDDEN_DIRS for part in rel.parts):
            fail(f"Forbidden directory in mod/: {rel.as_posix()}")
        if path.is_file():
            if path.name in SKIP_NAMES:
                continue
            if path.suffix.lower() in FORBIDDEN_SUFFIXES:
                fail(f"Forbidden file in mod/: {rel.as_posix()}")
            if path.suffix.lower() == ".cs":
                cs_files.append(path)
            elif path.suffix.lower() == ".hjson":
                hjson_files.append(path)

    if not hjson_files:
        fail("Expected at least one .hjson localization file in Localization/")

    # Localization files are written in JSON-compatible HJSON so strict parsing works cleanly.
    for hjson in hjson_files:
        try:
            json.loads(hjson.read_text(encoding="utf-8-sig"))
        except json.JSONDecodeError as exc:
            fail(f"Invalid HJSON/JSON syntax in {hjson.relative_to(MOD_DIR)}: {exc}")

    # Check C# files for BL0001 (netMode == 2 / NetmodeID.Server) and PC-only TurnToAir(bool) calls.
    for cs in cs_files:
        text = cs.read_text(encoding="utf-8")
        for lineno, line in enumerate(text.splitlines(), 1):
            stripped = line.split("//", 1)[0]
            match = BL0001_RE.search(stripped)
            if match:
                fail(
                    f"BL0001 violation in {cs.relative_to(MOD_DIR)}:{lineno}: "
                    f"'{match.group(0)}' (use (Main.netMode & NetmodeID.Server) != 0 instead)"
                )
            air_match = TURN_TO_AIR_ARGS_RE.search(stripped)
            if air_match:
                fail(
                    f"Bunny Loader API violation in {cs.relative_to(MOD_DIR)}:{lineno}: "
                    f"'{air_match.group(0)}' (Terraria.Item.TurnToAir() takes 0 arguments)"
                )

    print(
        f"Validation OK: id={mod_id}, version={manifest['version']}, "
        f"blVersion=3, cs={len(cs_files)}, hjson={len(hjson_files)}"
    )
    return manifest


def build_zip_bytes() -> bytes:
    files = sorted(
        p for p in MOD_DIR.rglob("*")
        if p.is_file() and p.name not in SKIP_NAMES
    )
    buf = io.BytesIO()
    with zipfile.ZipFile(buf, "w", zipfile.ZIP_DEFLATED) as zf:
        for file_path in files:
            arcname = file_path.relative_to(MOD_DIR).as_posix()
            info = zipfile.ZipInfo(arcname, FIXED_TIME)
            info.compress_type = zipfile.ZIP_DEFLATED
            info.external_attr = 0o644 << 16
            zf.writestr(info, file_path.read_bytes())
    return buf.getvalue()


def main() -> int:
    manifest = validate()
    DIST_DIR.mkdir(parents=True, exist_ok=True)
    out = DIST_DIR / f"{manifest['id']}-{manifest['version']}.bl"
    data = build_zip_bytes()
    out.write_bytes(data)
    digest = hashlib.sha256(data).hexdigest()

    print(f"Packaged: {out} ({len(data)} bytes)")
    print(f"SHA-256:  {digest}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
