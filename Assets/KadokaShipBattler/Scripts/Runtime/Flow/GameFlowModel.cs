namespace KadokaShipBattler.Flow
{
    /* { "責務": "ゲーム全体で表示する画面の種類を表します。" } */
    public enum GameScreen { Title, Roster, Battle, Paused, Result }

    /* { "責務": "遷移操作の結果です。", "フィールド": ["Ignored: 今の画面では無効", "Changed: 画面が変わった", "Reload: 画面が変わり、戦闘シーンの再読込が必要"] } */
    public enum FlowAction { Ignored, Changed, Reload }

    /* { "責務": "タイトルから結果までの画面遷移と、戦闘をまたいで保つ状態を持ちます。", "補足": "UnityEngineに依存せず、Tools/CI/Flowで検査します。" } */
    public sealed class GameFlowModel
    {
        private bool helpSeen;
        public GameScreen Screen { get; private set; } = GameScreen.Title;
        public bool HelpOpen { get; private set; }
        public bool PracticeMode { get; private set; }
        public bool PlayerWon { get; private set; }
        public bool BattleRunning => Screen == GameScreen.Battle && !HelpOpen;

        /* { "処理": "タイトルと初回の操作説明を飛ばして戦闘画面にします。", "戻り値": "タイトル以外はIgnoredです。" } */
        public FlowAction SkipTitle()
        {
            if (Screen != GameScreen.Title) return FlowAction.Ignored;
            helpSeen = true;
            HelpOpen = false;
            return Enter(GameScreen.Battle, FlowAction.Changed);
        }

        /* { "処理": "タイトルで練習モード（敵が動かない）を切り替えます。", "戻り値": "タイトル以外や説明表示中はIgnoredです。" } */
        public FlowAction TogglePractice()
        {
            if (Screen != GameScreen.Title || HelpOpen) return FlowAction.Ignored;
            PracticeMode = !PracticeMode;
            return FlowAction.Changed;
        }

        /* { "処理": "タイトルから開始します。編成画面があれば編成へ、なければ戦闘へ進みます。", "引数": ["hasRoster: 編成画面が登録されているか"], "戻り値": "遷移の結果です。" } */
        public FlowAction Start(bool hasRoster)
        {
            if (Screen != GameScreen.Title || HelpOpen) return FlowAction.Ignored;
            return hasRoster ? Enter(GameScreen.Roster, FlowAction.Changed) : EnterBattle(FlowAction.Changed);
        }

        /* { "処理": "編成を確定して戦闘へ進みます。", "戻り値": "編成を反映するためReloadです。編成画面以外はIgnoredです。" } */
        public FlowAction ConfirmRoster() => Screen == GameScreen.Roster ? EnterBattle(FlowAction.Reload) : FlowAction.Ignored;

        /* { "処理": "編成をやめてタイトルへ戻ります。", "戻り値": "編成画面以外はIgnoredです。" } */
        public FlowAction CancelRoster() => Screen == GameScreen.Roster ? Enter(GameScreen.Title, FlowAction.Changed) : FlowAction.Ignored;

        /* { "処理": "戦闘を一時停止します。", "戻り値": "戦闘中以外はIgnoredです。" } */
        public FlowAction Pause() => BattleRunning ? Enter(GameScreen.Paused, FlowAction.Changed) : FlowAction.Ignored;

        /* { "処理": "一時停止から戦闘へ戻ります。", "戻り値": "一時停止中以外はIgnoredです。" } */
        public FlowAction Resume() => Screen == GameScreen.Paused && !HelpOpen ? Enter(GameScreen.Battle, FlowAction.Changed) : FlowAction.Ignored;

        /* { "処理": "操作説明を重ねて表示します。表示中は戦闘が進みません。", "戻り値": "編成・結果の画面と表示済みの場合はIgnoredです。" } */
        public FlowAction OpenHelp()
        {
            if (HelpOpen || Screen == GameScreen.Roster || Screen == GameScreen.Result) return FlowAction.Ignored;
            HelpOpen = true;
            return FlowAction.Changed;
        }

        /* { "処理": "操作説明を閉じて元の画面へ戻ります。", "戻り値": "表示していなければIgnoredです。" } */
        public FlowAction CloseHelp()
        {
            if (!HelpOpen) return FlowAction.Ignored;
            HelpOpen = false;
            return FlowAction.Changed;
        }

        /* { "処理": "Escキーの意味を画面ごとに決めます。説明を閉じる、一時停止、再開、編成の取消しの順で扱います。", "戻り値": "タイトルと結果ではIgnoredです。" } */
        public FlowAction Escape()
        {
            if (HelpOpen) return CloseHelp();
            switch (Screen)
            {
                case GameScreen.Battle: return Pause();
                case GameScreen.Paused: return Resume();
                case GameScreen.Roster: return CancelRoster();
                default: return FlowAction.Ignored;
            }
        }

        /* { "処理": "戦闘の決着を受けて結果画面へ進みます。", "引数": ["playerWon: プレイヤーが勝ったか"], "戻り値": "戦闘中以外はIgnoredです。" } */
        public FlowAction Finish(bool playerWon)
        {
            if (!BattleRunning) return FlowAction.Ignored;
            PlayerWon = playerWon;
            return Enter(GameScreen.Result, FlowAction.Changed);
        }

        /* { "処理": "同じ設定で戦闘を最初からやり直します。", "戻り値": "結果か一時停止からはReload、それ以外はIgnoredです。" } */
        public FlowAction Rematch() => CanLeaveBattle ? Enter(GameScreen.Battle, FlowAction.Reload) : FlowAction.Ignored;

        /* { "処理": "戦闘を終えてタイトルへ戻ります。練習モードの選択は保ちます。", "戻り値": "結果か一時停止からはReload、それ以外はIgnoredです。" } */
        public FlowAction ToTitle() => CanLeaveBattle ? Enter(GameScreen.Title, FlowAction.Reload) : FlowAction.Ignored;

        /* { "処理": "シーン再読込を反映します。一時停止中や結果表示中にRキーで再開始した場合は戦闘へ戻します。" } */
        public void SceneReloaded()
        {
            if (!CanLeaveBattle) return;
            HelpOpen = false;
            Screen = GameScreen.Battle;
        }

        private bool CanLeaveBattle => Screen == GameScreen.Paused || Screen == GameScreen.Result;

        /* { "処理": "戦闘へ入ります。初回だけ操作説明を先に表示します。" } */
        private FlowAction EnterBattle(FlowAction action)
        {
            if (!helpSeen) { helpSeen = true; HelpOpen = true; }
            return Enter(GameScreen.Battle, action);
        }

        /* { "処理": "画面を切り替えて、遷移の結果をそのまま返します。" } */
        private FlowAction Enter(GameScreen screen, FlowAction action)
        {
            Screen = screen;
            return action;
        }
    }
}
