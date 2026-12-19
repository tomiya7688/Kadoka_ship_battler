"""設計書・仕様書が規約を満たすか検査する。

責務: コーディング規約.md「4. ファイル長と複雑さ」に従い、300行を超える文書を検出する。
使い方: python3 tools/check_docs.py  （リポジトリのルートで実行する。超過があれば終了コード1）
前提: 検査対象はルートの*.mdとDocs/配下の*.md。ライセンス本文（LICENSE*.md、LICENSES/）は対象外とする。
"""
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
MAX_LINES = 300
EXEMPT = {"LICENSE.md"}


def target_files():
    yield from ROOT.glob("*.md")
    yield from (ROOT / "Docs").glob("*.md")


def main():
    failures = 0
    for path in sorted(target_files()):
        if path.name in EXEMPT:
            continue
        lines = len(path.read_text(encoding="utf-8").splitlines())
        if lines > MAX_LINES:
            print(f"{path.relative_to(ROOT)}: {lines}行（上限{MAX_LINES}行）")
            failures += 1
    print(f"文書の長さ検査: 超過 {failures} 件")
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
