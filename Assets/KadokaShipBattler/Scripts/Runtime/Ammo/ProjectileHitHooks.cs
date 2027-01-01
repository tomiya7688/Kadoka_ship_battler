using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 衝突の後処理と、船への命中と時間切れの通知を受ける任意の拡張口です。既存のIProjectileLifecycleEffectを変えずに、必要な効果だけが実装します。
        前提: 効果の解決順序は弾に取り付けた順です。通知の実際の呼び出しは、対応するモデル側の通知口が接続された時に有効になります。
        補足: 効果は弾名を見ず、弾の状態とタグだけを見ます。
    } */
    public interface IProjectilePostClashEffect
    {
        /* {
            処理: 衝突の通常処理（耐久の減少や撃墜）が終わった後に呼ばれます。
            引数: selfは自分の弾、otherは相手の弾。補足: 通常処理を上書きした衝突でも、上書き後に呼ばれる想定です。
        } */
        void PostClash(CharacterProjectileModel self, CharacterProjectileModel other);
    }

    /* { 責務: 飛行中の弾が船へ命中したときに通知を受ける拡張口です。船員への命中（OnHitCrew）とは別の口です。 } */
    public interface IProjectileShipHitEffect
    {
        /* { 処理: 飛行中の弾が船へ命中したときに呼ばれます。引数: selfは命中した飛行中の弾。補足: 通知だけで、弾の状態は変えません。 } */
        void OnHitShip(CharacterProjectileModel self);
    }

    /* { 責務: 時間切れで弾が撃墜されたときに通知を受ける拡張口です。撃墜全般のOnDestroyedとは別に、時間切れの理由だけを受けます。 } */
    public interface IProjectileExpireEffect
    {
        /* { 処理: 時間切れで撃墜されたときに1回呼ばれます。引数: selfは時間切れになった弾。 } */
        void OnExpire(CharacterProjectileModel self);
    }
}
