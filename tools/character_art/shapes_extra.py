"""複数パーツからなる複雑な体の輪郭（32 単位座標）。generate_character_art.py から呼ぶ。"""


# {"責務": "楕円の内側判定。引数: u/v=点, cu/cv=中心, ru/rv=半径。戻り値: bool。", "引数": "u/v=点, cu/cv=中心, ru/rv=半径", "戻り値": "bool（点が形の内側か）"}
def _e(u, v, cu, cv, ru, rv):
    return ((u - cu) / ru) ** 2 + ((v - cv) / rv) ** 2 <= 1


# {"責務": "体の左右に三角の翼が張り出す形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _winged(u, v):
    body = _e(u, v, 16, 18, 8, 9)
    t = (v - 8) / 8
    wing = 0 <= t <= 1 and 7 <= abs(u - 16) <= 7 + 8 * (1 - t) ** 0.8 and v < 24 - abs(u - 16) * 0.4
    return body or wing


# {"責務": "丸い体の上に長い耳が2本立つ形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _eared(u, v):
    return _e(u, v, 16, 20, 10, 8) or _e(u, v, 10, 9, 2.8, 7) or _e(u, v, 22, 9, 2.8, 7)


# {"責務": "上縁に放射状の筋（ホタテ状の波）が並ぶ貝殻の形。口の欠けは使わない。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _shell(u, v):
    body = _e(u, v, 15, 18, 13, 9)
    ribs = any(_e(u, v, c, 9, 2.2, 2.2) for c in (8, 12, 16, 20, 24))
    return body and not (ribs and v < 10)


# {"責務": "右下に丸い穴が空いた体。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _holed(u, v):
    return _e(u, v, 16, 18, 12, 10) and not _e(u, v, 23, 23, 3.2, 3.2)


# {"責務": "丸い体から右へ細い尾が弧を描いて立ち上がる形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _tailed(u, v):
    body = _e(u, v, 12, 19, 8, 8)
    tail = _e(u, v, 21, 24, 4, 2.2) or _e(u, v, 26, 20, 2.2, 5) or _e(u, v, 25, 14, 3, 2.2)
    return body or tail


# {"責務": "上が狭く下が広い、段差のある3段の形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _stacked(u, v):
    return (abs(u - 16) <= 5 and 6 <= v < 12) or (abs(u - 16) <= 8 and 12 <= v < 19) or (abs(u - 16) <= 12 and 19 <= v <= 27)


# {"責務": "丸い体に背ビレ・胸ビレ・尾ビレが付いた形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _finned(u, v):
    body = _e(u, v, 14, 18, 9, 7)
    back = 0 < (v - 6) < 6 and abs(u - 12) <= (v - 6) * 0.7
    tail = u > 22 and abs(v - 18) <= (u - 22) * 1.1 and u < 29
    chest = 20 <= v <= 26 and 0 <= u - 10 <= 8 - (v - 20) and v > 23 + (u - 14) * 0 and abs(u - 12) < 4
    return body or back or tail or chest


# {"責務": "胴に左右の腕と下の2本足が付いた立ち姿。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _legged(u, v):
    body = _e(u, v, 16, 15, 8, 8)
    arms = 12 <= v <= 16 and 5 <= abs(u - 16) <= 12 and abs(v - 14) <= 2.2 - (abs(u - 16) - 8) * 0.0
    legs = 22 <= v <= 28 and (abs(u - 12) <= 2.5 or abs(u - 20) <= 2.5)
    return body or arms or legs or (20 <= v < 22 and abs(u - 16) <= 6)


# {"責務": "横長の体の左右に高く掲げた鋏、下に脚が並ぶ形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _crab(u, v):
    body = _e(u, v, 16, 20, 10, 6)
    claws = _e(u, v, 5, 11, 3.5, 4) or _e(u, v, 27, 11, 3.5, 4)
    arm = 11 <= v <= 18 and (abs(u - 8) <= 1.3 or abs(u - 24) <= 1.3)
    legs = 25 <= v <= 28 and (u % 5) < 2 and 7 <= u <= 25
    return body or claws or arm or legs


# {"責務": "右上を丸く欠いた非対称の三日月形。", "引数": "u, v: 32単位座標", "戻り値": "bool（点が形の内側か）"}
def _crescent(u, v):
    return _e(u, v, 15, 18, 12, 11) and not _e(u, v, 23, 12, 8, 7)


SHAPES = {"winged": _winged, "eared": _eared, "shell": _shell, "holed": _holed, "tailed": _tailed,
          "stacked": _stacked, "finned": _finned, "legged": _legged, "crab": _crab, "crescent": _crescent}
