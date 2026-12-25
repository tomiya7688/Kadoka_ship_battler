"""体の本体・模様・影を描く部品。generate_character_art.py の build_canvas から使う。"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_common import SHADOW, SIZE, rgba  # noqa: E402
from draw_shape import inside  # noqa: E402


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


def body_form(body):
    """体の縦横比から形の種類を決める（細長い・横に広い・それ以外）。引数: body=体の集合。戻り値: "tall"・"wide"・"blob" のいずれか。"""
    xs = [p[0] for p in body]
    ys = [p[1] for p in body]
    width = max(xs) - min(xs) + 1
    height = max(ys) - min(ys) + 1
    if height >= width * 1.25:  # 縦に細長い体（tall・eared など）
        return "tall"
    if width >= height * 1.5:   # 横に広い体（wide・winged・dome など）
        return "wide"
    return "blob"


def shape_form(shape):
    """体の形の名前（shape 列）から影の形の種類を決める。引数: shape=形の名前（blob・tall・wide など）。戻り値: "tall"・"wide"・"blob" のいずれか。"""
    if shape == "tall":
        return "tall"
    if shape == "wide":
        return "wide"
    return "blob"  # blob・eared・ghost など、それ以外は従来の丸い体の寸法


def shadow_geometry(body, shape=None):
    """体の外形と形の種類から影の中心・横半径・厚みを決める。引数: body=体の集合, shape=形の名前（None なら体の縦横比で判定）。戻り値: (cx, half, depth)。"""
    xs = [p[0] for p in body]
    width = max(xs) - min(xs) + 1
    cx = (max(xs) + min(xs) + 1) / 2  # 体の横幅の中心（ピクセル境界の座標）
    form = body_form(body) if shape is None else shape_form(shape)
    if form == "tall":
        half, depth = width / 2 + 1, 2  # 細長い体は影も狭くする
    elif form == "wide":
        half, depth = width / 2 + 4, 2  # 横に広い体は影を広く、厚みは薄くする
    else:
        half, depth = width / 2 + 2, (3 if width >= 36 else 2)  # 丸い体は今どおり
    return cx, half, depth


def column_bottoms(body):
    """各列の体の最下端 Y を集める。引数: body=体の集合。戻り値: {X: 最下端Y}。"""
    out = {}
    for X, Y in body:
        out[X] = max(out.get(X, Y), Y)
    return out


def shadow_pixels(body, shape=None):
    """体の下端の形に沿った楕円の影を作る。引数: body=体の集合, shape=形の名前（None なら体の縦横比で判定）。戻り値: {(X,Y): RGBA}。"""
    cx, half, depth = shadow_geometry(body, shape=shape)
    bottoms = column_bottoms(body)
    x_min, x_max = min(bottoms), max(bottoms)
    out = {}
    for X in range(SIZE):
        # 体の外の列は、もっとも近い体の列の最下端を基準にする
        base = bottoms[min(max(X, x_min), x_max)]
        for dy in range(1, depth + 1):
            Y = base + dy
            if Y >= SIZE or (X, Y) in body:
                continue
            if ((X + 0.5 - cx) / half) ** 2 + ((dy - 0.5) / depth) ** 2 <= 1:
                out[(X, Y)] = SHADOW
    return out
