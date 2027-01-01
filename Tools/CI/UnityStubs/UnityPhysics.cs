// Unity の 2D 物理（Physics2D・ContactFilter2D・RaycastHit2D・LayerMask）のコンパイル確認用スタブ。
// 名前空間・フィールド・戻り値の型は本物の Unity に合わせ、Runtime で使われるオーバーロードだけを定義する。
using System.Collections.Generic;

namespace UnityEngine
{
    // 責務: 2D 物理の問い合わせ（重なり判定・レイキャスト・座標同期）を提供する。
    public static class Physics2D
    {
        // 処理: 変更された Transform を物理エンジンへ即時反映する。
        public static void SyncTransforms() => throw new System.NotSupportedException();

        // 処理: トリガーへの問い合わせを含めるかの全体設定を取得・設定する。
        public static bool queriesHitTriggers { get; set; }

        // 処理: 円と重なるコライダーを results へ追加する。
        // 引数: point — 円の中心。radius — 半径。contactFilter — 判定条件。results — 結果の格納先。
        // 戻り値: 見つかった件数。
        public static int OverlapCircle(Vector2 point, float radius, ContactFilter2D contactFilter, List<Collider2D> results)
            => throw new System.NotSupportedException();

        // 処理: 円と重なるコライダーを配列で返す。
        // 引数: point — 円の中心。radius — 半径。
        // 戻り値: 重なったコライダーの配列。
        public static Collider2D[] OverlapCircleAll(Vector2 point, float radius) => throw new System.NotSupportedException();

        // 処理: 点に重なるコライダーを results へ追加する。
        // 引数: point — 判定点。contactFilter — 判定条件。results — 結果の格納先。
        // 戻り値: 見つかった件数。
        public static int OverlapPoint(Vector2 point, ContactFilter2D contactFilter, List<Collider2D> results)
            => throw new System.NotSupportedException();

        // 処理: 線分状の光線を飛ばし、当たったものを results へ追加する。
        // 引数: origin — 始点。direction — 向き。contactFilter — 判定条件。results — 結果の格納先。distance — 距離。
        // 戻り値: 当たった件数。
        public static int Raycast(Vector2 origin, Vector2 direction, ContactFilter2D contactFilter, List<RaycastHit2D> results, float distance)
            => throw new System.NotSupportedException();
    }

    // 責務: 2D 物理の問い合わせに使う絞り込み条件を表す。
    public struct ContactFilter2D
    {
        // 処理: トリガーを対象に含めるかを表す。
        public bool useTriggers;

        // 処理: レイヤーマスクで絞り込むかを表す。
        public bool useLayerMask;

        // 処理: 対象にするレイヤーマスクを表す。
        public LayerMask layerMask;
    }

    // 責務: レイキャストの命中結果を表す。
    public struct RaycastHit2D
    {
        // 処理: 命中したコライダーを取得する。
        public Collider2D collider { get; }
    }

    // 責務: レイヤーの集合をビットマスクとして表す。
    public struct LayerMask
    {
        // 処理: ビットマスクの値。
        public int value;

        // 処理: LayerMask から int への暗黙変換。
        public static implicit operator int(LayerMask mask) => throw new System.NotSupportedException();

        // 処理: int から LayerMask への暗黙変換。
        public static implicit operator LayerMask(int intVal) => throw new System.NotSupportedException();
    }
}
