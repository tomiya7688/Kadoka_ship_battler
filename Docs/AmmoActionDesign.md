# 弾の行動要求の設計

## 要約

弾を拾う・装填する・発射する操作は、人間のUI入力もAIの判断も、同じ型の要求（`AmmoActionRequest`）を1つの入口（`AmmoActionProcessor.Execute`）へ渡します。判定規則と状態の所有者を1か所にまとめ、人間とAIで規則がずれないようにします（Issue #33）。

## 背景と目的

行動ごとに人間用とAI用の処理を別々に持つと、ルールや例外判定が分散します。そこで、拾う→運ぶ→装填→発射の縦断スライスで、同じ要求と1つの入口を試し、利点が確認できた範囲だけ段階的に移します。

## 現在の仕様

- 要求は `AmmoActionRequest`（`Scripts/Runtime/Core/AmmoActions.cs`）です。型の種類は拾う、装填、発射、取り消しの4つです。人間のUI入力もAIの判断も、同じファクトリで要求を作ります。
- 要求の入口の判定と状態更新は `AmmoActionProcessor.Execute` が行います。この入口を通る操作は、拾う、装填、発射です。取り消し（`Cancel`）は要求の型と処理を持ちますが、本番コードからは呼びません（下の「取り消しの扱い」を参照）。能力違反、二重装填、戦闘不能、資源不足、味方撃ち、他陣営の砲台への装填は、理由を付けて拒否します。結果は `AmmoActionResult`（成功、または `AmmoActionFailure`）です。
- 状態の所有者は一意です。所持弾は `AmmoActor.Inventory`、装填済みの弾は `CannonState`、船体は `ShipBattleState` が持ちます。拾う操作、装填、発射の更新はプロセッサ経由です。発射は `CannonController.FireAt` が要求を作ります。戦闘不能になった船員が運んでいた弾は `CrewAmmoInventory.ReleaseAll` が山札へ戻します。
- 検証は `Tools/CI/Actions`（`dotnet run --project Tools/CI/Actions/ActionChecks.csproj --configuration Release`）です。
- 配線済み: 拾う操作（`CrewAmmoInventory.TryPickup`。AIの `VisionSensor.TryPickupVisible` と人間の拾う操作の両方が通ります）、装填（`CannonController.TryLoadFrom`）、発射（`CannonController.FireAt`）です。
- 発射の移行（#59）: 通常砲弾の発射も入口 `Fire` から行います。砲弾は飛翔体として着弾時にダメージを与えます。取り消し時の弾の返却は `AmmoShotModel.Cancel`、戦闘不能時の返却は `CrewMember` の `ReleaseAll` が行います。

## 評価記録（Issue #33、集計日 2026-12-18）

集計の根拠は、main に入った3つの変更（`3b79652`、`96cfb9d`、`78d5f12`）の差分です。

| 変更 | 内容 | 変更ファイル数 | テスト |
| --- | --- | --- | --- |
| `3b79652` | 型付き要求と入口の新設 | 7（`AmmoActions.cs` 167行を新設、`ActionChecks.cs` 150行を新設） | `Tools/CI/Actions` を新設 |
| `96cfb9d` | 拾う操作と装填を入口へ配線 | 実質4（`CrewAmmoInventory.cs`、`AmmoActions.cs`、`CannonController.cs`、本書の前身） | PlayMode 137件中136件合格（失敗1件は既知の `AmmoCarryTests`）。PR本文の記載で、再現していません |
| `78d5f12` | 発射を入口へ配線 | 3（`AmmoActions.cs`、`CannonController.cs`、`ActionChecks.cs`） | `ActionChecks` の発射の検証を追加 |

- 操作を1つ追加する費用: 発射の配線は3ファイルで済み、AIの制御部品と人間の入力部品は変更していません。
- 規則の一致: 拾う操作は人間とAIの両方が `CrewAmmoInventory.TryPickup` を通ります。装填と発射は `CannonController` を通ります。
- テスト範囲: `ActionChecks` が成功と、能力違反、null、重量超過、未所持、二重装填、味方撃ち、他陣営の砲台、取り消しの拒否・成功を、Unityなしで確認します。PlayMode は Unity ライセンスが無効のため、今回の集計では実行していません。
- 取り消しの扱い: 人間の操作にも AI の判断にも `Cancel` は設けません。参考にしたスラもり3では、運んだ弾を砲台へ投げ込むことが装填に当たり、途中で手放して取りやめる操作はありません。弾を砲台へ入れる操作は `Load` が担います。`AmmoShotModel.Cancel` は場面の破棄時の後片付けで、プレイヤーの操作ではありません。
- 注意: `96cfb9d` には意図しない `ProjectSettings` の18ファイルが混ざりましたが、現在の main には残っていません。

判断: 発射まで3ファイルで足りたため、この方式は縦断スライスの範囲で続けられます。`Cancel` の配線は行わないと決めたので、次の移行対象はありません。移行範囲を広げる前に、PlayMode の全件実行で振る舞いが変わらないことを確認します。

## 戦闘不能時の確認（Issue #33）

- 戦闘不能になった船員の所持弾は、`CrewMember.OnDowned` → `CrewAmmoInventory.ReleaseAll` → `AmmoCarryState.Clear` の順に山札へ戻ります。既存の `AmmoDeckTests.DeathReturnsEveryCarriedRoundAndClearsWeight` が確認しています。
- 戦闘不能の船員の拾う・装填は、人間もAIも `AmmoActionProcessor.Execute` の `ActorDown` で拒否されます。PlayMode の `AmmoCarryTests.DownedCarrierCannotLoadOrPickUpThroughTheSameEntry` で確認します（今回は Unity を実行していません）。
- 発射は `CannonController.FireAt` が装填済みの弾だけを扱い、操作する船員の生存は `CrewMember.Can`（生存を含む）で確かめてから呼びます。
- 未解決（AI 側の担当）: 戦闘不能の船員が持つ `TaskReservationBoard` の予約は、期限（60秒以内）まで残ります。次の評価で `CanReserve` が偽になると解放されますが、解放の契機は `CrewTaskAssignment` 側にあります。
- 残る注意: `AmmoActionKind.Cancel` は入口に残っていますが、本番コードからは呼びません。途中で弾を捨てる操作として使わないことを、ユーザー方針として守ります。
