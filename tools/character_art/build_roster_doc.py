"""名簿の TSV から Docs/CharacterRoster.md を作る。

入力: Docs/character_roster.tsv（No・名前・見た目・生態のタブ区切り）
出力: Docs/CharacterRoster.md（画像は Docs/CharacterArt/NNN.png を参照）
使い方: python3 tools/character_art/build_roster_doc.py
"""

from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ROSTER = ROOT / "Docs" / "character_roster.tsv"
OUT = ROOT / "Docs" / "CharacterRoster.md"

HEADER = """# 仲間モンスター名簿

## 要約

仲間モンスターは100体の個性ある個体で、役割や分類では分けない。各個体に名前・見た目・生態（100字程度）を持たせる。
見た目の画像は参考イメージで、ドット絵エディタ（Dot Editor）で番号ごとに生成した。能力値・攻撃・ジャンプは、この名簿とは別に個体ごとに決める。

## 注意

- 画像は参考です。手描きの個別デザインではなく、形・付属品・色・目・口は `Docs/character_art_spec.tsv` で決めています。
- 目と口は生態（`Docs/character_roster.tsv` の4列目）の語から選んでいます。
- 形と付属品の組は重複させません。色は色相グループで割り当て、隣り合う色の距離を確保しています。
- 生態の持ち物（10体）は付属品に反映しています。
- 生成手順は `tools/character_art/generate_character_art.py`、名簿の文書化は `tools/character_art/build_roster_doc.py` です。
- 名簿の正本は `Docs/character_roster.tsv` です。ここを直して、2つのスクリプトを実行します。

## 一覧

| No. | 画像 | 名前 | 見た目 | 生態 |
|---|---|---|---|---|
"""


def main():
    """TSV を読み、名簿の Markdown を書き出す。引数: なし。戻り値: なし。"""
    lines = []
    for raw in ROSTER.read_text(encoding="utf-8").splitlines():
        if not raw:
            continue
        no, name, look, eco = raw.split("\t")
        lines.append(f"| {int(no)} | ![{int(no):03d}](CharacterArt/{int(no):03d}.png) | {name} | {look} | {eco} |")
    OUT.write_text(HEADER + "\n".join(lines) + "\n", encoding="utf-8")
    print(f"{len(lines)} 体を {OUT} に書き出しました")


if __name__ == "__main__":
    main()
