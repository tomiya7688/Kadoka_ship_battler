# 効果音設計

## 要約

外部の音声素材を使わず、コードで波形を生成して効果音を鳴らします。拾う・装填・発射・命中・ダメージ・跳躍・勝利・敗北の8種類です。波形の生成は純C#の `ToneModel`、再生は `GameAudio`（MonoBehaviour）が担当します。`BattlePrototype` は変更せず、公開プロパティの変化を監視して鳴らします。

## 構成

| 要素 | 場所 | 役割 |
| --- | --- | --- |
| `SoundKind` | `Scripts/Runtime/Audio/SoundKind.cs` | 効果音の種類 |
| `ToneModel` | `Scripts/Runtime/Audio/ToneModel.cs` | 区間（波形・周波数・長さ・音量）から -0.9 から 0.9 のサンプル列を作る。UnityEngine に依存しない |
| `GameAudio` | `Scripts/Runtime/Audio/GameAudio.cs` | 生成した clip を保持し、状態の変化で再生する。Mキーで消音 |
| 検査 | `Tools/CI/Audio/AudioChecks.csproj` | 波形の範囲・長さ・再現性と不正引数を検査する |

## 初期化

親が `BattlePrototype` と同じ GameObject に追加して初期化します。

```csharp
var audio = battle.gameObject.AddComponent<GameAudio>();
audio.Initialize(battle);
```

未初期化の時に `GameAudio.Play(kind)` を呼んでも何もしません。

## 鳴らす条件

| 効果音 | 条件（公開状態の変化） |
| --- | --- |
| 拾う | 味方乗員の所持数の合計が増えた |
| 装填 | `PlayerCannon.IsLoaded` が false から true になった |
| 発射 | `PlayerCannon.IsLoaded` が true から false になった |
| 命中 | 敵船の船体と核の合計が減った |
| ダメージ | 自船の船体と核の合計が減った |
| 跳躍 | 現在は自動では鳴らない。公開状態がないため `GameAudio.Play(SoundKind.Jump)` を直接呼ぶ |
| 勝利・敗北 | `IsFinished` になった最初の更新で、`PlayerWon` により1回だけ鳴らす |

初回の更新は基準値を保存するだけで、音は鳴りません。

## 音量と消音

- `Volume`（0から1、既定 0.6）で再生音量を変えます。
- Mキーで消音を切り替えます。`SetMuted` でも設定できます。

## 検証

`dotnet run --project Tools/CI/Audio/AudioChecks.csproj -c Release` で、全種類の値が有限で上限内か、長さが0.03秒から1.5秒か、末尾が0付近に減衰するか、同じ入力で同じ配列か、不正な引数が例外になるかを確認します。

## 未実装・制約

- 跳躍は `CrewJumpModel` が実行時に使われておらず、公開状態がありません。跳躍を実装する時に `GameAudio.Play(SoundKind.Jump)` を呼ぶ接続が必要です。
- `PlayMode` での再生確認は未実施です。
- 既存ファイルは変更していません。`Docs/README.md` の目次への追加は未実施です。
