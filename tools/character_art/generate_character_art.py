"""仲間モンスターの参考ドット絵（32x32）を Dot Editor の Artwork API で生成する。

入力: Docs/character_art_spec.tsv（No・形・付属品・体色・模様・目・口のタブ区切り）
出力: Docs/CharacterArt/NNN.png（32x32 を 128px に拡大）と、確認用の一覧 sheet.png
使い方: DOT_EDITOR_SRC=/path/to/dot_editor/src python3 tools/character_art/generate_character_art.py
"""

import math
import os
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
SPEC = ROOT / "Docs" / "character_art_spec.tsv"
OUT = ROOT / "Docs" / "CharacterArt"
SIZE = 32
EXPORT = 128
OUTLINE = (34, 34, 52, 255)
WHITE = (255, 255, 255, 255)
DARK = (22, 22, 32, 255)
GOLD = (245, 197, 66, 255)
PINK = (255, 143, 177, 255)
RED = (230, 70, 70, 255)
BROWN = (139, 90, 43, 255)
LEAF = (58, 166, 85, 255)
LIGHT_BLUE = (201, 228, 255, 255)
BLUE_RING = (120, 170, 230, 255)


def inside(shape, x, y):
    """体の形の内側かを返す。引数: shape=形の名前, x/y=ピクセル座標。戻り値: bool。"""
    px, py = x + 0.5, y + 0.5
    if shape == "blob":
        return ((px - 16) / 11) ** 2 + ((py - 19) / 10) ** 2 <= 1
    if shape == "tall":
        return ((px - 16) / 8) ** 2 + ((py - 19) / 12) ** 2 <= 1
    if shape == "wide":
        return ((px - 16) / 13) ** 2 + ((py - 19) / 8) ** 2 <= 1
    if shape == "long":
        return ((px - 16) / 14) ** 2 + ((py - 18) / 6) ** 2 <= 1
    if shape == "square":
        return abs(px - 16) <= 10 and abs(py - 19) <= 9 and not (abs(px - 16) > 7.5 and abs(py - 19) > 6.5)
    if shape == "drop":
        t = (py - 5) / 22
        return 0 < t < 1 and abs(px - 16) <= 11 * t ** 0.6
    if shape == "mushroom":
        cap = ((px - 16) / 13) ** 2 + ((py - 12) / 7) ** 2 <= 1 and py <= 14
        stem = abs(px - 16) <= 4.5 and 13 <= py <= 27
        return cap or stem
    if shape == "bird":
        body = ((px - 15) / 10) ** 2 + ((py - 19) / 7) ** 2 <= 1
        head = ((px - 22) / 5) ** 2 + ((py - 12) / 5) ** 2 <= 1
        return body or head
    if shape == "quad":
        body = ((px - 16) / 9) ** 2 + ((py - 17) / 7) ** 2 <= 1
        legs = 23 <= py <= 28 and (abs(px - 10) <= 1.5 or abs(px - 22) <= 1.5)
        return body or legs
    if shape == "ghost":
        head = ((px - 16) / 10) ** 2 + ((py - 14) / 10) ** 2 <= 1 and py <= 14
        mid = 14 < py <= 23 and abs(px - 16) <= 10
        hem = 23 < py <= 28 and abs(px - 16) <= 10 and (x // 4) % 2 == 0
        return head or mid or hem
    if shape == "dome":
        dome = ((px - 16) / 12) ** 2 + ((py - 21) / 9) ** 2 <= 1 and py <= 24
        base = 24 < py <= 26 and abs(px - 16) <= 12
        return dome or base
    return False


def body_pixels(shape):
    """形の全ピクセルを集める。引数: shape=形の名前。戻り値: (x,y)の集合。"""
    return {(x, y) for x in range(SIZE) for y in range(SIZE) if inside(shape, x, y)}


def edge_pixels(body, depth=1):
    """体の外周から depth ピクセル内側までを集める。引数: body=体の集合, depth=幅。戻り値: (x,y)の集合。"""
    layer = set(body)
    for _ in range(depth):
        layer = {p for p in layer if all((p[0] + dx, p[1] + dy) in layer for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))}
    return body - layer


def shade(color, factor):
    """色を明るさ factor 倍にする。引数: color=RGB, factor=倍率。戻り値: RGBA。"""
    return (min(255, int(color[0] * factor)), min(255, int(color[1] * factor)), min(255, int(color[2] * factor)), 255)


def volume_colors(body, edge, color):
    """左上から光が当たるとして、上を明るく・下右を暗くして立体感を出す。引数: body=体の集合, edge=外周の集合, color=体色(RGB)。戻り値: {(x,y): 色}。"""
    out = {}
    for x, y in body:
        if (x, y) in edge:
            continue
        base = shade(color, 1.1 if y < 15 else (0.92 if y > 24 else 1.0))
        if (x + 1, y) in edge or (x, y + 1) in edge or (x + 1, y + 1) in edge:
            base = shade(base, 0.78)
        elif (x - 1, y) in edge or (x, y - 1) in edge:
            base = shade(base, 1.22)
        out[(x, y)] = base
    return out


def paint_pattern(pattern, body, color):
    """体の模様を塗り分ける。引数: pattern=模様名, body=体の集合, color=体色(RGB)。戻り値: {(x,y): 色}。"""
    dark, light = shade(color, 0.72), shade(color, 1.22)
    out = {}
    if pattern == "stripes":
        out = {p: dark for p in body if (p[1] // 3) % 3 == 0}
    elif pattern == "belly":
        out = {p: light for p in body if ((p[0] + 0.5 - 16) / 6) ** 2 + ((p[1] + 0.5 - 23) / 5) ** 2 <= 1}
    elif pattern == "twotone":
        out = {p: dark for p in body if p[1] < 19}
    elif pattern == "ring":
        out = {p: dark for p in edge_pixels(body, 2)}
    elif pattern == "spots":
        spots = [(11, 14), (21, 15), (16, 22), (10, 22), (22, 23), (16, 12)]
        for sx, sy in spots:
            for p in body:
                if (p[0] - sx) ** 2 + (p[1] - sy) ** 2 <= 2.5:
                    out[p] = dark
    return out


def accessory_pixels(kind, top, color):
    """付属品のピクセルと色を返す。引数: kind=付属品, top=体の一番上のy, color=体色(RGBA)。戻り値: {(x,y): 色}。"""
    s = {}
    if kind == "crown":
        for x in range(11, 22):
            s[(x, top - 1)] = GOLD
        for x in (11, 16, 21):
            s[(x, top - 2)] = GOLD
            s[(x, top - 3)] = GOLD
    elif kind == "ears":
        for base in (9, 22):
            for k in range(5):
                half = (4 - k) // 2
                for x in range(base - half, base + half + 1):
                    s[(x, top - k)] = color
    elif kind == "horns":
        for k in range(6):
            s[(9 - k // 2, top - k)] = WHITE
            s[(23 + k // 2, top - k)] = WHITE
    elif kind == "leaf":
        for dx in range(-3, 4):
            for dy in range(-4, 1):
                if (dx / 3) ** 2 + (dy / 4) ** 2 <= 1:
                    s[(16 + dx, top - 3 + dy)] = LEAF
        s[(16, top - 1)] = LEAF
    elif kind == "hat":
        for x in range(8, 25):
            s[(x, top - 1)] = DARK
        for x in range(11, 22):
            for y in range(top - 6, top - 1):
                s[(x, y)] = (59, 59, 79, 255)
    elif kind == "bag":
        for x in range(24, 29):
            for y in range(20, 27):
                s[(x, y)] = BROWN
        for y in range(20, 27):
            s[(26, y)] = (110, 66, 30, 255)
    elif kind == "wings":
        for cx in (5, 27):
            for dx in range(-4, 5):
                for dy in range(-6, 7):
                    if (dx / 4) ** 2 + (dy / 6) ** 2 <= 1:
                        s[(cx + dx, 19 + dy)] = LIGHT_BLUE
    elif kind == "tail":
        for p in ((28, 22), (29, 21), (30, 20), (30, 19), (29, 18)):
            s[p] = color
    elif kind == "antenna":
        for y in range(top - 5, top - 1):
            s[(16, y)] = DARK
        s[(16, top - 6)] = RED
    elif kind == "flower":
        for p in ((15, top - 2), (17, top - 2), (16, top - 3), (16, top - 1)):
            s[p] = PINK
        s[(16, top - 2)] = GOLD
    elif kind == "halo":
        for dx in range(-6, 7):
            for dy in range(-2, 3):
                if (dx / 6) ** 2 + (dy / 2) ** 2 <= 1 and (dx / 4.5) ** 2 + (dy / 1.2) ** 2 > 1:
                    s[(16 + dx, top - 4 + dy)] = GOLD
    elif kind == "shell":
        for p in body_shell(top):
            s[p] = (100, 80, 60, 255)
    return s


def body_shell(top):
    """背中の甲羅の範囲を返す。引数: top=体の一番上のy。戻り値: (x,y)の集合。"""
    return {(x, y) for x in range(SIZE) for y in range(SIZE)
            if ((x + 0.5 - 16) / 11) ** 2 + ((y + 0.5 - 24) / 6) ** 2 <= 1 and y >= 21}


def eye_pixels(style):
    """目のピクセルを返す。引数: style=目の種類。戻り値: {(x,y): 色}。"""
    s = {}
    if style == "dot":
        for ex in (11, 19):
            s.update({(ex, 16): DARK, (ex + 1, 16): DARK, (ex, 17): DARK, (ex + 1, 17): DARK})
    elif style == "big":
        for ex in (9, 19):
            for x in range(ex, ex + 4):
                for y in range(15, 19):
                    s[(x, y)] = WHITE
            s.update({(ex + 1, 16): DARK, (ex + 2, 16): DARK, (ex + 1, 17): DARK, (ex + 2, 17): DARK})
    elif style == "sleepy":
        for ex in (10, 20):
            for x in range(ex, ex + 3):
                s[(x, 17)] = DARK
    elif style == "cyclops":
        for x in range(13, 19):
            for y in range(14, 20):
                s[(x, y)] = WHITE
        s.update({(15, 16): DARK, (16, 16): DARK, (15, 17): DARK, (16, 17): DARK})
    elif style == "angry":
        for ex in (11, 19):
            s.update({(ex, 17): DARK, (ex + 1, 17): DARK, (ex, 18): DARK, (ex + 1, 18): DARK})
        s.update({(9, 14): DARK, (10, 15): DARK, (22, 14): DARK, (21, 15): DARK})
    return s


def mouth_pixels(style):
    """口のピクセルを返す。引数: style=口の種類。戻り値: {(x,y): 色}。"""
    if style == "smile":
        return {(14, 22): DARK, (15, 23): DARK, (16, 23): DARK, (17, 23): DARK, (18, 22): DARK}
    if style == "open":
        return {(15, 22): DARK, (16, 22): DARK, (15, 23): DARK, (16, 23): DARK}
    if style == "cat":
        return {(14, 22): DARK, (15, 23): DARK, (16, 22): DARK, (17, 23): DARK, (18, 22): DARK}
    if style == "tongue":
        m = mouth_pixels("smile")
        m.update({(16, 24): PINK, (17, 24): PINK})
        return m
    return {}


def draw_monster(art, row):
    """1体分の参考絵を描く。引数: art=Artwork, row=仕様の欄（No・形・付属品・体色・模様・目・口）。戻り値: なし。"""
    _, shape, acc, hexcolor, pattern, eyes, mouth = row
    color = tuple(int(hexcolor[i:i + 2], 16) for i in (1, 3, 5))
    body = body_pixels(shape)
    if not body:
        return
    top = min(y for _, y in body)
    edge = edge_pixels(body, 1)
    canvas = volume_colors(body, edge, color)
    canvas.update(paint_pattern(pattern, body, color))
    canvas.update({p: OUTLINE for p in edge})
    canvas.update(accessory_pixels(acc, top, (*color, 255)))
    canvas.update(eye_pixels(eyes))
    canvas.update(mouth_pixels(mouth))
    for (x, y), c in canvas.items():
        if 0 <= x < SIZE and 0 <= y < SIZE:
            art.paint(x, y, c)


def main():
    """仕様を読み、全体のドット絵を作る。引数: なし。戻り値: 終了コード。"""
    src = os.environ.get("DOT_EDITOR_SRC")
    if not src:
        print("DOT_EDITOR_SRC に dot_editor の src ディレクトリを指定してください", file=sys.stderr)
        return 2
    sys.path.insert(0, src)
    from dot_editor_api import Artwork

    OUT.mkdir(parents=True, exist_ok=True)
    rows = [line.split("\t") for line in SPEC.read_text(encoding="utf-8").splitlines() if line]
    for row in rows:
        art = Artwork.new(SIZE, SIZE)
        draw_monster(art, row)
        art.export_png(OUT / f"{int(row[0]):03d}.png", EXPORT)
    print(f"{len(rows)} 体のドット絵を {OUT} に出力しました")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
