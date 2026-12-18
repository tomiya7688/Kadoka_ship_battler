# 船バトル設計

## 目的

Kadoka ship battler の船戦を、2D見下ろし・5対5・操作キャラ切替・Utility AI を前提に定義する。

参考にするのは『スライムもりもりドラゴンクエスト3 大海賊としっぽ団』の船バトルの骨格であり、数値やコンテンツをそのまま再現することは目的にしない。

## バトルの基本構造

1. 両船とも船体HPが残っている状態で砲撃戦を行う。
2. 船体HPが0になった船は「大破」状態になる。
3. どちらか一方でも大破すると、両船をつなぐ橋渡し部屋を通行可能にする。
4. 大破した船だけコアが攻撃可能になる。
5. コアHPが0になった船が敗北する。
6. 両船が大破した場合は、両方のコアが攻撃可能な状態で戦闘を続ける。

船体HPは勝敗条件ではなく、最終侵入フェーズを開くためのゲートとして扱う。

### バトル状態

船ごとに次の状態を持つ。

- `Intact`: 船体HP > 0。コアは保護される。
- `Breached`: 船体HP = 0。コアへの経路と攻撃判定を解放する。
- `CoreDestroyed`: コアHP = 0。敗北。

戦闘全体の橋状態は次で決める。

`bridgeOpen = playerShip.Breached || enemyShip.Breached`

橋が開いても、`Intact` 側のコアは攻撃できない。

## 敵船への侵入

### 船体HPが残っている間

通常の橋移動では侵入できない。

侵入手段は以下に限定する。

- キャラクター自身を大砲から発射する。
- キャラクター固有能力による侵入。
- 将来追加する特殊弾・特殊設備による侵入。

### どちらかの船が大破した後

橋渡し部屋が両方向に開く。歩いて相手船へ移動できる。

大破した側が一方的に攻め込まれるだけではなく、守る側も橋を使って反撃・妨害に出られる。

## 砲台

スラもり3を参考に、標準船は2種類の砲台を持つ設計とする。

- `DirectCannon`: 低い弾道。直線的で到達が速い。
- `ArcCannon`: 高い弾道。Directとは異なる飛行経路を取る。

砲台のワールド上の基準位置は全船種で共通とする。船種によって変わるのは部屋構造と弾出現地点であり、砲台アンカーと侵入口アンカーは共通です。

現在の1砲台プロトタイプは、2砲台対応の基盤へ段階的に置き換える。

### 2Dでの弾道表現

見た目は2D見下ろしだが、弾道には論理的な高さを持たせる。

```text
ProjectileFlight
├─ trajectory: Direct / Arc / Special
├─ progress: 0..1
├─ logicalHeight
├─ speed
├─ hardness
└─ collisionProfile
```

弾同士が衝突できるかは、画面上の座標だけではなく論理的な高さも含めて判定する。

これにより「同じタイミングで撃っても弾道を変えてすり抜けさせる」という選択を作れる。

## 弾と弾デッキ

### デッキ

- 1陣営25枠。
- 同じ弾種を複数登録可能。
- 25枠は確率テーブルではなく、実際に循環する25個の個体。
- 待機中の個体からランダムに出現する。
- 場、船員の所持、砲台、飛行中にある個体は待機抽選から除外する。
- 着弾、撃墜、時間切れなどで消滅するとデッキへ返却する。

### 弾データ

最低限、次を持つ。

```text
AmmoDefinition
├─ id
├─ damage
├─ weight
├─ hardness
├─ flightSpeed
├─ allowedTrajectories
└─ projectileBehaviour
```

レア度は持たない。

### 硬さ

硬さは「弾同士の衝突時にどちらが残るか」を決める共通パラメータとする。

ダメージ値とは独立させる。

具体的な硬さ同値時・硬さ差の処理式は、弾同士衝突の実装Issueで固定する。

## キャラクターを弾として撃つ

キャラクターも砲台へ装填可能なProjectileとして扱う。

```text
Crew
  -> CannonLoaded
  -> CharacterProjectile
  -> Flying
      -> ShotDown
      -> ReachEnemyShip
  -> Crew
```

キャラクター側には次を持たせる。

- `ProjectileHardness`
- 発射時の速度補正
- 使用可能な砲台／弾道
- 飛行中の固有挙動
- 敵船到達時の着地点・侵入挙動

通常キャラは敵船到達後に船員状態へ復帰する。特殊キャラは飛行中の迎撃、軌道変更などを拡張できる。

## 船定義

船種ごとの差を1つの定義から参照できるようにする。

```text
ShipDefinition
├─ id
├─ roomMap
├─ ammoSpawnLayout
├─ baseHullHp
├─ coreRoomId
├─ directCannonAnchor
├─ arcCannonAnchor
├─ boardingAnchor
└─ presentation
```

### 船種ごとに変わるもの

- 部屋構造
- ドア構造
- 弾出現地点
- 基本船体HP
- 見た目

### 全船種で共通にするもの

- 砲台アンカーの意味
- 侵入口アンカーの意味
- コア破壊による勝敗ルール
- 25枠デッキ
- 5人編成

船パーツによるHP・攻撃・速度補正は、将来の拡張点として `ShipStatModifiers` を分離しておく。現段階では必須機能にしない。

### 実装（純C#モデル）

- `ShipDefinition`（`Scripts/Runtime/Ships/ShipDefinition.cs`）は、部屋構造・弾出現地点・基本船体HP・コアの部屋・3つのアンカー・見た目IDを持ち、`Validate()` で整合性を検査します。コアの部屋が存在しない、アンカーが船体外または重なる、HPが0以下の定義は拒否します。
- `ShipCatalog` は検証済みの定義を船種IDで登録・取得します。重複IDと未登録IDは拒否します。
- `ShipKnowledge` はAIへ渡す既知情報です。自船は全部屋・全ドア・コアの部屋を返します。敵船は、観測済みの部屋と、両端が観測済みのドアだけを返し、コアの部屋は観測済みの時だけ明かします。船体HPは含めません。砲台・侵入口のアンカーは外から見える基準位置として常に含めます。
- `ShipKnowledge.ForEnemySightings` は、敵船員が実際に見た位置（ワールド座標）を `ShipPlacement` で船ローカルへ直し、その位置を含む部屋だけを観測済みとして `ForEnemy` のフィルタへ渡します。見ていない部屋・ドア・コアは返りません。
- 検証は `Tools/CI/Ships`（`dotnet run --project Tools/CI/Ships/ShipChecks.csproj --configuration Release`）です。本番JSONから台帳を組み立て、航路・弾配置の選択、アンカー位置、見えた位置によるフィルタを確認します。

### 実行経路の配線

- `ShipDefinition.cs` には、`ShipPlacement`（船ローカルとワールドの座標変換、約30行）、`ShipSpec` と `ShipFleetData`（船種のJSONデータと台帳の組み立て）も置いています。どれも船定義の読み込みと既知情報の作成だけに使う小さな従属型で、別ファイルにしても独立して再利用されないためです。いずれかが他の機能から使われるようになったら、型ごとのファイルへ分けます。
- 船種の選択は `Data/PrototypeShips.json`（`ShipFleetData`）が持ちます。`playerShip` / `enemyShip` が船種IDで、各船種は `mapType`（`PrototypeNavigation.json` の部屋構造）と `layoutId`（`PrototypeAmmo.json` の弾出現地点）を指します。`ShipFleetData.BuildCatalog` が検証済みの `ShipCatalog` を作ります。
- `BattlePrototype` は台帳から各陣営の `ShipDefinition` を取り出し、`BattleNavigation` の船種マップと弾出現地点（`CreateAmmoSpawner`）を定義から決めます。`PrototypeAmmo.json` の `playerLayout` / `enemyLayout` は旧来の `GetLayout` 用に残してあり、本番データでは船種定義と一致することをCIで確認します。
- 砲台の位置は定義のアンカーから決めます。プレイヤー船は `directCannonAnchor`、敵船は `arcCannonAnchor` で、侵入口は `BoardingAnchorWorld` で参照します。アンカーの意味は全船種で共通で、船種ごとに変わるのは位置だけです。
- 敵AIは `EnemyTacticalDirector.OwnShipKnowledge`（自船の全部屋・全ドア・コア）と `PlayerShipKnowledge`（敵船員が見た位置だけを根拠にしたフィルタ経由の情報）から既知マップを取得します。観測位置は `EnemyTeamPerception.PlayerSightings` に集めます。
- 未配線: 基本船体HP（`baseHullHp`）と見た目ID（`presentationId`）は、定義には持たせていますが、`ShipController` と描画にはまだ反映していません。

## 部屋と移動

船内はRoom Graphで表現する。

```text
ShipMap
  Room
   ├─ Door -> Room
   ├─ Door -> Room
   └─ Anchor
```

経路探索はキャラ能力を受け取る。

- 通常
- 飛行可能
- すり抜け可能

飛行・すり抜けは「移動可能経路」を変える能力であり、視界そのものを壁越しにしない。

## 船員の戦闘不能と復帰

船員HPが0になっても、その戦闘から永久退場にはしない。

```text
Active
  -> Downed
  -> Respawning
  -> Active
```

### Downed時

- 直接操作を解除する。
- AI判断とタスク予約を解除する。
- 所持中の弾をルールに従って地面へ落とす、またはデッキへ返却する。
- 砲台にキャラクターとして装填中なら装填状態を解除する。
- 飛行中に撃墜された場合も同じDownedへ入る。

### Respawn

- 復帰地点は原則として自船のCrew Spawn Anchor。
- 復帰時HPは満タンを基準とする。
- 復帰待ち時間は `BattleRules.CrewRespawnSeconds` で定義し、具体値はバランス調整で決める。
- 操作対象がDownedになった場合は、生存している別の味方へ自動で切り替える。
- コア破壊で戦闘終了した後は復帰しない。

キャラ固有の復帰速度差は初期実装では入れず、必要になった場合だけModifierとして追加する。

## 実装責務

### 純C#モデル

- Battle phase
- Ship state
- Ammo deck state
- Projectile collision rules
- Room graph
- Carry rules

### Unityコンポーネント

- 2D移動
- Collider2D
- 弾の表示と飛行
- アニメーション
- 入力
- カメラ
- Gizmo / Debug UI

ゲームルールをMonoBehaviourへ直接埋め込みすぎない。

## 参考にしたスラもり3の要素

- 水平／上向きの2砲台。
- 弾同士をぶつける攻防。
- 船体HP0後に船同士をつなぐ経路が開き、内部のエンジン破壊が最終勝利条件。
- 仲間がAIで動き、キャラごとに異なる命令を選べる。
- キャラクター自身を砲台で撃ち出して侵入できる。
- 船の種類・パーツにより性能や見た目が変わる。

Kadoka側では5対5、操作切替、重量制運搬、前方扇状視界、学習するUtility AIを追加する。

## 船員の戦闘不能・復帰の実装状況（Issue #40、最終確認日 2026-12-05）

`CrewMember` は、純C#の状態機械 `CrewLifecycleModel` を使います。実装は `Assets/KadokaShipBattler/Scripts/Runtime/Characters/CrewLifecycleModel.cs` です。

- 状態は Active → Downed → Respawning → Active です。倒れる処理と復帰の処理は、それぞれ1回だけ実行します。
- 倒れた時は所持弾を返却し、視界を消します。砲台に装填中の船員は、砲台から外します。
- 復帰時はHPを満タンにして生成位置へ戻し、乗り込み状態を解除します。コア破壊後は復帰しません。
- 復帰時間は戦闘データの `respawnSeconds` で指定します。省略時は10秒です。
- 検証は `Tools/CI` の gameplay チェックと PlayMode の `CrewLifecycleIntegrationTests` です。
