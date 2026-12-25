#!/usr/bin/env python3
"""仲間モンスター100体の個性（多様性）を検査する。標準ライブラリのみで動く。

実行: python3 -I tools/check_character_variety.py
入力: Docs/character_art_spec.tsv（7列）、Docs/character_roster.tsv（4列）
違反があれば一覧を表示して終了コード 1 を返す。
"""
import collections
import colorsys
import itertools
import math
import os
import re
import sys

# 入力ファイルの場所と検査の基準値
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SPEC_PATH = os.path.join(ROOT, "Docs", "character_art_spec.tsv")
ROSTER_PATH = os.path.join(ROOT, "Docs", "character_roster.tsv")
COUNT = 100
SPEC_COLS = 7
ROSTER_COLS = 4
COLOR_RE = re.compile(r"^#[0-9A-Fa-f]{6}$")
MIN_DELTA_E = 10.0
TOP_CLOSE = 5
MAX_WHITE = 3
MAX_BLACK = 3
MIN_SHAPES = 12
MIN_EYES = 6
MIN_MOUTHS = 4
MAX_SAME_SHAPE = 11
MAX_SAME_ACCESSORY = 10
MAX_EARS = 8
ECO_PREFIX_LEN = 6

# spec の列番号（0始まり）
NO, SHAPE, ACCESSORY, COLOR, PATTERN, EYES, MOUTH = range(7)
# roster の列番号（0始まり）
RNAME, RLOOK, RECO = 1, 2, 3


# {"責務": "TSV を行ごとに読み、行番号付きの列リストにする", "引数": "path: TSV ファイルの絶対パス", "戻り値": "(行番号, 列リスト) のリスト。行番号は1始まり"}
def read_tsv(path):
    # 空行も行として残し、行数と列数の検査で検出する
    with open(path, encoding="utf-8") as f:
        lines = f.read().splitlines()
    return [(no, line.split("\t")) for no, line in enumerate(lines, start=1)]


# {"責務": "列数が期待どおりの行だけを取り出す", "引数": "rows: (行番号, 列リスト) のリスト、cols: 期待列数", "戻り値": "列数が一致する列リストのリスト"}
def valid_rows(rows, cols):
    return [fields for _, fields in rows if len(fields) == cols]


# {"責務": "行数・列数・No の連番（1〜100 が順に並ぶこと）を検査する", "引数": "rows: (行番号, 列リスト) のリスト、cols: 期待列数、label: 表示名", "戻り値": "違反メッセージのリスト"}
def check_format(rows, cols, label):
    problems = []
    if len(rows) != COUNT:
        problems.append(f"[形式] {label}: 行数 {len(rows)}（期待 {COUNT}）")
    for lineno, fields in rows:
        if len(fields) != cols:
            problems.append(f"[形式] {label}: {lineno}行目の列数 {len(fields)}（期待 {cols}）")
    for pos, (lineno, fields) in enumerate(rows, start=1):
        if fields[0].strip() != str(pos):
            problems.append(f"[形式] {label}: {lineno}行目の No が {fields[0]!r}（期待 {pos}）")
    return problems


# {"責務": "形（shape）と付属物（accessory）の組に重複が無いかを検査する", "引数": "rows: spec の有効な行のリスト", "戻り値": "違反メッセージのリスト"}
def check_shape_accessory(rows):
    groups = {}
    for fields in rows:
        groups.setdefault((fields[SHAPE], fields[ACCESSORY]), []).append(fields[NO])
    return [
        f"[形×付属] ({shape}, {acc}) が重複: No {', '.join(nos)}"
        for (shape, acc), nos in groups.items()
        if len(nos) > 1
    ]


# {"責務": "色列の書式（#RRGGBB）を検査し、正しい色だけを RGB 値に直す", "引数": "rows: spec の有効な行のリスト", "戻り値": "(No, 小文字の色コード, RGB タプル) のリストと違反メッセージのリストの組"}
def parse_colors(rows):
    parsed = []
    problems = []
    for fields in rows:
        color = fields[COLOR]
        if COLOR_RE.match(color):
            rgb = tuple(int(color[i:i + 2], 16) for i in (1, 3, 5))
            parsed.append((fields[NO], color.lower(), rgb))
        else:
            problems.append(f"[色] No {fields[NO]}: 書式が #RRGGBB ではない: {color!r}")
    return parsed, problems


# {"責務": "同じ色が複数の個体に使われていないかを検査する", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "違反メッセージのリスト"}
def check_color_duplicates(parsed):
    groups = {}
    for no, color, _ in parsed:
        groups.setdefault(color, []).append(no)
    return [
        f"[色] 同じ色 {color} が重複: No {', '.join(nos)}"
        for color, nos in groups.items()
        if len(nos) > 1
    ]


# {"責務": "sRGB の1成分（0〜255）を線形化する（ガンマ補正の逆変換）", "引数": "c: 0〜255 の整数", "戻り値": "0〜1 の線形値"}
def srgb_to_linear(c):
    v = c / 255
    if v <= 0.04045:
        return v / 12.92
    return ((v + 0.055) / 1.055) ** 2.4


# {"責務": "Lab 変換の非線形関数 f を求める", "引数": "t: 白色点で正規化した XYZ の成分", "戻り値": "f(t) の値"}
def lab_f(t):
    # CIE の定義どおり、閾値 (6/29)^3 未満は直線部で近似する
    delta = 6 / 29
    if t > delta ** 3:
        return t ** (1 / 3)
    return t / (3 * delta ** 2) + 4 / 29


# {"責務": "sRGB の色を CIE Lab（D65 基準白）に変換する", "引数": "rgb: (R, G, B) の 0〜255 の整数タプル", "戻り値": "(L, a, b) のタプル"}
def rgb_to_lab(rgb):
    r, g, b = (srgb_to_linear(c) for c in rgb)
    # sRGB（D65）の線形 RGB から XYZ への行列
    x = 0.4124564 * r + 0.3575761 * g + 0.1804375 * b
    y = 0.2126729 * r + 0.7151522 * g + 0.0721750 * b
    z = 0.0193339 * r + 0.1191920 * g + 0.9503041 * b
    # D65 の白色点（0.95047, 1.0, 1.08883）で正規化してから Lab に変換する
    fx, fy, fz = (lab_f(t / w) for t, w in ((x, 0.95047), (y, 1.0), (z, 1.08883)))
    return (116 * fy - 16, 500 * (fx - fy), 200 * (fy - fz))


# {"責務": "2つの Lab 色の色差 ΔE76（Lab 空間のユークリッド距離）を求める", "引数": "lab1, lab2: (L, a, b) のタプル", "戻り値": "色差 ΔE76"}
def delta_e76(lab1, lab2):
    return math.dist(lab1, lab2)


# {"責務": "色の一覧に Lab 値を付け、色差の計算に使える形にする", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "(No, 色コード, Lab) のリスト"}
def to_lab(parsed):
    return [(no, color, rgb_to_lab(rgb)) for no, color, rgb in parsed]


# {"責務": "全ての色の組について ΔE76 を求め、小さい順に並べる", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "(ΔE76, No A, 色A, No B, 色B) のリスト（ΔE76 の小さい順）。組が2つ未満なら空リスト"}
def color_pairs(parsed):
    labs = to_lab(parsed)
    pairs = [
        (delta_e76(la, lb), na, ca, nb, cb)
        for (na, ca, la), (nb, cb, lb) in itertools.combinations(labs, 2)
    ]
    pairs.sort()
    return pairs


# {"責務": "ΔE76 が下限未満の組を、件数・最小値・最も近い組の上位数件を並べた1件の要約にまとめる", "引数": "pairs: color_pairs の結果（ΔE76 の小さい順）", "戻り値": "違反メッセージのリスト（違反が無ければ空リスト）。要約は1件の複数行文字列"}
def check_color_distance(pairs):
    bad = [p for p in pairs if p[0] < MIN_DELTA_E]
    if not bad:
        return []
    lines = [
        f"[色] ΔE76 < {MIN_DELTA_E:g} の組: {len(bad)} 組（全 {len(pairs)} 組中）、最小 {bad[0][0]:.1f}",
        f"  最も近い組（上位 {min(TOP_CLOSE, len(bad))} 件）:",
    ]
    for de, na, ca, nb, cb in bad[:TOP_CLOSE]:
        lines.append(f"    No {na}({ca}) と No {nb}({cb}): ΔE76 {de:.1f}")
    return ["\n".join(lines)]


# {"責務": "白系（V≥0.9 かつ S≤0.15）と黒系（V≤0.2）の体数が上限以内かを検査する", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "違反メッセージのリスト"}
def check_tones(parsed):
    white = []
    black = []
    for no, _, rgb in parsed:
        _, sat, val = colorsys.rgb_to_hsv(*(c / 255 for c in rgb))
        if val >= 0.9 and sat <= 0.15:
            white.append(no)
        if val <= 0.2:
            black.append(no)
    problems = []
    if len(white) > MAX_WHITE:
        problems.append(f"[色調] 白系が {len(white)} 体（上限 {MAX_WHITE}）: No {', '.join(white)}")
    if len(black) > MAX_BLACK:
        problems.append(f"[色調] 黒系が {len(black)} 体（上限 {MAX_BLACK}）: No {', '.join(black)}")
    return problems


# {"責務": "形・目・口それぞれの種類数が下限以上かを検査する", "引数": "rows: spec の有効な行のリスト", "戻り値": "違反メッセージのリスト"}
def check_variety(rows):
    problems = []
    for label, idx, minimum in (("shape", SHAPE, MIN_SHAPES), ("eyes", EYES, MIN_EYES), ("mouth", MOUTH, MIN_MOUTHS)):
        kinds = {fields[idx] for fields in rows}
        if len(kinds) < minimum:
            problems.append(f"[種類] {label} が {len(kinds)} 種類（下限 {minimum}）")
    return problems


# {"責務": "同じ柄・同じ目・同じ口の組が無いかを検査する", "引数": "rows: spec の有効な行のリスト", "戻り値": "違反の説明のリスト（無ければ空）"}
def check_face_pattern(rows):
    groups = {}
    for fields in rows:
        groups.setdefault((fields[PATTERN], fields[EYES], fields[MOUTH]), []).append(fields[NO])
    return [
        f"[柄×目×口] ({pattern}, {eyes}, {mouth}) が重複: No {', '.join(nos)}"
        for (pattern, eyes, mouth), nos in groups.items()
        if len(nos) > 1
    ]


# {"責務": "同じ形・同じ付属品・耳の件数が上限を超えていないかを検査する", "引数": "rows: spec の有効な行のリスト", "戻り値": "違反の説明のリスト（無ければ空）"}
def check_caps(rows):
    problems = []
    shape_count = collections.Counter(fields[SHAPE] for fields in rows)
    for shape, count in shape_count.items():
        if count > MAX_SAME_SHAPE:
            problems.append(f"[上限] 形 {shape} が {count} 体（上限 {MAX_SAME_SHAPE}）")
    acc_count = collections.Counter(fields[ACCESSORY] for fields in rows if fields[ACCESSORY] != "none")
    for acc, count in acc_count.items():
        limit = MAX_EARS if acc == "ears" else MAX_SAME_ACCESSORY
        if count > limit:
            problems.append(f"[上限] 付属品 {acc} が {count} 体（上限 {limit}）")
    return problems


# {"責務": "roster の名前の重複と、生態の先頭6字の重複を検査する", "引数": "rows: roster の有効な行のリスト", "戻り値": "違反メッセージのリスト"}
def check_roster(rows):
    names = {}
    prefixes = {}
    for fields in rows:
        names.setdefault(fields[RNAME], []).append(fields[NO])
        prefixes.setdefault(fields[RECO][:ECO_PREFIX_LEN], []).append(fields[NO])
    problems = [
        f"[名前] 名前 {name} が重複: No {', '.join(nos)}"
        for name, nos in names.items()
        if len(nos) > 1
    ]
    problems += [
        f"[生態] 先頭{ECO_PREFIX_LEN}字 {prefix!r} が重複: No {', '.join(nos)}"
        for prefix, nos in prefixes.items()
        if len(nos) > 1
    ]
    return problems


# {"責務": "2つの表を読み、全検査を実行して結果を表示する", "引数": "なし（入力は既定のパス）", "戻り値": "終了コード（違反なし 0、違反あり・読込失敗 1）"}
def main():
    try:
        spec = read_tsv(SPEC_PATH)
        roster = read_tsv(ROSTER_PATH)
    except OSError as err:
        print(f"[読込] 入力ファイルを読めません: {err}")
        return 1
    spec_ok = valid_rows(spec, SPEC_COLS)
    roster_ok = valid_rows(roster, ROSTER_COLS)
    parsed, color_format_problems = parse_colors(spec_ok)
    pairs = color_pairs(parsed)
    problems = (
        check_format(spec, SPEC_COLS, "spec")
        + check_format(roster, ROSTER_COLS, "roster")
        + check_shape_accessory(spec_ok)
        + color_format_problems
        + check_color_duplicates(parsed)
        + check_color_distance(pairs)
        + check_tones(parsed)
        + check_variety(spec_ok)
        + check_caps(spec_ok)
        + check_face_pattern(spec_ok)
        + check_roster(roster_ok)
    )
    dist_text = "n/a" if not pairs else f"{pairs[0][0]:.1f}"
    print(f"参考: 形 {len({r[SHAPE] for r in spec_ok})} 種 / 目 {len({r[EYES] for r in spec_ok})} 種 / "
          f"口 {len({r[MOUTH] for r in spec_ok})} 種 / 色の最小 ΔE76 {dist_text}")
    if problems:
        print(f"違反 {len(problems)} 件:")
        for msg in problems:
            print(f"  - {msg}")
        return 1
    print(f"OK: 全検査に合格（{COUNT}体）")
    return 0


if __name__ == "__main__":
    sys.exit(main())
