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
from shapes_extra import SHAPES as EXTRA_SHAPES  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
SPEC = ROOT / "Docs" / "character_art_spec.tsv"
OUT = ROOT / "Docs" / "CharacterArt"
SIZE = 64
EXPORT = 256
WHITE = (255, 255, 255, 255)
DARK = (22, 22, 32, 255)
GOLD = (245, 197, 66, 255)
PINK = (255, 143, 177, 255)
RED = (230, 70, 70, 255)
BROWN = (139, 90, 43, 255)
LEAF = (58, 166, 85, 255)
LIGHT_BLUE = (201, 228, 255, 255)
SHADOW = (196, 196, 190, 255)


def rgba(color, factor=1.0):
    """RGB を明るさ倍にして RGBA にする。引数: color=RGB, factor=倍率。戻り値: RGBA。"""
    return tuple(min(255, int(c * factor)) for c in color) + (255,)


def inside(shape, u, v):
    """32 単位座標 (u, v) が体の形の内側かを返す。引数: shape=形の名前, u/v=32単位の座標。戻り値: bool。"""
    if shape in EXTRA_SHAPES:
        return EXTRA_SHAPES[shape](u, v)
    if shape == "blob":
        return ((u - 16) / 11) ** 2 + ((v - 19) / 10) ** 2 <= 1
    if shape == "tall":
        return ((u - 16) / 8) ** 2 + ((v - 19) / 12) ** 2 <= 1
    if shape == "wide":
        return ((u - 16) / 13) ** 2 + ((v - 19) / 8) ** 2 <= 1
    if shape == "long":
        return ((u - 16) / 14) ** 2 + ((v - 18) / 6) ** 2 <= 1
    if shape == "square":
        return abs(u - 16) <= 10 and abs(v - 19) <= 9 and not (abs(u - 16) > 7.5 and abs(v - 19) > 6.5)
    if shape == "drop":
        t = (v - 5) / 22
        return 0 < t < 1 and abs(u - 16) <= 11 * t ** 0.6
    if shape == "mushroom":
        cap = ((u - 16) / 13) ** 2 + ((v - 12) / 7) ** 2 <= 1 and v <= 14
        stem = abs(u - 16) <= 4.5 and 13 <= v <= 27
        return cap or stem
    if shape == "bird":
        body = ((u - 15) / 10) ** 2 + ((v - 19) / 7) ** 2 <= 1
        head = ((u - 22) / 5) ** 2 + ((v - 12) / 5) ** 2 <= 1
        return body or head
    if shape == "quad":
        body = ((u - 16) / 9) ** 2 + ((v - 17) / 7) ** 2 <= 1
        legs = 23 <= v <= 28 and (abs(u - 10) <= 1.5 or abs(u - 22) <= 1.5)
        return body or legs
    if shape == "ghost":
        head = ((u - 16) / 10) ** 2 + ((v - 14) / 10) ** 2 <= 1 and v <= 14
        mid = 14 < v <= 23 and abs(u - 16) <= 10
        hem = 23 < v <= 28 and abs(u - 16) <= 10 and (int(u) // 4) % 2 == 0
        return head or mid or hem
    if shape == "pear":
        top = ((u - 16) / 6) ** 2 + ((v - 12) / 6) ** 2 <= 1
        bottom = ((u - 16) / 11) ** 2 + ((v - 23) / 8) ** 2 <= 1
        return top or bottom
    if shape == "fish":
        t = abs(u - 15) / 13
        return t <= 1 and abs(v - 19) <= 7 * (1 - t) ** 0.8 + 0.5
    if shape == "bell":
        t = (v - 6) / 22
        return 0 < t < 1 and abs(u - 16) <= 12 * (t ** 1.4) and v < 27
    if shape == "cloud":
        return (((u - 11) / 6) ** 2 + ((v - 19) / 6) ** 2 <= 1 or ((u - 21) / 7) ** 2 + ((v - 17) / 7) ** 2 <= 1
                or ((u - 16) / 11) ** 2 + ((v - 22) / 5) ** 2 <= 1)
    if shape == "rtri":
        t = (v - 6) / 22
        return 0 < t < 1 and abs(u - 16) <= 12 * t and v > 6 + 22 * 0.1
    if shape == "dome":
        dome = ((u - 16) / 12) ** 2 + ((v - 21) / 9) ** 2 <= 1 and v <= 24
        base = 24 < v <= 26 and abs(u - 16) <= 12
        return dome or base
    return False


def body_pixels(shape):
    """64 ピクセルの中で体になる点を集める。引数: shape=形の名前。戻り値: (X,Y)の集合。"""
    return {(X, Y) for X in range(SIZE) for Y in range(SIZE)
            if inside(shape, (X + 0.5) / 2, (Y + 0.5) / 2)}


def edge_of(body):
    """体の外周（外側に接する点）を集める。引数: body=体の集合。戻り値: (X,Y)の集合。"""
    return {p for p in body if any((p[0] + dx, p[1] + dy) not in body
                                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}


def shade_bands(body, color):
    """左上から光が当たるとして、外周の近くだけ明暗をつける（縁の光と影）。引数: body=体の集合, color=体色(RGB)。戻り値: {(X,Y): RGBA}。"""
    edge = edge_of(body)
    inner = body - edge
    inner_edge = edge_of(inner)
    out = {}
    for X, Y in body:
        if (X, Y) in edge:
            continue
        f = 1.0
        if (X, Y) in inner_edge:
            f = 0.88
        if (X + 1, Y) in edge or (X, Y + 1) in edge or (X + 1, Y + 1) in edge:
            f = 0.72
        elif (X - 1, Y) in edge or (X, Y - 1) in edge:
            f = 1.22
        out[(X, Y)] = rgba(color, f)
    return out


def paint_pattern(pattern, body, color):
    """体の模様を塗り分ける。引数: pattern=模様名, body=体の集合, color=体色(RGB)。戻り値: {(X,Y): RGBA}。"""
    dark, light = rgba(color, 0.66), rgba(color, 1.25)
    out = {}
    if pattern == "stripes":
        out = {p: dark for p in body if (p[1] // 4) % 4 == 0}
    elif pattern == "belly":
        out = {p: light for p in body if ((p[0] + 0.5 - 32) / 12) ** 2 + ((p[1] + 0.5 - 46) / 10) ** 2 <= 1}
    elif pattern == "twotone":
        out = {p: dark for p in body if p[1] < 38}
    elif pattern == "ring":
        out = {p: dark for p in edge_of(body) if p in body}
    elif pattern == "spots":
        for sx, sy in ((22, 28), (42, 30), (32, 44), (20, 46), (44, 48), (32, 24)):
            for p in body:
                if (p[0] - sx) ** 2 + (p[1] - sy) ** 2 <= 5:
                    out[p] = dark
    return out


def draw_base(body, color, pattern):
    """体の本体（外周の線・明暗・模様）を作る。引数: body=体の集合, color=体色(RGB), pattern=模様名。戻り値: {(X,Y): RGBA}。"""
    edge = edge_of(body)
    canvas = shade_bands(body, color)
    canvas.update(paint_pattern(pattern, body, color))
    for p in edge:
        canvas[p] = rgba(color, 0.32)
    return canvas


def shadow_pixels(body):
    """体の下に落ちる影を作る。引数: body=体の集合。戻り値: {(X,Y): RGBA}。"""
    bottom = max(p[1] for p in body)
    cx = sum(p[0] for p in body) / len(body)
    return {(X, Y): SHADOW for X in range(SIZE) for Y in range(bottom + 1, min(SIZE, bottom + 4))
            if ((X + 0.5 - cx) / 14) ** 2 + ((Y - bottom - 1) / 2) ** 2 <= 1 and (X, Y) not in body}


def eye_pixels(style, color):
    """目を描く。引数: style=目の種類, color=体色(RGB, 白目の周りの線に使う)。戻り値: {(X,Y): RGBA}。"""
    s = {}
    for ex in (22, 40):
        if style == "dot":
            s.update({(ex + dx, 34 + dy): DARK for dx in (0, 1) for dy in (0, 1, 2)})
        elif style == "big":
            s.update({(ex + dx, 32 + dy): WHITE for dx in range(-1, 4) for dy in range(0, 6)})
            s.update({(ex + dx, 34 + dy): DARK for dx in (0, 1) for dy in (0, 1, 2, 3)})
            s[(ex - 1, 32)] = DARK
            s[(ex, 32)] = WHITE
        elif style == "sleepy":
            s.update({(ex + dx, 35): DARK for dx in (-1, 0, 1, 2)})
            s.update({(ex + dx, 36): DARK for dx in (0, 1)})
        elif style == "angry":
            s.update({(ex + dx, 33): DARK for dx in (-1, 0, 1, 2)})
            s.update({(ex + dx, 34 + dy): DARK for dx in (0, 1) for dy in (1, 2)})
        elif style == "star":
            s.update({(ex + dx, 34): DARK for dx in (-1, 0, 1, 2)})
            s.update({(ex, 33 + dy): DARK for dy in (0, 1, 2, 3)})
            s[(ex + 1, 33)] = WHITE
        elif style == "wink":
            if ex == 22:
                s.update({(ex + dx, 34 + dy): DARK for dx in (0, 1) for dy in (0, 1, 2)})
            else:
                s.update({(ex - 1, 36): DARK, (ex, 35): DARK, (ex + 1, 35): DARK, (ex + 2, 36): DARK})
        elif style == "tear":
            s.update({(ex + dx, 34 + dy): DARK for dx in (0, 1) for dy in (0, 1, 2)})
            s.update({(ex, 38): LIGHT_BLUE, (ex, 39): LIGHT_BLUE})
        elif style == "cyclops":
            if ex == 22:
                s.update({(32 + dx, 33 + dy): WHITE for dx in range(-3, 4) for dy in range(0, 7)})
                s.update({(32 + dx, 35 + dy): DARK for dx in (0, 1) for dy in (0, 1, 2)})
    return s


def mouth_pixels(style):
    """口を描く。引数: style=口の種類。戻り値: {(X,Y): RGBA}。"""
    smile = {(28, 42): DARK, (29, 43): DARK, (30, 44): DARK, (31, 44): DARK,
             (32, 44): DARK, (33, 44): DARK, (34, 43): DARK, (35, 42): DARK}
    if style == "smile":
        return smile
    if style == "open":
        return {(x, y): DARK for x in range(29, 35) for y in range(42, 47)}
    if style == "cat":
        return {(27, 42): DARK, (28, 43): DARK, (29, 44): DARK, (30, 43): DARK, (31, 42): DARK,
                (32, 43): DARK, (33, 42): DARK, (34, 43): DARK, (35, 44): DARK, (36, 43): DARK, (37, 42): DARK}
    if style == "tongue":
        m = dict(smile)
        m.update({(31, 46): PINK, (32, 46): PINK, (31, 45): PINK, (32, 45): PINK})
        return m
    if style == "sleepy":
        return {(x, 44): DARK for x in range(30, 36)}
    return {}


def accessory_pixels(kind, top, color):
    """付属品のピクセルを返す。引数: kind=付属品, top=体の一番上のY, color=体色(RGB)。戻り値: {(X,Y): RGBA}。"""
    s = {}
    if kind == "crown":
        s.update({(X, top - 2): GOLD for X in range(22, 43)})
        s.update({(X, top - 4): GOLD for X in (22, 32, 42)})
        s.update({(X, top - 3): GOLD for X in (22, 32, 42)})
    elif kind == "ears":
        for base in (18, 46):
            for k in range(8):
                for X in range(base - (3 - k // 3), base + (3 - k // 3) + 1):
                    s[(X, top - k)] = rgba(color, 0.9)
    elif kind == "horns":
        for k in range(10):
            s[(18 - k // 2, top - k)] = WHITE
            s[(46 + k // 2, top - k)] = WHITE
    elif kind == "leaf":
        for dx in range(-5, 6):
            for dy in range(-6, 2):
                if (dx / 5) ** 2 + ((dy + 2) / 4) ** 2 <= 1:
                    s[(32 + dx, top - 4 + dy)] = LEAF
        s[(32, top - 1)] = LEAF
    elif kind == "hat":
        s.update({(X, top - 2): DARK for X in range(14, 51)})
        s.update({(X, y): (59, 59, 79, 255) for X in range(22, 43) for y in range(top - 10, top - 2)})
    elif kind == "bag":
        s.update({(X, Y): BROWN for X in range(48, 58) for Y in range(40, 52)})
        s.update({(56, Y): (110, 66, 30, 255) for Y in range(40, 52)})
    elif kind == "wings":
        for cx in (10, 54):
            for dx in range(-8, 9):
                for dy in range(-12, 13):
                    if (dx / 8) ** 2 + (dy / 12) ** 2 <= 1:
                        s[(cx + dx, 38 + dy)] = LIGHT_BLUE
    elif kind == "tail":
        s.update({p: color_rgba(color) for p in ((56, 44), (58, 42), (60, 40), (61, 38), (58, 36), (56, 36))})
    elif kind == "antenna":
        s.update({(32, y): DARK for y in range(top - 10, top - 2)})
        s.update({(X, Y): RED for X in (31, 32) for Y in (top - 12, top - 11)})
    elif kind == "flower":
        s.update({(X, Y): PINK for X, Y in ((30, top - 4), (33, top - 4), (32, top - 6), (32, top - 2))})
        s[(32, top - 4)] = GOLD
    elif kind == "halo":
        for dx in range(-12, 13):
            for dy in range(-4, 5):
                if (dx / 12) ** 2 + (dy / 4) ** 2 <= 1 and (dx / 9) ** 2 + (dy / 2.4) ** 2 > 1:
                    s[(32 + dx, top - 8 + dy)] = GOLD
    elif kind == "shell":
        s.update({(X, Y): (100, 80, 60, 255) for X in range(SIZE) for Y in range(SIZE)
                  if ((X + 0.5 - 32) / 22) ** 2 + ((Y + 0.5 - 48) / 12) ** 2 <= 1 and Y >= 42})
    return s


def color_rgba(color):
    """RGB を RGBA にする。引数: color=RGB。戻り値: RGBA。"""
    return tuple(color) + (255,)


def build_canvas(row):
    """1体分の描画内容を作る。引数: row=仕様の欄（No・形・付属品・体色・模様・目・口）。戻り値: {(X,Y): RGBA}。"""
    _, shape, acc, hexcolor, pattern, eyes, mouth = row
    color = tuple(int(hexcolor[i:i + 2], 16) for i in (1, 3, 5))
    body = body_pixels(shape)
    if not body:
        return {}
    top = min(y for _, y in body)
    canvas = shadow_pixels(body)
    canvas.update(draw_base(body, color, pattern))
    canvas.update(accessory_pixels(acc, top, color))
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
