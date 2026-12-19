using System;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 飛行秒数が上限に達した弾を撃墜する効果（時間切れ）です。目標へ届く前に消える弾に使います。
        前提: 判定は更新ごとの通知（OnTick）で行います。上限ちょうどで撃墜します。着地した弾は対象外です。
        フィールド: lifetimeSeconds=撃墜までの飛行秒数。
    } */
    public sealed class ExpireAfterSecondsProjectileEffect : IProjectileLifecycleEffect
    {
        private readonly float lifetimeSeconds;

        /* { 処理: 飛行秒数の上限を決めます。例外: 0以下・非有限値を拒否します。 } */
        public ExpireAfterSecondsProjectileEffect(float lifetimeSeconds)
        {
            if (!float.IsFinite(lifetimeSeconds) || lifetimeSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(lifetimeSeconds));
            this.lifetimeSeconds = lifetimeSeconds;
        }

        public void OnLaunch(CharacterProjectileModel self) { }

        /* { 処理: 飛行秒数が上限以上なら弾を撃墜します。副作用: 弾を撃墜し、OnDestroyedが1回通知されます。 } */
        public void OnTick(CharacterProjectileModel self, float deltaTime)
        {
            if (self.FlightSeconds >= lifetimeSeconds) self.Destroy();
        }

        public void OnLanded(CharacterProjectileModel self) { }

        public void OnDestroyed(CharacterProjectileModel self) { }

        /* { 処理: 船員への命中では何もしません。 } */
        public void OnHitCrew(CharacterProjectileModel self) { }
    }
}
