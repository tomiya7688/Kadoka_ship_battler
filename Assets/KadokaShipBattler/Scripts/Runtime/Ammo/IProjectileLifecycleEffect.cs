using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 弾の飛行の節目（発射・毎更新・着地・撃墜）で働く特殊効果の拡張口です。衝突を上書きするIProjectileClashEffectとは独立しています。
        前提: 各メソッドは弾の状態が確定した後に呼ばれます。OnLaunchとOnLanded、OnDestroyedは1つの弾につき最大1回です。OnLandedとOnDestroyedは同じ弾で両方は呼ばれません。
        補足: 効果は弾名ではなく、弾の状態とタグだけを見ます。同じ効果オブジェクトを複数の弾で共有できるため、弾ごとの状態は効果に持たせず、必要なら弾側から参照します。
    } */
    public interface IProjectileLifecycleEffect
    {
        /* { 処理: 効果を弾へ取り付けた直後に1回呼ばれます。引数: selfは取り付け先の飛行中の弾。 } */
        void OnLaunch(CharacterProjectileModel self);

        /* { 処理: 飛行中の更新ごとに、移動の後で呼ばれます。引数: selfは弾、deltaTimeはこの更新の有限の正の秒数。補足: この中で弾を撃墜してもかまいません。 } */
        void OnTick(CharacterProjectileModel self, float deltaTime);

        /* { 処理: 弾が目標へ着地したときに1回呼ばれます。引数: selfは着地した弾。 } */
        void OnLanded(CharacterProjectileModel self);

        /* { 処理: 弾が撃墜されたときに1回呼ばれます。引数: selfは撃墜された弾。補足: 衝突耐久が尽きた場合も、効果による撃墜も含みます。 } */
        void OnDestroyed(CharacterProjectileModel self);

        /* { 処理: 飛行中の弾が船員へ命中したときに呼ばれます。引数: selfは命中した飛行中の弾。補足: 通知だけで、弾の状態は変えません。撃墜するかは呼び出し側が決めます。 } */
        void OnHitCrew(CharacterProjectileModel self);
    }
}
