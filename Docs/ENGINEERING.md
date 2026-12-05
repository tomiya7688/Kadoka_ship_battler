# 検証コマンドと完了条件

要約: このリポジトリで変更を確認するコマンド、完了条件、依存方向をまとめます。状態は現行です。最終確認日は 2026-12-05 です。関連は [開発フロー](../開発フロー.md) と [AI方針](AiPolicies.md) です。

## 検証コマンド

リポジトリのルートで実行します。すべて終了コード 0 が合格です。

```powershell
dotnet run --project Tools/CI/GameplayChecks.csproj --configuration Release
dotnet run --project Tools/CI/Policies/PolicyChecks.csproj --configuration Release
dotnet run --project Tools/CI/Coordination/CoordinationChecks.csproj --configuration Release
dotnet run --project Tools/CI/Tactics/TacticsChecks.csproj --configuration Release
dotnet run --project Tools/CI/Projectiles/ProjectileChecks.csproj --configuration Release
dotnet run --project Tools/CI/Actions/ActionChecks.csproj --configuration Release
```

PlayMode は Unity Editor 6000.3.24f1 の batchmode で実行します。PC 全体の共通キュー（資源 `unity-editor`）を通します。`-nographics` は付けません。合否は結果 XML の `failed="0"` で判定します。

開発PCでは、次のようにキューへ登録します。キューは開発PCのローカル環境にあり、このリポジトリには含みません。キューがない環境では、`-Command` の中のコマンドを直接実行します。

実行の前に、環境変数 `UNITY_EDITOR_PATH` へ Unity Editor の実行ファイルのパスを設定します。キューを使わない場合も同じです。

```powershell
$env:UNITY_EDITOR_PATH = '<インストール先>/6000.3.24f1/Editor/Unity.exe'
```

```powershell
pwsh E:/projects/small_projects/shared-queue/Invoke-SharedQueue.ps1 -Resource unity-editor -Project Kadoka_ship_battler -WorkDir . -Command '& $env:UNITY_EDITOR_PATH -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults results.xml -logFile unity.log'
```

## 整形

変更した C# ファイルは、.NET SDK 付属の `dotnet format` で空白を整えます。確認は次のコマンドで行い、終了コード 0 が合格です。整形する時は `--verify-no-changes` を外します。

```powershell
dotnet format whitespace . --folder --verify-no-changes --include <変更した .cs ファイル>
```

命名などは [コーディング規約](../コーディング規約.md) に合わせます。行末の空白は `git diff --check` で確認します。

## 完了条件

- 上の dotnet チェックがすべて終了コード 0 です。
- Unity 側を変えた場合は PlayMode が `failed="0"` です。
- 対応する設計書を更新しています。

## 依存方向

`Runtime/Core` の純粋な規則は、`Characters`・`Ships`・`AI` の Unity コンポーネントから使われます。純粋な規則は dotnet チェックの対象なので、Unity の型へ依存させません。
