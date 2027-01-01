# 画面の流れの設計

## 要約

初めて遊ぶ人が、タイトル→（編成）→対戦→結果→再戦またはタイトル、と迷わず進めるようにします。シーンは `BattlePrototype.unity` の1つのままで、シーンを変更せずに起動します。タイトル・操作説明・一時停止・結果の表示中は戦闘が進みません。

- 状態: 実装済み（Unity上の動作は未確認）
- 実装: `Assets/KadokaShipBattler/Scripts/Runtime/Flow/`
- 検証: `dotnet run --project Tools/CI/Flow/FlowChecks.csproj --configuration Release`

## 画面と遷移

| 画面 | 操作 | 行き先 |
| --- | --- | --- |
| タイトル | はじめる | 編成（未登録なら対戦） |
| 編成 | 確定 / 取消し・Esc | 対戦 / タイトル |
| 対戦 | Esc・一時停止ボタン | 一時停止 |
| 対戦 | 決着から1.2秒 | 結果 |
| 一時停止 | 戻る・Esc / やり直す / タイトルへ | 対戦 / 対戦 / タイトル |
| 結果 | もう一度戦う / タイトルへ | 対戦 / タイトル |

操作説明はタイトルと一時停止から開けます。最初の対戦の直前には自動で表示します。

## 難易度

選べるのは「練習モード」だけです。敵の砲撃・乗り込み・防衛攻撃を止め（`EnemyActionsEnabled`）、運搬と砲撃を落ち着いて覚えられます。数値を少し変えるだけの難易度は、遊びの変化が小さいため設けません。

## 構成

- `GameFlowModel`: 遷移と保持する状態です。UnityEngineに依存しません。
- `GameFlowController`: `timeScale`、入力の遮断、決着の検知、再読込を扱います。シーン再読込をまたいで常駐するため、状態が残ります。
- `GameFlowView`: IMGUIの描画です。
- `GameFlowBoot`: `RuntimeInitializeOnLoadMethod` で起動します。

`timeScale` が0でも装填や攻撃の入力は実行できるため、戦闘中以外は船員の入力元を遮断します。

## タイトルを飛ばす仕組み

- 起動直後のシーンに戦闘がなければ起動しません。PlayModeテストは専用の初期シーンから始まるため、影響を受けません。
- バッチ実行では起動しません。
- コマンドライン引数 `-skipTitle` では、対戦から始めます。一時停止と結果は使えます。

## 編成画面の接続

`IRosterStage`（`Open` と `Draw`）を実装し、起動時に `GameFlowBoot.RosterStage` へ登録します。確定後は戦闘シーンを再読込します。選んだ編成を戦闘へ渡す処理は、編成側と `BattlePrototype` の接続が必要です。
