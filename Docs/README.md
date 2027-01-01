# 設計書の目次

- 目的: 設計書の入口です。変更する機能の設計書へ、この表から辿ります。
- 状態: 運用中
- 最終確認日: 2026-12-02
- 関連: [AGENTS.md](../AGENTS.md)、[コーディング規約](../コーディング規約.md)、[開発フロー](../開発フロー.md)

## 設計書の一覧

| 作業の種類 | 最初に読む設計書 | 主な実装 | 検証 |
| --- | --- | --- | --- |
| 船の戦闘ループ、船体HPとコア、橋 | [ShipBattleDesign.md](ShipBattleDesign.md) | `Scripts/Runtime/Core`、`Scripts/Runtime/Ships` | `Tools/CI/Program.cs` |
| 船員の戦闘不能・復帰 | [ShipBattleDesign.md](ShipBattleDesign.md) | `Scripts/Runtime/Characters/CrewLifecycleModel.cs` | `Tools/CI/Program.cs` |
| キャラクターの弾、耐久、弾道 | [CharacterProjectile.md](CharacterProjectile.md) | `Scripts/Runtime/Characters/CharacterProjectileModel.cs`、`Scripts/Runtime/Ammo/ProjectileTrajectory.cs` | `Tools/CI/Projectiles` |
| 弾薬、特殊効果、組み合わせ | [ProjectileAmmoDesign.md](ProjectileAmmoDesign.md)、[ProjectileClashEffectDesign.md](ProjectileClashEffectDesign.md)、[ProjectileEffectExamples.md](ProjectileEffectExamples.md) | `Scripts/Runtime/Ammo` | `Tools/CI/Projectiles` |
| 船員のAI全体 | [CrewAiDesign.md](CrewAiDesign.md) | `Scripts/Runtime/AI` | `Tools/CI/Program.cs` |
| 弾の行動要求（拾う・装填・発射の共通の入口） | [AmmoActionDesign.md](AmmoActionDesign.md) | `Scripts/Runtime/Core/AmmoActions.cs` | `Tools/CI/Actions` |
| プレイヤーの操作（移動・攻撃・投げる・ジャンプ・弾を持つ・操作切替） | [PlayerControlDesign.md](PlayerControlDesign.md) | `Scripts/Runtime/Characters/CrewInput.cs` | — |
| 仲間モンスターの設計（試作の識別子） | [CharacterDesign.md](CharacterDesign.md) | `Data/PrototypeCrew.json` | — |
| 仲間モンスター100体の一覧（案） | [CharacterRoster.md](CharacterRoster.md) | `Data/PrototypeCrew.json` | — |
| 仲間モンスター100体の能力値と編成選択 | [MonsterStatsDesign.md](MonsterStatsDesign.md) | `Scripts/Runtime/Roster`、`tools/build_monster_roster.py` | `Tools/CI/Roster` |
| 開発者ツール（キャラクター登録と pixel-cli） | [DevToolsDesign.md](DevToolsDesign.md) | `Scripts/DevTools` | `Tools/CI/DevToolsChecks.cs`、`tools/check_devtools_separation.py` |
| チーム方針・個人方針・固有方針 | [AiPolicies.md](AiPolicies.md) | `Scripts/Runtime/AI/AiPolicy*.cs` | `Tools/CI/Policies` |
| 作業予約・観測共有 | [CrewCoordination.md](CrewCoordination.md) | `Scripts/Runtime/AI/TaskReservation*.cs`、`SharedObservationBoard.cs` | `Tools/CI/Coordination` |
| 敵チームの戦術 | [EnemyTactics.md](EnemyTactics.md) | `Scripts/Runtime/AI/EnemyTactical*.cs` | `Tools/CI/Tactics` |
| タイトル・一時停止・結果の画面の流れ | [GameFlowDesign.md](GameFlowDesign.md) | `Scripts/Runtime/Flow` | `Tools/CI/Flow` |
| 効果音 | [AudioDesign.md](AudioDesign.md) | `Scripts/Runtime/Audio` | `Tools/CI/Audio` |

実装パスはすべて `Assets/KadokaShipBattler/` からの相対です。PlayModeテストは `Assets/KadokaShipBattler/Tests/PlayMode` にあります。

## 検証コマンド

純C#の検証は、リポジトリ直下で次のとおり実行します。どれも Unity を必要としません。

```text
dotnet run --project Tools/CI/GameplayChecks.csproj --configuration Release
dotnet run --project Tools/CI/Projectiles/ProjectileChecks.csproj --configuration Release
dotnet run --project Tools/CI/Policies/PolicyChecks.csproj --configuration Release
dotnet run --project Tools/CI/Coordination/CoordinationChecks.csproj --configuration Release
dotnet run --project Tools/CI/Tactics/TacticsChecks.csproj --configuration Release
```

PlayModeテストは Unity が必要で、`UNITY_EDITOR_PATH` の Unity を共有キュー（資源 `unity-editor`）経由で実行します。結果は成功・失敗・未実行・未確認を区別して報告します。

## 探索を止める条件

- 変更対象の設計書、実装、関連する検証が1つずつ見つかり、Issue の完了条件と対応づけられたら、それ以上の全体探索をしません。
- `Library`、`Temp`、`obj`、`bin`、`*.meta`、生成された `.csproj` は読みません。Unity のアセットは、変更対象の `.cs` とその設計書を先に読み、必要なものだけを開きます。
- 同じ説明を複数の文書へコピーせず、正本の設計書へリンクします。
