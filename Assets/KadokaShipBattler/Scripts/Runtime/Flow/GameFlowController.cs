using System;
using KadokaShipBattler.Characters;
using KadokaShipBattler.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KadokaShipBattler.Flow
{
    /* { "責務": "遷移状態を戦闘へ反映します。時間停止、入力の遮断、決着の検知、シーン再読込を扱います。", "補足": "描画はGameFlowViewが担当します。シーン再読込をまたいで常駐します。" } */
    public sealed class GameFlowController : MonoBehaviour
    {
        private const float ResultDelay = 1.2f;
        private float finishedTime;
        private BattlePrototype arena;
        public GameFlowModel Model { get; } = new GameFlowModel();

        /* { "処理": "最初の戦闘へ接続して画面の描画を追加します。", "引数": ["first: 読込済みの戦闘", "skipTitle: タイトルを飛ばすか"] } */
        public void Initialize(BattlePrototype first, bool skipTitle)
        {
            if (skipTitle) Model.SkipTitle();
            gameObject.AddComponent<GameFlowView>().Initialize(this);
            SceneManager.sceneLoaded += OnSceneLoaded;
            Attach(first);
        }

        /* { "処理": "画面の操作を受けて、時間停止の反映か再読込を行います。", "引数": ["action: 遷移の結果"] } */
        public void Perform(FlowAction action)
        {
            if (action == FlowAction.Ignored) return;
            finishedTime = 0f;
            Apply();
            if (action == FlowAction.Reload) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /* { "処理": "Escキーを扱い、決着から少し待って結果画面へ進みます。" } */
        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Perform(Model.Escape());
            if (arena == null || !Model.BattleRunning || !arena.IsFinished) return;
            finishedTime += Time.unscaledDeltaTime;
            if (finishedTime >= ResultDelay) Perform(Model.Finish(arena.PlayerWon));
        }

        /* { "処理": "再読込した戦闘へ接続し直します。戦闘のないシーンでは画面の流れを終了します。" } */
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            var next = FindFirstObjectByType<BattlePrototype>();
            if (next == null) { Destroy(gameObject); return; }
            Model.SceneReloaded();
            finishedTime = 0f;
            Attach(next);
        }

        /* { "処理": "戦闘の入力元を遮断付きに差し替えて、現在の状態を反映します。" } */
        private void Attach(BattlePrototype next)
        {
            arena = next;
            arena.Controls.InputSource = new GatedInput(arena.Controls.InputSource, () => this == null || Model.BattleRunning);
            Apply();
        }

        /* { "処理": "戦闘中以外は時間を止め、練習モードでは敵の行動を止めます。" } */
        private void Apply()
        {
            Time.timeScale = Model.BattleRunning ? 1f : 0f;
            GameFlowBoot.BattleInputOpen = Model.BattleRunning;
            if (arena != null) arena.EnemyActionsEnabled = !Model.PracticeMode;
        }

        /* { "処理": "購読を解除して時間の進み方を戻します。" } */
        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Time.timeScale = 1f;
            GameFlowBoot.BattleInputOpen = true;
        }

        /* { "責務": "戦闘中以外の操作を捨てる入力元です。timeScaleが0でも装填や攻撃は実行できるため必要です。" } */
        private sealed class GatedInput : ICrewInputSource
        {
            private readonly ICrewInputSource inner;
            private readonly Func<bool> isOpen;

            /* { "処理": "元の入力元と、通してよいかの判定を保持します。" } */
            public GatedInput(ICrewInputSource inner, Func<bool> isOpen)
            {
                this.inner = inner;
                this.isOpen = isOpen;
            }

            /* { "処理": "通せる時だけ元の入力を返します。", "戻り値": "遮断中は何も押していない入力です。" } */
            public CrewInput Read() => isOpen() ? inner.Read() : default;
        }
    }
}
