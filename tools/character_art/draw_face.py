"""目と口を描く部品。generate_character_art.py の build_canvas から使う。"""

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from art_common import DARK, LIGHT_BLUE, PINK, WHITE  # noqa: E402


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
