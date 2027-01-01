using UnityEngine;

namespace KadokaShipBattler.Flow
{
    /* { "責務": "編成画面の1回の描画結果を表します。" } */
    public enum RosterStageResult { Editing, Confirmed, Cancelled }

    /* { "責務": "タイトルと戦闘の間に差し込む編成画面の接続点です。", "補足": "GameFlowBoot.RosterStageへ登録すると有効になります。確定後は戦闘シーンを再読込するため、選択内容は実装側で保持します。" } */
    public interface IRosterStage
    {
        /* { "処理": "編成画面へ入るたびに呼ばれます。" } */
        void Open();

        /* { "処理": "OnGUI内で編成画面を描画します。", "引数": ["area: 描画してよい画面内の領域"], "戻り値": "編集中・確定・取消しのいずれかです。" } */
        RosterStageResult Draw(Rect area);
    }
}
