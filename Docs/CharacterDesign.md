# 仲間モンスターの設計

## 要約

仲間モンスターは、ゲームの世界ではモンスターで、100体の個性ある個体を用意します。役割や分類では分けません。一覧（名前・見た目・生態）は [仲間モンスター名簿](CharacterRoster.md) にあり、正本は `Docs/character_roster.tsv` です。

## コード上の試作

`Data/PrototypeCrew.json` には、動作確認用の5つの能力値があります。ids（`leader`・`gunner`・`carrier`・`scout`・`defender`）は、この試作の識別子にすぎず、個体の性格や役割を表しません。個体の能力値は、名簿とは別に個体ごとに決めます。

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
