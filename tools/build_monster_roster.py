"""仲間モンスター100体の戦闘データ MonsterRoster.json を作る。

名前・見た目・生態は Docs/character_roster.tsv、能力は tools/roster/monster_design.tsv が正本。
体力だけは予算から逆算するので、全個体の総合点は同じになる。
使い方: python3 tools/build_monster_roster.py        （生成）
        python3 tools/build_monster_roster.py --check （生成物が最新かと規則を検査）
"""
import csv
import json
import sys
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
ROSTER = ROOT / "Docs/character_roster.tsv"
DESIGN = ROOT / "tools/roster/monster_design.tsv"
OUTPUT = ROOT / "Assets/KadokaShipBattler/Resources/MonsterRoster.json"

BUDGET = 285
HP_WEIGHT = 0.6
HP_MIN, HP_MAX = 40, 220
MODES = {"C": 1, "R": 2}


# {"責務":"能力値1体分の予算点（体力を除く）を返す","引数":["s: 能力値の辞書"],"戻り値":["点数"]}
def cost_without_hp(s):
    caps = s["capabilities"]
    reach = 16 if s["attackMode"] == 2 else 12
    return (14 * s["moveSpeed"] + 4 * s["carryCapacity"] + 8 * s["maxCarryCount"]
            + s["attackDamage"] + reach * s["attackRange"] + 8 * s["projectileHardness"]
            + 30 * s["canFly"] + 25 * s["canPhase"]
            + (8 if caps & 4 else 0) + (5 if caps & 16 else 0)
            + 10 * s["jumpAirSeconds"] + 40 * s["jumpInvulnerableSeconds"]
            + 8 * (4 - s["jumpCooldownSeconds"]) + 2 * (15 - s["respawnSeconds"]))


# {"責務":"設計の1行と名簿の1行から1体分のデータを作る","引数":["row: 設計の行","info: 名簿の行"],"戻り値":["個体の辞書"],"エラー":["体力が範囲外や値が不正ならValueError"]}
def build_one(row, info):
    flags = row["flags"]
    count, capacity = int(row["count"]), float(row["capacity"])
    damage = float(row["damage"])
    caps = 1 | (2 if count else 0) | (4 if count and "X" not in flags else 0) | (16 if "B" in flags else 0)
    stats = {
        "id": "m%03d" % int(row["no"]), "displayName": info[1], "maxHp": 0,
        "moveSpeed": float(row["speed"]), "carryCapacity": capacity, "maxCarryCount": count,
        "attackMode": MODES[row["mode"]], "attackDamage": damage, "attackRange": float(row["range"]),
        "projectileHardness": int(row["hardness"]), "canFly": "F" in flags, "canPhase": "P" in flags,
        "capabilities": caps, "combatSkill": min(10, round(damage / 5)),
        "carrySkill": min(10, round(capacity * 0.7 + count)), "respawnSeconds": float(row["respawn"]),
        "jumpAirSeconds": float(row["air"]), "jumpInvulnerableSeconds": float(row["invuln"]),
        "jumpCooldownSeconds": float(row["cooldown"]),
    }
    if not 0 <= stats["jumpInvulnerableSeconds"] <= stats["jumpAirSeconds"]:
        raise ValueError(stats["id"] + ": 無敵時間が跳躍時間を超えています")
    rest = cost_without_hp(stats)
    stats["maxHp"] = round((BUDGET - rest) / HP_WEIGHT)
    if not HP_MIN <= stats["maxHp"] <= HP_MAX:
        raise ValueError("%s %s: 体力が範囲外 %d（他の点 %.1f）" % (stats["id"], info[1], stats["maxHp"], rest))
    return {"no": int(row["no"]), "name": info[1], "appearance": info[2], "ecology": info[3],
            "reason": row["reason"], "cost": round(rest + HP_WEIGHT * stats["maxHp"], 2), "stats": stats}


# {"責務":"100体を組み立て、重複と上位互換が無いことを確かめる","引数":[],"戻り値":["JSON文字列"],"エラー":["規則違反はValueError"]}
def build():
    names = {r[0]: r for r in (line.split("\t") for line in ROSTER.read_text(encoding="utf-8").splitlines() if line)}
    with DESIGN.open(encoding="utf-8") as f:
        rows = list(csv.DictReader(f, delimiter="\t", quoting=csv.QUOTE_NONE))
    errors, monsters = [], []
    for row in rows:
        try:
            monsters.append(build_one(row, names[row["no"]]))
        except ValueError as error:
            errors.append(str(error))
    if [m["no"] for m in monsters] != list(range(1, 101)):
        errors.append("番号 1..100 が揃っていません")
    attacks = {}
    for m in monsters:
        s = m["stats"]
        key = (s["attackMode"], s["attackDamage"], s["attackRange"])
        if key in attacks:
            errors.append("攻撃が重複: %s と %s %s" % (attacks[key], s["id"], key))
        attacks[key] = s["id"]
    for a in monsters:
        for b in monsters:
            if a is not b and dominates(a["stats"], b["stats"]):
                errors.append("上位互換: %s > %s" % (a["stats"]["id"], b["stats"]["id"]))
    if errors:
        raise ValueError("\n".join(errors))
    head = '{\n  "budget": %d,\n  "monsters": [\n' % BUDGET
    body = ",\n".join("    " + json.dumps(m, ensure_ascii=False) for m in monsters)
    return head + body + "\n  ]\n}\n"


# {"責務":"aがbの完全な上位互換かを返す","処理":["全項目で劣らず、どれかで勝るかを調べる"],"引数":["a","b"],"戻り値":["真偽"]}
def dominates(a, b):
    higher = ["maxHp", "moveSpeed", "carryCapacity", "maxCarryCount", "attackDamage", "attackRange",
              "projectileHardness", "canFly", "canPhase", "jumpAirSeconds", "jumpInvulnerableSeconds"]
    lower = ["respawnSeconds", "jumpCooldownSeconds"]
    if a["attackMode"] != b["attackMode"] or a["capabilities"] & b["capabilities"] != b["capabilities"]:
        return False
    diffs = [a[k] - b[k] for k in higher] + [b[k] - a[k] for k in lower]
    return all(d >= 0 for d in diffs) and (any(d > 0 for d in diffs) or a["capabilities"] != b["capabilities"])


# {"責務":"Unity用のmetaを無ければ作る","引数":["path: 対象","body: 取込設定"],"戻り値":[],"副作用":{"file":"metaを書く"}}
def ensure_meta(path, body):
    meta = path.with_name(path.name + ".meta")
    if not meta.exists():
        guid = uuid.uuid5(uuid.NAMESPACE_URL, path.relative_to(ROOT).as_posix()).hex
        meta.write_text("fileFormatVersion: 2\nguid: %s\n%s" % (guid, body), encoding="utf-8")


# {"責務":"生成または検査を行う","引数":["--check: 書かずに検査する"],"戻り値":["終了コード"]}
def main():
    try:
        text = build()
    except ValueError as error:
        print(error)
        return 1
    if "--check" in sys.argv:
        if not OUTPUT.exists() or OUTPUT.read_text(encoding="utf-8") != text:
            print("MonsterRoster.json が古いです。python3 tools/build_monster_roster.py を実行してください。")
            return 1
        print("OK: 100体の予算・重複・上位互換・生成物を確認しました。")
        return 0
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    OUTPUT.write_text(text, encoding="utf-8")
    folder = "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    ensure_meta(OUTPUT.parent, folder)
    ensure_meta(OUTPUT, "TextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
    print("generated", OUTPUT.relative_to(ROOT))
    return 0


if __name__ == "__main__":
    sys.exit(main())
