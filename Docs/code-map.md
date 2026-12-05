# コードと設計書の対応表

要約: ソースコードと設計書の対応を一覧にします。状態は現行です。最終確認日は 2026-12-05 です。関連は [検証手順](ENGINEERING.md) と [検証の記録](verification/README.md) です。

パスは `Assets/KadokaShipBattler/` からの相対パスです。`Tools/CI` だけはリポジトリのルートからの相対パスです。掲載は主な範囲だけで、全ファイルではありません。

| コード | 設計書 | 主な確認 |
|---|---|---|
| `Scripts/Runtime/AI/`（方針と評価） | [チーム方針と個人方針](AiPolicies.md)、[船員 AI](CrewAiDesign.md) | `Tools/CI/Policies`、`Tests/PlayMode/AiPolicyTests.cs` |
| `Scripts/Runtime/AI/`（予約と観測共有） | [作業予約と情報共有](CrewCoordination.md) | `Tools/CI/Coordination` |
| `Scripts/Runtime/AI/`（敵の戦術） | [戦術ディレクター](EnemyTactics.md) | `Tools/CI/Tactics` |
| `Scripts/Runtime/Characters/`、`Data/PrototypeCrew.json` | [戦闘の設計](ShipBattleDesign.md)、[キャラクター弾](CharacterProjectile.md) | `Tools/CI/GameplayChecks.csproj`、`Tools/CI/Projectiles` |
| `Scripts/Runtime/Ammo/` | [弾の設計](ProjectileAmmoDesign.md)、[弾の衝突と効果](ProjectileClashEffectDesign.md) | `Tools/CI/Actions`、`Tools/CI/Projectiles` |
| `Scripts/Runtime/Ships/` | [戦闘の設計](ShipBattleDesign.md) | PlayMode テスト |
