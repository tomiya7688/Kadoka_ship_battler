using KadokaShipBattler.Characters;
using KadokaShipBattler.Flow;
using UnityEngine;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "編成画面を画面の流れへ接続し、選んだ編成を次の戦闘まで保持します。", "フィールド": ["SelectedCrew: 確定した編成。未確定ならnull"] } */
    public sealed class RosterStage : IRosterStage
    {
        private RosterSelectScreen screen;
        public static BattleCrewDefinition SelectedCrew { get; private set; }

        /* { "責務": "起動時に編成画面を登録します。", "処理": "前回の選択を消してから登録します。", "引数": [], "戻り値": [] } */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SelectedCrew = null;
            GameFlowBoot.RosterStage = new RosterStage();
        }

        /* { "責務": "画面を開きます。", "処理": "初回だけ作り、以後は前の選択を残します。", "引数": [], "戻り値": [] } */
        public void Open() => screen ??= new RosterSelectScreen();

        /* { "責務": "画面を描きます。", "処理": "出撃が押されたら編成を保持して確定を返します。", "引数": ["area: 描画範囲"], "戻り値": ["編集中か確定"] } */
        public RosterStageResult Draw(Rect area)
        {
            if (screen == null) Open();
            if (!screen.Draw(area)) return RosterStageResult.Editing;
            SelectedCrew = screen.BuildCrew();
            return RosterStageResult.Confirmed;
        }
    }
}
