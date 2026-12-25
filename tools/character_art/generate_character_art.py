"""仲間モンスターの参考ドット絵（64x64）を Dot Editor の Artwork API で生成する。

入力: Docs/character_art_spec.tsv（No・形・付属品・体色・模様・目・口のタブ区切り）
出力: Docs/CharacterArt/NNN.png（表示は 256px）
仕様: 形は 32 単位の座標で決め、64 ピクセルに描く（1 単位 = 2 ピクセル）。
使い方: PIXEL_CLI=<pixel-cli のパス> python3 tools/character_art/generate_character_art.py
"""

import json
import os
import subprocess
import sys
import tempfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_common import SIZE  # noqa: E402
from draw_accessory import accessory_pixels  # noqa: E402
from draw_body import body_pixels, draw_base, shadow_pixels  # noqa: E402
from draw_face import eye_pixels, mouth_pixels  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
SPEC = ROOT / "Docs" / "character_art_spec.tsv"
OUT = ROOT / "Docs" / "CharacterArt"
EXPORT = 256


def build_canvas(row):
    """1体分の描画内容を作る。引数: row=仕様の欄（No・形・付属品・体色・模様・目・口）。戻り値: {(X,Y): RGBA}。"""
    _, shape, acc, hexcolor, pattern, eyes, mouth = row
    color = tuple(int(hexcolor[i:i + 2], 16) for i in (1, 3, 5))
    body = body_pixels(shape)
    if not body:
        return {}
    top = min(y for _, y in body)
    canvas = shadow_pixels(body, shape=shape)
    canvas.update(draw_base(body, color, pattern))
    canvas.update(accessory_pixels(acc, top, color, shape=shape))
    canvas.update(eye_pixels(eyes, color))
    canvas.update(mouth_pixels(mouth))
    return {p: c for p, c in canvas.items() if 0 <= p[0] < SIZE and 0 <= p[1] < SIZE}


def batch_json(canvas):
    """描画内容を pixel-cli の batch apply 用 JSON にする。引数: canvas={(X,Y): RGBA}。戻り値: JSON 文字列。"""
    ops = [{"op": "pixel.paint", "x": x, "y": y, "color": "#%02X%02X%02X%02X" % c}
           for (x, y), c in sorted(canvas.items())]
    return json.dumps({"version": 1, "operations": ops})


def run_cli(cli, project, args):
    """pixel-cli を1回実行する。引数: cli=実行ファイル, project=プロジェクトのパス, args=サブコマンドの引数。戻り値: なし。"""
    subprocess.run([cli, "--json", "-p", str(project), *args], check=True, capture_output=True)


def render_monster(cli, tmp, row):
    """1体を pixel-cli で描いて PNG にする。引数: cli=実行ファイル, tmp=作業フォルダ, row=仕様の欄。戻り値: なし。"""
    no = int(row[0])
    canvas = build_canvas(row)
    project = tmp / f"{no:03d}.json"
    batch = tmp / f"{no:03d}_batch.json"
    batch.write_text(batch_json(canvas), encoding="utf-8")
    run_cli(cli, project, ["project", "new", "--size", str(SIZE)])
    run_cli(cli, project, ["batch", "apply", "--file", str(batch)])
    run_cli(cli, project, ["export", "render", "-o", str(OUT / f"{no:03d}.png"), "--size", str(EXPORT)])


def main():
    """仕様を読み、pixel-cli で全体のドット絵を作る。引数: なし。戻り値: 終了コード。"""
    cli = os.environ.get("PIXEL_CLI")
    if not cli:
        print("PIXEL_CLI に pixel-cli の実行ファイルを指定してください（dot_editor/rust で cargo build --release -p hyper-dot-cli）", file=sys.stderr)
        return 2
    OUT.mkdir(parents=True, exist_ok=True)
    rows = [line.split("\t") for line in SPEC.read_text(encoding="utf-8").splitlines() if line]
    with tempfile.TemporaryDirectory() as tmp:
        for row in rows:
            render_monster(cli, Path(tmp), row)
    print(f"{len(rows)} 体のドット絵（{SIZE}x{SIZE}）を pixel-cli で {OUT} に出力しました")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
