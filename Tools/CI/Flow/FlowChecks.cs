using KadokaShipBattler.Flow;

var count = 0;

/* { "処理": "条件が偽なら検査名を示して失敗させます。", "引数": ["condition: 期待する条件", "name: 検査名"] } */
void Check(bool condition, string name)
{
    count++;
    if (!condition) throw new InvalidOperationException("Flow check failed: " + name);
}

var flow = new GameFlowModel();
Check(flow.Screen == GameScreen.Title && !flow.BattleRunning, "起動時はタイトルで戦闘停止");
Check(flow.Escape() == FlowAction.Ignored, "タイトルのEscは無効");
Check(flow.Pause() == FlowAction.Ignored && flow.Finish(true) == FlowAction.Ignored, "タイトルでは停止も決着もしない");
Check(flow.Rematch() == FlowAction.Ignored && flow.ToTitle() == FlowAction.Ignored, "タイトルから再戦しない");
Check(flow.TogglePractice() == FlowAction.Changed && flow.PracticeMode, "練習モードを選べる");
Check(flow.OpenHelp() == FlowAction.Changed && flow.Start(false) == FlowAction.Ignored, "説明中は開始しない");
Check(flow.Escape() == FlowAction.Changed && !flow.HelpOpen, "Escで説明を閉じる");
Check(flow.Start(false) == FlowAction.Changed && flow.Screen == GameScreen.Battle, "編成なしは戦闘へ");
Check(flow.HelpOpen && !flow.BattleRunning, "初回は操作説明を出して停止");
Check(flow.Finish(true) == FlowAction.Ignored, "説明中は決着しない");
Check(flow.CloseHelp() == FlowAction.Changed && flow.BattleRunning, "説明を閉じると開始");
Check(flow.TogglePractice() == FlowAction.Ignored, "戦闘中は練習モードを変えない");
Check(flow.Escape() == FlowAction.Changed && flow.Screen == GameScreen.Paused && !flow.BattleRunning, "Escで一時停止");
Check(flow.OpenHelp() == FlowAction.Changed && flow.Resume() == FlowAction.Ignored, "説明中は再開しない");
Check(flow.Escape() == FlowAction.Changed && flow.Screen == GameScreen.Paused, "説明を閉じても一時停止のまま");
Check(flow.Escape() == FlowAction.Changed && flow.BattleRunning, "Escで再開");
Check(flow.Finish(true) == FlowAction.Changed && flow.Screen == GameScreen.Result && flow.PlayerWon, "勝利で結果へ");
Check(!flow.BattleRunning && flow.Escape() == FlowAction.Ignored && flow.OpenHelp() == FlowAction.Ignored, "結果は停止して固定");
Check(flow.Rematch() == FlowAction.Reload && flow.BattleRunning && !flow.HelpOpen, "再戦は再読込して説明なし");
flow.SceneReloaded();
Check(flow.BattleRunning && flow.PracticeMode, "再読込後も状態を保つ");
flow.Finish(false);
Check(!flow.PlayerWon && flow.ToTitle() == FlowAction.Reload && flow.Screen == GameScreen.Title, "結果からタイトルへ");
flow.SceneReloaded();
Check(flow.Screen == GameScreen.Title && flow.PracticeMode, "タイトルは再読込後も保つ");
Check(flow.Start(true) == FlowAction.Changed && flow.Screen == GameScreen.Roster && !flow.BattleRunning, "編成ありは編成へ");
Check(flow.OpenHelp() == FlowAction.Ignored, "編成中は説明を重ねない");
Check(flow.Escape() == FlowAction.Changed && flow.Screen == GameScreen.Title, "編成のEscはタイトルへ");
flow.Start(true);
Check(flow.ConfirmRoster() == FlowAction.Reload && flow.BattleRunning, "編成確定は再読込して戦闘へ");
Check(flow.ConfirmRoster() == FlowAction.Ignored && flow.CancelRoster() == FlowAction.Ignored, "戦闘中の編成操作は無効");
flow.Pause();
flow.OpenHelp();
flow.SceneReloaded();
Check(flow.BattleRunning, "一時停止中のRキー再開始は戦闘へ戻る");
flow.Pause();
Check(flow.ToTitle() == FlowAction.Reload && flow.Screen == GameScreen.Title, "一時停止からタイトルへ");

var skipped = new GameFlowModel();
Check(skipped.SkipTitle() == FlowAction.Changed && skipped.BattleRunning, "タイトルと説明を飛ばす");
Check(skipped.SkipTitle() == FlowAction.Ignored, "戦闘中は飛ばさない");

Console.WriteLine($"Flow checks passed: {count}");
