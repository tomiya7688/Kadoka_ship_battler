using System;
using KadokaShipBattler.Core;
using UnityEngine;

namespace KadokaShipBattler.Flow
{
    /* { "責務": "シーンを変更せずに画面の流れを起動します。", "処理": "起動直後のシーンが戦闘シーンの時だけ常駐オブジェクトを作ります。", "補足": "PlayModeテストは専用の初期シーンから始まるため起動しません。バッチ実行でも起動しません。" } */
    public static class GameFlowBoot
    {
        public const string SkipTitleArgument = "-skipTitle";
        /* { "説明": "編成画面の実装を登録する場所です。BeforeSceneLoadなど起動時に設定します。nullなら編成を飛ばします。" } */
        public static IRosterStage RosterStage { get; set; }

        /* { "説明": "戦闘の操作を受け付けてよいかです。画面の流れが無い時（テストなど）は常にtrueです。" } */
        public static bool BattleInputOpen { get; internal set; } = true;

        /* { "処理": "最初のシーン読込後に、戦闘シーンなら画面の流れを開始します。コマンドライン引数-skipTitleでタイトルを飛ばします。" } */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isBatchMode) return;
            var arena = UnityEngine.Object.FindFirstObjectByType<BattlePrototype>();
            if (arena == null) return;
            var flow = new GameObject("Game Flow").AddComponent<GameFlowController>();
            UnityEngine.Object.DontDestroyOnLoad(flow.gameObject);
            flow.Initialize(arena, Array.IndexOf(Environment.GetCommandLineArgs(), SkipTitleArgument) >= 0);
        }
    }
}
