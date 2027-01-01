#!/usr/bin/env python3
"""仲間モンスター100体の画像（Docs/CharacterArt）を Unity の Resources へ同期する。標準ライブラリのみで動く。

実行:
  python3 -I tools/sync_monster_sprites.py          # コピーと .meta の書き出し
  python3 -I tools/sync_monster_sprites.py --check  # 差分の検査だけ（書き換えない）
入力: Docs/CharacterArt/001.png 〜 100.png（PNG、幅と高さは同じ正方形）
出力: Assets/KadokaShipBattler/Resources/Monsters/001.png 〜 100.png と各 .meta、
      Resources/ と Monsters/ のフォルダ .meta
GUID は番号から uuid5 で決めるため、何度実行しても同じ値になる。
差分があれば --check は終了コード 1 を返す。
"""
import argparse
import os
import re
import struct
import sys
import uuid

# 入出力の場所と同期の基準値
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC_DIR = os.path.join(ROOT, "Docs", "CharacterArt")
RES_DIR = os.path.join(ROOT, "Assets", "KadokaShipBattler", "Resources")
DST_DIR = os.path.join(RES_DIR, "Monsters")
COUNT = 100
PNG_SIGNATURE = b"\x89PNG\r\n\x1a\n"
# 同期先にだけある番号付きPNGを見つけるための名前規則
NUMBERED_RE = re.compile(r"^(\d{3})\.png(\.meta)?$")
# GUID を決めるための名前空間（固定値。変えると全 .meta の GUID が変わる）
GUID_NAMESPACE = uuid.UUID("6b1f0c2e-3a47-4d58-9e61-2f0a7c5d8b41")


# PNGのIHDRから画像の幅と高さを読む。
# {
#   "責務": { "read_png_size": "PNGファイルのIHDRから幅と高さを取り出す" },
#   "処理": ["署名を確認する", "IHDRの幅と高さを読む"],
#   "引数": { "path": "PNGファイルの絶対パス" },
#   "戻り値": { "size": "(幅, 高さ) のタプル" },
#   "エラー": { "ValueError": "PNGの署名が無い、またはIHDRが無い" }
# }
def read_png_size(path):
    # 先頭の8バイトでPNGの署名を確認する
    with open(path, "rb") as f:
        head = f.read(24)
    if len(head) < 24 or head[:8] != PNG_SIGNATURE:
        raise ValueError("PNGではありません: " + path)
    # IHDRの幅と高さは 16〜24 バイト目にビッグエンディアンで入る
    width, height = struct.unpack(">II", head[16:24])
    return width, height


# 番号から決まる固定のGUIDを作る。
# {
#   "責務": { "stable_guid": "名前から再現可能なGUIDを作る" },
#   "処理": ["名前空間と名前からuuid5を作る", "32桁の小文字16進数にする"],
#   "引数": { "name": "GUIDの元になる名前（例: monster/001）" },
#   "戻り値": { "guid": "32桁の小文字16進数のGUID" }
# }
def stable_guid(name):
    return uuid.uuid5(GUID_NAMESPACE, name).hex


# 1体分の画像の .meta の本文を作る。
# {
#   "責務": { "sprite_meta_text": "Sprite(Single)・Point・無圧縮のテクスチャ .meta を作る" },
#   "処理": ["GUIDを番号から決める", "pixelsPerUnitに画像の幅を入れる", "Unityの.metaの形で本文を組み立てる"],
#   "引数": { "number": "モンスター番号（1〜100）", "width": "画像の幅（pixelsPerUnitに使う）" },
#   "戻り値": { "text": ".metaファイルの本文（末尾改行あり）" },
#   "補足": ["Unityが起動時に足りない項目を既定値で補うため、主要項目だけ書く"]
# }
def sprite_meta_text(number, width):
    guid = stable_guid("monster-sprite/%03d" % number)
    # 画素をそのまま表示するため Point フィルタと無圧縮にする
    return (
        "fileFormatVersion: 2\n"
        "guid: %s\n"
        "TextureImporter:\n"
        "  internalIDToNameTable: []\n"
        "  externalObjects: {}\n"
        "  serializedVersion: 13\n"
        "  mipmaps:\n"
        "    mipMapMode: 0\n"
        "    enableMipMap: 0\n"
        "    sRGBTexture: 1\n"
        "    linearTexture: 0\n"
        "    borderMipMap: 0\n"
        "  isReadable: 0\n"
        "  streamingMipmaps: 0\n"
        "  textureSettings:\n"
        "    serializedVersion: 2\n"
        "    filterMode: 0\n"
        "    aniso: 1\n"
        "    mipBias: -1\n"
        "    wrapU: 1\n"
        "    wrapV: 1\n"
        "    wrapW: 1\n"
        "  maxTextureSize: %d\n"
        "  textureFormat: -1\n"
        "  spriteMode: 1\n"
        "  spriteExtrude: 1\n"
        "  spriteMeshType: 1\n"
        "  alignment: 0\n"
        "  spritePivot: {x: 0.5, y: 0.5}\n"
        "  spritePixelsToUnits: %d\n"
        "  spriteBorder: {x: 0, y: 0, z: 0, w: 0}\n"
        "  alphaUsage: 1\n"
        "  alphaIsTransparency: 1\n"
        "  textureType: 8\n"
        "  textureShape: 1\n"
        "  platformSettings:\n"
        "  - serializedVersion: 4\n"
        "    buildTarget: DefaultTexturePlatform\n"
        "    maxTextureSize: %d\n"
        "    textureFormat: -1\n"
        "    textureCompression: 0\n"
        "    compressionQuality: 50\n"
        "    overridden: 0\n"
        "  spriteSheet:\n"
        "    serializedVersion: 2\n"
        "    sprites: []\n"
        "    outline: []\n"
        "    customData:\n"
        "    physicsShape: []\n"
        "    bones: []\n"
        "    internalID: 0\n"
        "    vertices: []\n"
        "    indices:\n"
        "    edges: []\n"
        "    weights: []\n"
        "    secondaryTextures: []\n"
        "  userData:\n"
        "  assetBundleName:\n"
        "  assetBundleVariant:\n"
    ) % (guid, width, width, width)


# フォルダの .meta の本文を作る。
# {
#   "責務": { "folder_meta_text": "Unityのフォルダとして認識される .meta の本文を作る" },
#   "処理": ["フォルダ名からGUIDを決める", "folderAsset付きのDefaultImporter形式で組み立てる"],
#   "引数": { "name": "フォルダの識別名（GUIDの元）" },
#   "戻り値": { "text": ".metaファイルの本文（末尾改行あり）" }
# }
def folder_meta_text(name):
    return (
        "fileFormatVersion: 2\n"
        "guid: %s\n"
        "folderAsset: yes\n"
        "DefaultImporter:\n"
        "  externalObjects: {}\n"
        "  userData:\n"
        "  assetBundleName:\n"
        "  assetBundleVariant:\n"
    ) % stable_guid("folder/" + name)


# 期待する同期結果（コピー元のバイト列と、書くべき .meta の本文）を番号ごとに作る。
# {
#   "責務": { "build_expectations": "同期後に存在すべきファイルとその内容を一覧にする" },
#   "処理": ["001〜100のPNGの存在を確認する", "PNGの幅から.metaの本文を作る", "フォルダ.metaの本文を加える"],
#   "戻り値": { "expected": "相対パスから(内容のバイト列, 説明)へのdict" },
#   "エラー": { "FileNotFoundError": "コピー元のPNGが1枚でも無い" }
# }
def build_expectations():
    expected = {}
    # フォルダの .meta（Resources と Monsters）
    expected[os.path.relpath(RES_DIR + ".meta", ROOT)] = folder_meta_text("Resources").encode("utf-8")
    expected[os.path.relpath(DST_DIR + ".meta", ROOT)] = folder_meta_text("Resources/Monsters").encode("utf-8")
    for number in range(1, COUNT + 1):
        name = "%03d.png" % number
        src = os.path.join(SRC_DIR, name)
        if not os.path.isfile(src):
            raise FileNotFoundError("コピー元がありません: " + src)
        # 画像の実体（Unityの同期先）
        with open(src, "rb") as f:
            data = f.read()
        # 画素数から pixelsPerUnit を決める
        width, _height = read_png_size(src)
        dst_rel = os.path.relpath(os.path.join(DST_DIR, name), ROOT)
        expected[dst_rel] = data
        expected[dst_rel + ".meta"] = sprite_meta_text(number, width).encode("utf-8")
    return expected


# 同期先のうち、期待に無い番号付きのPNG（と.meta）を探す。
# {
#   "責務": { "find_stale": "番号付きの同期先ファイルのうち、期待に無いものを探す" },
#   "処理": ["同期先フォルダを列挙する", "NNN.png と NNN.png.meta の名前に合うものを集める", "期待に無いものを返す"],
#   "引数": { "expected": "build_expectations が返した期待のdict" },
#   "戻り値": { "stale": "期待に無い同期先の相対パスの一覧" }
# }
def find_stale(expected):
    stale = []
    if not os.path.isdir(DST_DIR):
        return stale
    for name in sorted(os.listdir(DST_DIR)):
        if not NUMBERED_RE.match(name):
            continue
        rel = os.path.relpath(os.path.join(DST_DIR, name), ROOT)
        if rel not in expected:
            stale.append(rel)
    return stale


# 差分を検査する（書き換えはしない）。
# {
#   "責務": { "diff_report": "期待と実際の差分を、人が読める行の一覧にする" },
#   "処理": ["欠けているファイルを列挙する", "内容が違うファイルを列挙する", "期待に無い番号付きファイルを列挙する"],
#   "引数": { "expected": "build_expectations が返した期待のdict" },
#   "戻り値": { "problems": "差分の説明文の一覧（空なら一致）" }
# }
def diff_report(expected):
    problems = []
    for rel, content in sorted(expected.items()):
        path = os.path.join(ROOT, rel)
        if not os.path.isfile(path):
            problems.append("欠けています: " + rel)
            continue
        with open(path, "rb") as f:
            if f.read() != content:
                problems.append("内容が違います: " + rel)
    for rel in find_stale(expected):
        problems.append("期待に無い同期先があります: " + rel)
    return problems


# 期待どおりに同期する（コピーと .meta の書き出し、不要な番号付きファイルの削除）。
# {
#   "責務": { "apply_sync": "コピー元から同期先へ画像と.metaを書き、古い番号付きファイルを消す" },
#   "処理": ["同期先フォルダを作る", "内容が違うファイルだけ書き込む", "期待に無い番号付きファイルを削除する"],
#   "引数": { "expected": "build_expectations が返した期待のdict" },
#   "戻り値": { "changed": "書き換えた・削除した相対パスの一覧" },
#   "副作用": { "Assets/KadokaShipBattler/Resources/Monsters": "画像と.metaを書き込み、不要な番号付きファイルを削除する" }
# }
def apply_sync(expected):
    changed = []
    for rel, content in sorted(expected.items()):
        path = os.path.join(ROOT, rel)
        # 同じ内容なら書かず、Unityの再インポートを避ける
        if os.path.isfile(path):
            with open(path, "rb") as f:
                if f.read() == content:
                    continue
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(content)
        changed.append(rel)
    for rel in find_stale(expected):
        os.remove(os.path.join(ROOT, rel))
        changed.append(rel + "（削除）")
    return changed


# コマンドラインの引数を読み、同期または検査を実行する。
# {
#   "責務": { "main": "同期か検査かを選んで実行し、終了コードを返す" },
#   "処理": ["引数を読む", "期待一覧を作る", "--checkなら差分を表示する", "それ以外は同期して変更一覧を表示する"],
#   "引数": { "argv": "コマンドライン引数（省略時は sys.argv[1:]）" },
#   "戻り値": { "code": "0: 成功または差分なし、1: 差分あり、2: 入力の不備" }
# }
def main(argv=None):
    parser = argparse.ArgumentParser(description="Docs/CharacterArt の100枚を Resources/Monsters へ同期する")
    parser.add_argument("--check", action="store_true", help="差分を検査するだけで書き換えない")
    args = parser.parse_args(argv)
    try:
        expected = build_expectations()
    except (FileNotFoundError, ValueError) as err:
        print("入力エラー: %s" % err, file=sys.stderr)
        return 2
    if args.check:
        problems = diff_report(expected)
        if problems:
            for line in problems:
                print(line)
            print("差分が %d 件あります。tools/sync_monster_sprites.py を実行してください。" % len(problems))
            return 1
        print("同期済みです（%d体）。" % COUNT)
        return 0
    changed = apply_sync(expected)
    for rel in changed:
        print("更新: " + rel)
    print("同期完了: %d 件を更新しました。" % len(changed))
    return 0


if __name__ == "__main__":
    sys.exit(main())
