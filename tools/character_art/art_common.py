"""仲間モンスターのドット絵で共有する定数と色の関数。generate_character_art.py と draw_*.py から使う。"""

SIZE = 64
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


def color_rgba(color):
    """RGB を RGBA にする。引数: color=RGB。戻り値: RGBA。"""
    return tuple(color) + (255,)
