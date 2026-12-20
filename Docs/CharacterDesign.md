# 仲間モンスターの設計

## 要約

仲間モンスターは、ゲームの世界ではモンスターで、100体の個性ある個体を用意します。役割や分類では分けません。一覧（名前・見た目・生態）は [仲間モンスター名簿](CharacterRoster.md) にあり、正本は `Docs/character_roster.tsv` です。

## コード上の試作

`Data/PrototypeCrew.json` には、動作確認用の5つの能力値があります。ids（`leader`・`gunner`・`carrier`・`scout`・`defender`）は、この試作の識別子にすぎず、個体の性格や役割を表しません。個体の能力値は、名簿とは別に個体ごとに決めます。

## 補足

- 名前・見た目・生態は案です。ゲームの絵や表示名は、後で差し替えます。
- 能力値（体力、移動速度、運搬の数、攻撃の種類、射程、飛行、すり抜け）と、ジャンプの数値は、[船員の能力値](../Assets/KadokaShipBattler/Data/PrototypeCrew.json) と [プレイヤー操作の設計](PlayerControlDesign.md) を参照してください。
