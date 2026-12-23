"""体の形の内側判定（32 単位座標）。draw_body.py の body_pixels から使う。"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from shapes_extra import SHAPES as EXTRA_SHAPES  # noqa: E402


# {"責務": "楕円の形 blob の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_blob(u, v):
    return ((u - 16) / 11) ** 2 + ((v - 19) / 10) ** 2 <= 1


# {"責務": "縦長の楕円の形 tall の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_tall(u, v):
    return ((u - 16) / 8) ** 2 + ((v - 19) / 12) ** 2 <= 1


# {"責務": "横長の楕円の形 wide の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_wide(u, v):
    return ((u - 16) / 13) ** 2 + ((v - 19) / 8) ** 2 <= 1


# {"責務": "細長い楕円の形 long の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_long(u, v):
    return ((u - 16) / 14) ** 2 + ((v - 18) / 6) ** 2 <= 1


# {"責務": "角の丸い四角の形 square の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_square(u, v):
    return abs(u - 16) <= 10 and abs(v - 19) <= 9 and not (abs(u - 16) > 7.5 and abs(v - 19) > 6.5)


# {"責務": "しずく形 drop の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_drop(u, v):
    t = (v - 5) / 22
    return 0 < t < 1 and abs(u - 16) <= 11 * t ** 0.6


# {"責務": "キノコ形 mushroom（傘と軸）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_mushroom(u, v):
    cap = ((u - 16) / 13) ** 2 + ((v - 12) / 7) ** 2 <= 1 and v <= 14
    stem = abs(u - 16) <= 4.5 and 13 <= v <= 27
    return cap or stem


# {"責務": "鳥の形 bird（胴と頭）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_bird(u, v):
    body = ((u - 15) / 10) ** 2 + ((v - 19) / 7) ** 2 <= 1
    head = ((u - 22) / 5) ** 2 + ((v - 12) / 5) ** 2 <= 1
    return body or head


# {"責務": "四足の形 quad（胴と4本の脚のうち2本）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_quad(u, v):
    body = ((u - 16) / 9) ** 2 + ((v - 17) / 7) ** 2 <= 1
    legs = 23 <= v <= 28 and (abs(u - 10) <= 1.5 or abs(u - 22) <= 1.5)
    return body or legs


# {"責務": "おばけの形 ghost（頭・胴・裾）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_ghost(u, v):
    head = ((u - 16) / 10) ** 2 + ((v - 14) / 10) ** 2 <= 1 and v <= 14
    mid = 14 < v <= 23 and abs(u - 16) <= 10
    hem = 23 < v <= 28 and abs(u - 16) <= 10 and (int(u) // 4) % 2 == 0
    return head or mid or hem


# {"責務": "洋梨形 pear（上の円と下の大きい円）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_pear(u, v):
    top = ((u - 16) / 6) ** 2 + ((v - 12) / 6) ** 2 <= 1
    bottom = ((u - 16) / 11) ** 2 + ((v - 23) / 8) ** 2 <= 1
    return top or bottom


# {"責務": "魚の形 fish の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_fish(u, v):
    t = abs(u - 15) / 13
    return t <= 1 and abs(v - 19) <= 7 * (1 - t) ** 0.8 + 0.5


# {"責務": "ベル形 bell の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_bell(u, v):
    t = (v - 6) / 22
    return 0 < t < 1 and abs(u - 16) <= 12 * (t ** 1.4) and v < 27


# {"責務": "雲の形 cloud（3つの円の和）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_cloud(u, v):
    left = ((u - 11) / 6) ** 2 + ((v - 19) / 6) ** 2 <= 1
    right = ((u - 21) / 7) ** 2 + ((v - 17) / 7) ** 2 <= 1
    base = ((u - 16) / 11) ** 2 + ((v - 22) / 5) ** 2 <= 1
    return left or right or base


# {"責務": "直角三角の形 rtri の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_rtri(u, v):
    t = (v - 6) / 22
    return 0 < t < 1 and abs(u - 16) <= 12 * t and v > 6 + 22 * 0.1


# {"責務": "ドーム形 dome（半円の屋根と台座）の内側判定。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shape_dome(u, v):
    dome = ((u - 16) / 12) ** 2 + ((v - 21) / 9) ** 2 <= 1 and v <= 24
    base = 24 < v <= 26 and abs(u - 16) <= 12
    return dome or base


# {"責務": "形の名前から内側判定の関数を引く表。", "処理": "名前が表にあるものだけ登録する", "補足": "表に無い名前は inside で False になる"}
SHAPE_TESTS = {
    "blob": _shape_blob,
    "tall": _shape_tall,
    "wide": _shape_wide,
    "long": _shape_long,
    "square": _shape_square,
    "drop": _shape_drop,
    "mushroom": _shape_mushroom,
    "bird": _shape_bird,
    "quad": _shape_quad,
    "ghost": _shape_ghost,
    "pear": _shape_pear,
    "fish": _shape_fish,
    "bell": _shape_bell,
    "cloud": _shape_cloud,
    "rtri": _shape_rtri,
    "dome": _shape_dome,
}


def inside(shape, u, v):
    """32 単位座標 (u, v) が体の形の内側かを返す。引数: shape=形の名前, u/v=32単位の座標。戻り値: bool。"""
    if shape in EXTRA_SHAPES:
        return EXTRA_SHAPES[shape](u, v)
    test = SHAPE_TESTS.get(shape)
    if test is None:
        return False
    return test(u, v)
