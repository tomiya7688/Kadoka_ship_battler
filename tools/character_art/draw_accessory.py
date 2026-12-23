"""付属品（冠・耳・角・翼など）を描く部品。generate_character_art.py の build_canvas から使う。"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_common import BROWN, DARK, GOLD, LEAF, LIGHT_BLUE, PINK, RED, SIZE, WHITE, color_rgba, rgba  # noqa: E402


# {"責務": "王冠を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _crown(top, color):
    s = {}
    s.update({(X, top - 2): GOLD for X in range(22, 43)})
    s.update({(X, top - 4): GOLD for X in (22, 32, 42)})
    s.update({(X, top - 3): GOLD for X in (22, 32, 42)})
    return s


# {"責務": "体の両側に立つ耳を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _ears(top, color):
    s = {}
    for base in (18, 46):
        for k in range(8):
            for X in range(base - (3 - k // 3), base + (3 - k // 3) + 1):
                s[(X, top - k)] = rgba(color, 0.9)
    return s


# {"責務": "体の上に白い角を2本描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _horns(top, color):
    s = {}
    for k in range(10):
        s[(18 - k // 2, top - k)] = WHITE
        s[(46 + k // 2, top - k)] = WHITE
    return s


# {"責務": "頭の上の葉っぱを描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _leaf(top, color):
    s = {}
    for dx in range(-5, 6):
        for dy in range(-6, 2):
            if (dx / 5) ** 2 + ((dy + 2) / 4) ** 2 <= 1:
                s[(32 + dx, top - 4 + dy)] = LEAF
    s[(32, top - 1)] = LEAF
    return s


# {"責務": "つばの付いた帽子を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _hat(top, color):
    s = {}
    s.update({(X, top - 2): DARK for X in range(14, 51)})
    s.update({(X, y): (59, 59, 79, 255) for X in range(22, 43) for y in range(top - 10, top - 2)})
    return s


# {"責務": "体の横に茶色の袋を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _bag(top, color):
    s = {}
    s.update({(X, Y): BROWN for X in range(48, 58) for Y in range(40, 52)})
    s.update({(56, Y): (110, 66, 30, 255) for Y in range(40, 52)})
    return s


# {"責務": "体の左右に淡い翼を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _wings(top, color):
    s = {}
    for cx in (10, 54):
        for dx in range(-8, 9):
            for dy in range(-12, 13):
                if (dx / 8) ** 2 + (dy / 12) ** 2 <= 1:
                    s[(cx + dx, 38 + dy)] = LIGHT_BLUE
    return s


# {"責務": "体の右後ろにしっぽを描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _tail(top, color):
    return {p: color_rgba(color) for p in ((56, 44), (58, 42), (60, 40), (61, 38), (58, 36), (56, 36))}


# {"責務": "頭の上のアンテナを描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _antenna(top, color):
    s = {}
    s.update({(32, y): DARK for y in range(top - 10, top - 2)})
    s.update({(X, Y): RED for X in (31, 32) for Y in (top - 12, top - 11)})
    return s


# {"責務": "頭の横に花を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _flower(top, color):
    s = {}
    s.update({(X, Y): PINK for X, Y in ((30, top - 4), (33, top - 4), (32, top - 6), (32, top - 2))})
    s[(32, top - 4)] = GOLD
    return s


# {"責務": "頭の上に光の輪（ハロ）を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _halo(top, color):
    s = {}
    for dx in range(-12, 13):
        for dy in range(-4, 5):
            if (dx / 12) ** 2 + (dy / 4) ** 2 <= 1 and (dx / 9) ** 2 + (dy / 2.4) ** 2 > 1:
                s[(32 + dx, top - 8 + dy)] = GOLD
    return s


# {"責務": "体の下に貝殻を描く。", "引数": "top: 体の一番上のY, color: 体色(RGB)", "戻り値": "{(X,Y): RGBA}"}
def _shell(top, color):
    return {(X, Y): (100, 80, 60, 255) for X in range(SIZE) for Y in range(SIZE)
            if ((X + 0.5 - 32) / 22) ** 2 + ((Y + 0.5 - 48) / 12) ** 2 <= 1 and Y >= 42}


# {"責務": "付属品の種類名から描画関数を引く表。", "処理": "種類名ごとに描画関数を登録する", "補足": "表に無い種類は accessory_pixels で空の辞書になる"}
ACCESSORY_DRAWERS = {
    "crown": _crown,
    "ears": _ears,
    "horns": _horns,
    "leaf": _leaf,
    "hat": _hat,
    "bag": _bag,
    "wings": _wings,
    "tail": _tail,
    "antenna": _antenna,
    "flower": _flower,
    "halo": _halo,
    "shell": _shell,
}


def accessory_pixels(kind, top, color):
    """付属品のピクセルを返す。引数: kind=付属品, top=体の一番上のY, color=体色(RGB)。戻り値: {(X,Y): RGBA}。"""
    drawer = ACCESSORY_DRAWERS.get(kind)
    if drawer is None:
        return {}
    return drawer(top, color)
