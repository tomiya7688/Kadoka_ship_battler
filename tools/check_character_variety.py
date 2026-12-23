#!/usr/bin/env python3
"""仲間モンスター100体の個性（多様性）を検査する。標準ライブラリのみで動く。

実行: python3 -I tools/check_character_variety.py
入力: Docs/character_art_spec.tsv（7列）、Docs/character_roster.tsv（4列）
違反があれば一覧を表示して終了コード 1 を返す。
"""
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
MIN_COLOR_DIST = 60.0
MAX_WHITE = 3
MAX_BLACK = 3
MIN_SHAPES = 12
MIN_EYES = 6
MIN_MOUTHS = 4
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


# {"責務": "全ての色の組について RGB のユークリッド距離が下限以上かを検査する", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "違反メッセージのリスト（距離が下限未満の組を全て列挙）"}
def check_color_distance(parsed):
    problems = []
    for (na, ca, ra), (nb, cb, rb) in itertools.combinations(parsed, 2):
        dist = math.dist(ra, rb)
        if dist < MIN_COLOR_DIST:
            problems.append(
                f"[色] No {na}({ca}) と No {nb}({cb}) の距離 {dist:.1f} < {MIN_COLOR_DIST:g}"
            )
    return problems


# {"責務": "色の組のうち最小のユークリッド距離を求める（報告用）", "引数": "parsed: (No, 色コード, RGB) のリスト", "戻り値": "最小距離。組が2つ未満なら None"}
def min_color_distance(parsed):
    dists = [math.dist(ra, rb) for (_, _, ra), (_, _, rb) in itertools.combinations(parsed, 2)]
    return min(dists) if dists else None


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
    problems = (
        check_format(spec, SPEC_COLS, "spec")
        + check_format(roster, ROSTER_COLS, "roster")
        + check_shape_accessory(spec_ok)
        + color_format_problems
        + check_color_duplicates(parsed)
        + check_color_distance(parsed)
        + check_tones(parsed)
        + check_variety(spec_ok)
        + check_roster(roster_ok)
    )
    dist = min_color_distance(parsed)
    dist_text = "n/a" if dist is None else f"{dist:.1f}"
    print(f"参考: 形 {len({r[SHAPE] for r in spec_ok})} 種 / 目 {len({r[EYES] for r in spec_ok})} 種 / "
          f"口 {len({r[MOUTH] for r in spec_ok})} 種 / 色の最小距離 {dist_text}")
    if problems:
        print(f"違反 {len(problems)} 件:")
        for msg in problems:
            print(f"  - {msg}")
        return 1
    print(f"OK: 全検査に合格（{COUNT}体）")
    return 0


if __name__ == "__main__":
    sys.exit(main())
