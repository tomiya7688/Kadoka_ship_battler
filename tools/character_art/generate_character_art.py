"""仲間モンスターの参考ドット絵を Dot Editor の Artwork API で生成する。

入力: Docs/character_roster.tsv（No・名前・見た目・生態のタブ区切り）
出力: Docs/CharacterArt/NNN.png（16x16 を 64px に拡大）と、確認用の一覧 sheet.png

使い方:
  DOT_EDITOR_SRC=/path/to/dot_editor/src python3 tools/character_art/generate_character_art.py
見た目は番号から決まる乱数で形・付属品・色・目を選ぶ参考案で、個体ごとの手描きではない。
"""

import os
import random
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ROSTER = ROOT / "Docs" / "character_roster.tsv"
OUT = ROOT / "Docs" / "CharacterArt"
SIZE = 16
EXPORT = 64
OUTLINE = (40, 40, 60, 255)
EYE = (255, 255, 255, 255)
PUPIL = (20, 20, 30, 255)
BODY_COLORS = [
    (255, 158, 187), (127, 211, 255), (255, 211, 110), (155, 224, 122),
    (197, 155, 255), (255, 159, 90), (111, 224, 208), (230, 224, 106),
    (240, 138, 138), (167, 182, 255), (216, 162, 122), (159, 209, 160),
]
SHAPES = ["round", "tall", "wide", "square", "drop"]
ACCESSORIES = ["none", "crown", "ears", "horns", "leaf", "hat", "bag", "wings", "tail", "antenna", "flower"]


def body_inside(kind, x, y):
    """体の形の内側かを返す。引数: kind=形の名前, x/y=ピクセル座標。戻り値: bool。"""
    px, py = x + 0.5, y + 0.5
    if kind == "round":
        return ((px - 8) / 6) ** 2 + ((py - 9) / 6) ** 2 <= 1
    if kind == "tall":
        return ((px - 8) / 5) ** 2 + ((py - 9) / 7) ** 2 <= 1
    if kind == "wide":
        return ((px - 8) / 7) ** 2 + ((py - 9) / 4.5) ** 2 <= 1
    if kind == "square":
        return abs(px - 8) <= 5.5 and abs(py - 9) <= 5.5
    if kind == "drop":
        return 3 <= y <= 14 and abs(px - 8) <= min(6, (y - 2) * 1.2)
    return False


def body_pixels(kind):
    """形の全ピクセルを集める。引数: kind=形の名前。戻り値: (x,y)の集合。"""
    return {(x, y) for x in range(SIZE) for y in range(SIZE) if body_inside(kind, x, y)}


def outline_pixels(body):
    """体の外周ピクセルを集める。引数: body=体の(x,y)集合。戻り値: (x,y)の集合。"""
    out = set()
    for x, y in body:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            if (x + dx, y + dy) not in body:
                out.add((x, y))
    return out


def accessory_pixels(kind, top, color):
    """付属品のピクセルと色を返す。引数: kind=付属品, top=体の一番上のy, color=体色。戻り値: {(x,y): 色}。"""
    t = top
    spots = {}
    if kind == "crown":
        for x in range(5, 12):
            spots[(x, t - 1)] = (245, 197, 66, 255)
        for x in (5, 8, 11):
            spots[(x, t - 2)] = (245, 197, 66, 255)
    elif kind == "ears":
        for p in ((3, t), (2, t - 1), (4, t - 1), (12, t), (13, t - 1), (11, t - 1)):
            spots[p] = color
    elif kind == "horns":
        for p in ((4, t - 1), (3, t - 2), (11, t - 1), (12, t - 2)):
            spots[p] = (238, 238, 238, 255)
    elif kind == "leaf":
        for p in ((8, t - 1), (7, t - 2), (8, t - 2), (9, t - 2)):
            spots[p] = (58, 166, 85, 255)
    elif kind == "hat":
        for x in range(5, 11):
            spots[(x, t - 1)] = (59, 59, 79, 255)
            spots[(x, t - 2)] = (59, 59, 79, 255)
    elif kind == "bag":
        for x in range(12, 15):
            for y in range(9, 13):
                spots[(x, y)] = (139, 90, 43, 255)
    elif kind == "wings":
        for x in range(0, 2):
            for y in range(8, 11):
                spots[(x, y)] = (201, 228, 255, 255)
                spots[(15 - x, y)] = (201, 228, 255, 255)
    elif kind == "tail":
        spots[(14, 12)] = color
        spots[(15, 11)] = color
    elif kind == "antenna":
        spots[(8, t - 1)] = (51, 51, 51, 255)
        spots[(8, t - 2)] = (51, 51, 51, 255)
        spots[(8, t - 3)] = (255, 90, 90, 255)
    elif kind == "flower":
        for p in ((6, t - 1), (7, t - 2), (9, t - 2), (8, t - 1)):
            spots[p] = (255, 143, 177, 255)
    return spots


def draw_monster(art, number):
    """1体分のドット絵を描く。引数: art=Artwork, number=番号（見た目の乱数の種）。戻り値: なし。"""
    rng = random.Random(number * 7919 + 13)
    kind = rng.choice(SHAPES)
    acc = rng.choice(ACCESSORIES)
    color = rng.choice(BODY_COLORS)
    eyes_big = rng.random() < 0.5
    body = body_pixels(kind)
    edge = outline_pixels(body)
    body_color = (*color, 255)
    outline = OUTLINE
    top = min(y for _, y in body)
    for x, y in body:
        art.paint(x, y, outline if (x, y) in edge else body_color)
    for (x, y), c in accessory_pixels(acc, top, body_color).items():
        if 0 <= x < SIZE and 0 <= y < SIZE:
            art.paint(x, y, c)
    draw_eyes(art, eyes_big)


def draw_eyes(art, big):
    """目を描く。引数: art=Artwork, big=大きい目かどうか。戻り値: なし。"""
    if big:
        for ex in (5, 9):
            for dx in (0, 1):
                for dy in (0, 1):
                    art.paint(ex + dx, 8 + dy, EYE)
            art.paint(ex + 1, 9, PUPIL)
    else:
        art.paint(6, 8, PUPIL)
        art.paint(9, 8, PUPIL)


def main():
    """名簿を読み、全体のドット絵と一覧シートを作る。引数: なし。戻り値: 終了コード。"""
    src = os.environ.get("DOT_EDITOR_SRC")
    if not src:
        print("DOT_EDITOR_SRC に dot_editor の src ディレクトリを指定してください", file=sys.stderr)
        return 2
    sys.path.insert(0, src)
    from dot_editor_api import Artwork

    OUT.mkdir(parents=True, exist_ok=True)
    rows = [line.split("\t") for line in ROSTER.read_text(encoding="utf-8").splitlines() if line]
    for row in rows:
        number = int(row[0])
        art = Artwork.new(SIZE, SIZE)
        draw_monster(art, number)
        art.export_png(OUT / f"{number:03d}.png", EXPORT)
    print(f"{len(rows)} 体のドット絵を {OUT} に出力しました")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
