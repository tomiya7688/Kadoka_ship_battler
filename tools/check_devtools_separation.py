"""開発者ツールとゲームの分離を確かめる。

確かめること:
- ゲーム本体（Runtime）のasmdefが DevTools を参照していない
- ゲーム本体のC#ファイルが DevTools の名前空間を使っていない
- 開発者ツールのasmdefは Editor 専用である
使い方: python3 tools/check_devtools_separation.py
"""

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
RUNTIME = ROOT / "Assets" / "KadokaShipBattler" / "Scripts" / "Runtime"
DEVTOOLS = ROOT / "Assets" / "KadokaShipBattler" / "Scripts" / "DevTools"


def main():
    """3つの確認を行い、違反の一覧を表示する。引数: なし。戻り値: 終了コード（違反なし0）。"""
    problems = []
    runtime_asmdef = json.loads((RUNTIME / "KadokaShipBattler.Runtime.asmdef").read_text(encoding="utf-8"))
    if any("DevTools" in ref for ref in runtime_asmdef.get("references", [])):
        problems.append("Runtime のasmdefが DevTools を参照しています")
    for path in RUNTIME.rglob("*.cs"):
        if "DevTools" in path.read_text(encoding="utf-8"):
            problems.append(f"Runtime のコードが DevTools を使っています: {path.relative_to(ROOT)}")
    devtools_asmdef = json.loads((DEVTOOLS / "KadokaShipBattler.DevTools.asmdef").read_text(encoding="utf-8"))
    if devtools_asmdef.get("includePlatforms") != ["Editor"]:
        problems.append("DevTools のasmdefが Editor 専用ではありません")
    for problem in problems:
        print("分離違反:", problem)
    print("開発者ツールの分離検査:", "違反 %d 件" % len(problems))
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
