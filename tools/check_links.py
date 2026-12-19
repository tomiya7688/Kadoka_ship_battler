"""Markdownの相対リンクが実在するファイルを指しているか検査する。

責務: リポジトリ内の*.mdから、相対パスのリンク（http・mailto・#のみのリンクを除く）の指す先が存在するかを調べる。
使い方: python3 tools/check_links.py  （リポジトリのルートで実行する。壊れたリンクがあれば終了コード1）
"""
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LINK = re.compile(r"\[[^\]]*\]\(([^)\s]+)\)")
SKIP_DIRS = {".git", ".claude", "Library", "Temp", "obj", "bin", "node_modules"}


def markdown_files():
    for path in ROOT.rglob("*.md"):
        if not SKIP_DIRS.intersection(path.relative_to(ROOT).parts):
            yield path


def broken_links(path):
    text = path.read_text(encoding="utf-8")
    in_fence = False
    for number, line in enumerate(text.splitlines(), 1):
        if line.lstrip().startswith("```"):
            in_fence = not in_fence
        if in_fence:
            continue
        for target in LINK.findall(line):
            if target.startswith(("http://", "https://", "mailto:", "#")):
                continue
            file_part = target.split("#", 1)[0]
            if file_part and not (path.parent / file_part).exists():
                yield number, target


def main():
    failures = 0
    for path in sorted(markdown_files()):
        for number, target in broken_links(path):
            print(f"{path.relative_to(ROOT)}:{number}: リンク切れ {target}")
            failures += 1
    print(f"リンク検査: 壊れたリンク {failures} 件")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
