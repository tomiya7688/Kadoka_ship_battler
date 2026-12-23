# 仲間モンスターの設計

## 要約

仲間モンスターは、ゲームの世界ではモンスターで、100体の個性ある個体を用意します。役割や分類では分けません。
見た目は 64×64 のドット絵を pixel-cli（Dot Editor の CLI）で生成し、表示は 256px です。形・目・口・付属品・色は、個体ごとに重ならないよう割り当てます。
一覧（名前・見た目・生態）は [仲間モンスター名簿](CharacterRoster.md) にあり、正本は `Docs/character_roster.tsv` です。

## コード上の試作

`Data/PrototypeCrew.json` には、動作確認用の5つの能力値があります。ids（`leader`・`gunner`・`carrier`・`scout`・`defender`）は、この試作の識別子にすぎず、個体の性格や役割を表しません。個体の能力値は、名簿とは別に個体ごとに決めます。

## 見た目の仕様

見た目は、次の表の項目を組み合わせて作ります。値は `Docs/character_art_spec.tsv` の列に入り、`tools/character_art/generate_character_art.py` が読みます。

### 体の形（shape）

| 種類 | 値 | 元の定義 |
|------|-----|----------|
| 基本形 | blob・tall・wide・square・ghost・cloud・dome | `generate_character_art.py` |
| 複合形 | winged・eared・shell・holed・tailed・stacked・finned・legged・crab | `tools/character_art/shapes_extra.py` |

- crescent（三日月形）は割り当てから外しました。Pac-Man に見えるためです。定義は `shapes_extra.py` に残っていますが、使いません。

### 目（eyes）

| 値 | 意味 |
|----|------|
| dot | 小さな点の目 |
| big | 大きな目 |
| sleepy | 眠そうな目 |
| angry | 怒った目 |
| cyclops | 一つ目 |
| star | 星の目 |
| wink | ウインクの目 |
| tear | 涙の目 |

### 口（mouth）

| 値 | 意味 |
|----|------|
| smile | 笑顔 |
| open | 開いた口 |
| cat | 猫口 |
| tongue | 舌を出した口 |
| sleepy | 眠そうな口 |
| none | 口なし |

### 付属品（accessory）

- none（なし）
- crown（王冠）・ears（耳）・horns（角）・leaf（葉）・hat（帽子）
- bag（袋）・wings（翼）・tail（尾）・antenna（触角）・flower（花）
- halo（光輪）・shell（貝殻）

- 生態（`Docs/character_roster.tsv` の4列目）に持ち物が書かれた個体（10体）は、その持ち物を付属品に反映します。

### 色（color）

- 体色は `Docs/character_art_spec.tsv` の4列目に書きます。
- 方針: 色相を広く散らし、隣り合う個体の色の距離を確保します。白系・黒系は、それぞれ3体以内にします。
- 色は別の担当が個性を出すよう割り当て直しています。完了後の値は、この文書には書きません。

### 縁の陰影（rim light / shadow）

- 体の外周に、暗い線を一周引きます。
- 光は左上から当たるとします。体の内側の縁は、左側を明るく（体色の約1.2倍）、右側と下側を暗く（約0.7倍）します。外周から一段内側は、わずかに暗く（約0.9倍）します。

### 台座の影

- 体の一番下の直下に、薄い灰色（固定色）の楕円の影を描きます。影は体の下端から3ピクセル分です。

## 割り当てのルール

- **形と付属品の組は重複させない:** 同じ（形、付属品）の組を、二つ以上の個体に使いません。
- **生態の持ち物は付属品に反映する:** 生態欄に持ち物がある個体（10体）は、その持ち物を付属品に選びます。
- **目と口は生態の語から決める:** 生態欄の語（例: 眠る、怒る、笑う、泣く）から、目と口を選びます。語が決めにくい個体は、一つの目立つ特徴に合わせます。
- **色は個性を出すように決める:** 上の色の方針に従い、他の個体と近い色にしません。

**注意:** 現在の画像は、番号から決まる乱数で形・付属品・色・目を選んでいます（名簿の注意を参照）。上の「目と口は生態の語から決める」は、生成を直す時の基準です。

## 検査

`tools/check_character_variety.py` で次を確認します（別担当が作成中です。完成後に存在します）。

- 形と付属品の組が、100体の中で重複しない。
- 形が上の表の値だけで、crescent を使っていない。
- 目・口・付属品が上の表の値だけである。
- 生態に持ち物がある10体の付属品に、その持ち物が反映されている。
- 体色の色相が散らばり、隣り合う色の距離が一定以上ある。
- 白系・黒系の体色が、それぞれ3体以内である。

文書の検査は次で確認します。

- `python3 tools/check_docs.py`（超過0件）
- `python3 tools/check_links.py`（壊れたリンク0件）

## 補足

- 名前・見た目・生態は案です。ゲームの絵や表示名は、後で差し替えます。
- 能力値（体力、移動速度、運搬の数、攻撃の種類、射程、飛行、すり抜け）と、ジャンプの数値は、[船員の能力値](../Assets/KadokaShipBattler/Data/PrototypeCrew.json) と [プレイヤー操作の設計](PlayerControlDesign.md) を参照してください。

## 参考作品から取り入れる設計方針

参考にしたのは、公開されている解説文と開発者インタビューの要点です。絵や文章はそのまま写していません。

- **生態から先に作る:** [Monster Hunter の開発者の説明](https://vice.com/en/article/the-developers-of-monster-hunter-explain-what-its-like-to-build-monsters) では、ゲームの役割が先で、見た目はあとから付けます。本作の生態欄は、見た目より先に書きます。
- **生息地で見た目を決める:** [Monster Hunter の Tobi-Kadachi](https://gameinformer.com/b/features/archive/2017/11/15/monster-hunter-world-bestiary-day-2-the-shocking-tobi-kadachi.aspx) は、高湿度の密林を起点に作られました。生息地に合う色や形を選びます。
- **性格は一つの目立つ特徴に絞る:** [Yo-kai Watch の開発者インタビュー](https://gameinformer.com/b/features/archive/2015/11/05/learn-all-about-yo-kai-watch-from-level-5-president-akihiro-hino.aspx) では、各妖怪の強い個性が中心です。個性は一つの持ち物か仕草で見せます。
- **身近な物を元にする:** Yo-kai Watch は、物に魂が宿る考えを元にしています。持ち物を、道具や食べ物など身近な物から選びます。
- **生態の一文が見た目に出る:** [ポケモン図鑑の解説](https://www.appbank.net/?p=2489420) では、解説文の習性が設定になります。生態欄の行動を、見た目の一つに反映させます。
- **同じ系統は似せ、個体は変える:** [Digimon の進化](https://digimon.fandom.com/wiki/Digimon_(creature)) では、進化前後の形が近くなります。系統で色や形を揃え、個体ごとに持ち物で差を付けます。

**注意:** 上の出典の多くは公式資料ではなく、解説記事やファンの資料です。細かい数値や事実は、使う前に確認してください。
