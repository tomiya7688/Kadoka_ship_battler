using UnityEngine;

namespace KadokaShipBattler.Flow
{
    /* { "責務": "タイトル・一時停止・操作説明・結果の画面をIMGUIで描画します。", "補足": "戦闘のHUDより手前に描き、下の画面へのクリックを遮ります。" } */
    public sealed class GameFlowView : MonoBehaviour
    {
        private const float Width = 520f;
        private const float Height = 460f;
        private GameFlowController flow;
        private bool rosterOpened;

        /* { "処理": "描画対象の制御役を設定します。" } */
        public void Initialize(GameFlowController owner) => flow = owner;

        /* { "処理": "現在の画面を描画します。戦闘中は一時停止ボタンだけを出します。" } */
        private void OnGUI()
        {
            if (flow == null) return;
            GUI.depth = -100;
            var model = flow.Model;
            if (model.Screen != GameScreen.Roster) rosterOpened = false;
            if (model.BattleRunning)
            {
                if (GUI.Button(new Rect(Screen.width - 160, Screen.height - 40, 150, 30), "一時停止 [Esc]")) flow.Perform(model.Pause());
                return;
            }
            var previous = GUI.color;
            GUI.color = new Color(0.02f, 0.04f, 0.1f, model.Screen == GameScreen.Title || model.Screen == GameScreen.Roster ? 0.97f : 0.75f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = previous;
            if (model.Screen == GameScreen.Roster && !model.HelpOpen) DrawRoster();
            else
            {
                var width = Mathf.Min(Width, Screen.width - 20);
                var height = Mathf.Min(Height, Screen.height - 20);
                GUILayout.BeginArea(new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height), GUI.skin.box);
                if (model.HelpOpen) DrawHelp();
                else if (model.Screen == GameScreen.Title) DrawTitle();
                else if (model.Screen == GameScreen.Paused) DrawPause();
                else if (model.Screen == GameScreen.Result) DrawResult();
                GUILayout.EndArea();
            }
            // 空いた場所のクリックが下の戦闘画面のボタンへ届かないようにします。
            if (Event.current.type == EventType.MouseDown || Event.current.type == EventType.MouseUp) Event.current.Use();
        }

        /* { "処理": "登録された編成画面を描画して、確定と取消しを遷移へ反映します。未登録ならタイトルへ戻ります。" } */
        private void DrawRoster()
        {
            var stage = GameFlowBoot.RosterStage;
            if (stage == null) { flow.Perform(flow.Model.CancelRoster()); return; }
            if (!rosterOpened) { stage.Open(); rosterOpened = true; }
            var result = stage.Draw(new Rect(10, 10, Screen.width - 20, Screen.height - 20));
            if (result == RosterStageResult.Confirmed) flow.Perform(flow.Model.ConfirmRoster());
            else if (result == RosterStageResult.Cancelled) flow.Perform(flow.Model.CancelRoster());
        }

        /* { "処理": "ゲーム名、目的、開始・練習・説明・終了の選択を描画します。" } */
        private void DrawTitle()
        {
            Heading("Kadoka Ship Battler");
            Text("弾を運んで大砲を撃ち、橋を渡って敵のコアを壊そう。");
            GUILayout.Space(20);
            if (Button("はじめる")) flow.Perform(flow.Model.Start(GameFlowBoot.RosterStage != null));
            if (Button(flow.Model.PracticeMode ? "練習モード: ON（敵は動かない）" : "練習モード: OFF（敵が攻めてくる）"))
                flow.Perform(flow.Model.TogglePractice());
            if (Button("操作説明")) flow.Perform(flow.Model.OpenHelp());
            if (!Application.isEditor && Button("ゲームを終了")) Application.Quit();
        }

        /* { "処理": "勝ち方と操作キーの一覧を描画します。" } */
        private void DrawHelp()
        {
            Heading("あそびかた");
            Text("1. 黄色・オレンジの弾を拾い、灰色の大砲へ運んで撃つ\n2. 敵の船体HPを0にすると、中央の橋が通れる\n3. 敵船へ渡り、紫のコアを壊せば勝ち（自分のコアは守る）");
            GUILayout.Space(10);
            Text("WASD / 矢印: 移動\nE: 弾を拾う・大砲へ装填・発射\nSpace: 攻撃\nTab: 操作する船員を交代\nP: 味方の作戦を変更\nR: 最初からやり直す\nEsc: 一時停止");
            Text("白い目印が操作中の船員です。ほかの味方は自動で動きます。");
            GUILayout.FlexibleSpace();
            if (Button("閉じる [Esc]")) flow.Perform(flow.Model.CloseHelp());
        }

        /* { "処理": "一時停止の選択肢を描画します。" } */
        private void DrawPause()
        {
            Heading("一時停止");
            if (Button("戦闘に戻る [Esc]")) flow.Perform(flow.Model.Resume());
            if (Button("操作説明")) flow.Perform(flow.Model.OpenHelp());
            if (Button("最初からやり直す")) flow.Perform(flow.Model.Rematch());
            if (Button("タイトルへ")) flow.Perform(flow.Model.ToTitle());
        }

        /* { "処理": "勝敗と、再戦・タイトルの選択肢を描画します。" } */
        private void DrawResult()
        {
            Heading(flow.Model.PlayerWon ? "勝利！" : "敗北…");
            Text(flow.Model.PlayerWon ? "敵のコアを破壊しました。" : "自分の船のコアを壊されました。橋が開いたら守りも忘れずに。");
            GUILayout.Space(20);
            if (Button("もう一度戦う")) flow.Perform(flow.Model.Rematch());
            if (Button("タイトルへ")) flow.Perform(flow.Model.ToTitle());
        }

        /* { "処理": "中央寄せの大きな見出しを描画します。" } */
        private static void Heading(string text) => GUILayout.Label(text,
            new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold });

        /* { "処理": "折り返しのある本文を描画します。" } */
        private static void Text(string text) => GUILayout.Label(text, new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true });

        /* { "処理": "共通の高さのボタンを描画します。", "戻り値": "押されたらtrueです。" } */
        private static bool Button(string text) => GUILayout.Button(text, GUILayout.Height(38));
    }
}
