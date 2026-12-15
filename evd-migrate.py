"""Move the local Codex home while the CLI and desktop app are closed."""
import argparse
import os
from pathlib import Path
import sqlite3
import subprocess
import sys
import winreg


def ordinary_path():
    paths = []
    for root, key in (
        (winreg.HKEY_LOCAL_MACHINE, r"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
        (winreg.HKEY_CURRENT_USER, "Environment"),
    ):
        with winreg.OpenKey(root, key) as handle:
            paths.append(os.path.expandvars(winreg.QueryValueEx(handle, "Path")[0]))
    return ";".join(paths)


def check_closed():
    result = subprocess.run(
        ["tasklist.exe", "/FO", "CSV", "/NH"], capture_output=True, check=True
    )
    for row in result.stdout.lower().splitlines():
        if row.startswith((b'"codex.exe"', b'"devenv.exe"', b'"codex-app-server.exe"')):
            raise RuntimeError("Close Visual Studio, Codex Desktop (including tray), and all Codex CLI sessions first.")


def relocate(source, target):
    if source.is_junction() or source.is_symlink() or target.is_junction() or target.is_symlink():
        raise RuntimeError("Profile is a link. No automatic move.")
    if target.exists():
        if source.exists() or not target.is_dir():
            raise RuntimeError(f"Conflicting profiles. Both were preserved: {source} and {target}")
        return
    if not source.is_dir():
        raise RuntimeError(f"Missing source: {source}")
    databases = list(source.glob("state_*.sqlite"))
    if len(databases) > 1:
        raise RuntimeError("Multiple state database versions found. No automatic move.")
    target.parent.mkdir(parents=True, exist_ok=True)
    source.rename(target)
    try:
        if databases:
            db = sqlite3.connect((target / databases[0].name).as_uri() + "?mode=rw", uri=True)
            try:
                with db:
                    for table in ("threads", "rollout_migration_skipped_rollouts"):
                        columns = {row[1] for row in db.execute(f"PRAGMA table_info({table})")}
                        if "rollout_path" not in columns:
                            continue
                        for prefix in ("", "\\\\?\\"):
                            for separator in ("\\", "/"):
                                old = (prefix + str(source) + "\\").replace("\\", separator)
                                new = (prefix + str(target) + "\\").replace("\\", separator)
                                db.execute(
                                    f"UPDATE {table} SET rollout_path = ? || substr(rollout_path, length(?) + 1) "
                                    "WHERE substr(rollout_path, 1, length(?)) = ? COLLATE NOCASE",
                                    (new, old, old, old),
                                )
            finally:
                db.close()
    except BaseException:
        target.rename(source)
        raise


def move_launchers(npm, backup, undo):
    pairs = []
    for name in ("codex", "codex.cmd", "codex.ps1"):
        original = npm / name
        saved = backup / name
        source, target = (saved, original) if undo else (original, saved)
        if not source.is_file():
            continue
        if target.exists() or source.is_symlink() or b"@openai/codex" not in source.read_bytes().replace(b"\\", b"/"):
            raise RuntimeError(f"Unexpected or conflicting npm launcher: {source}")
        pairs.append((source, target))
    moved = []
    try:
        for source, target in pairs:
            target.parent.mkdir(parents=True, exist_ok=True)
            source.rename(target)
            moved.append((source, target))
    except OSError:
        for source, target in reversed(moved):
            target.rename(source)
        raise


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--undo", action="store_true")
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args()
    if sys.version_info < (3, 12):
        raise RuntimeError("Python 3.12 or newer is required.")
    local = Path(os.environ["LOCALAPPDATA"])
    root = local / "evd"
    original = Path.home() / ".codex"
    profile = root / "Profile"
    npm = Path(os.environ["APPDATA"]) / "npm"
    source, target = (profile, original) if args.undo else (original, profile)
    print(f"{source} -> {target}", flush=True)
    if not args.check:
        check_closed()
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as key:
            try:
                current = Path(os.path.expandvars(winreg.QueryValueEx(key, "CODEX_HOME")[0]))
            except FileNotFoundError:
                current = original
        if current not in (original, profile):
            raise RuntimeError(f"Existing custom CODEX_HOME preserved: {current}")
        relocate(source, target)
        move_launchers(npm, root / "npm-backup", args.undo)
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment", 0, winreg.KEY_WRITE) as key:
            if args.undo:
                try:
                    winreg.DeleteValue(key, "CODEX_HOME")
                except FileNotFoundError:
                    pass
            else:
                winreg.SetValueEx(key, "CODEX_HOME", 0, winreg.REG_SZ, str(target))
        print("Profile ready. Sign out of Windows and back in to refresh CODEX_HOME.")
    env = dict(os.environ, PATH=ordinary_path())
    result = subprocess.run([str(Path(os.environ["SystemRoot"]) / "System32" / "where.exe"), "codex"],
                            env=env, cwd=local, stderr=subprocess.DEVNULL)
    if result.returncode == 1:
        print("Ordinary CMD: codex not found.")
    elif not args.undo:
        raise RuntimeError("Another CLI is still available on PATH. See above.")


if __name__ == "__main__":
    try:
        main()
    except (OSError, RuntimeError, sqlite3.Error, subprocess.SubprocessError) as error:
        sys.exit(str(error))
