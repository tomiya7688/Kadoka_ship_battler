using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 弾が目標へ着地したとき、新しい弾の生成要求を待ち行列に積む効果（着弾時の召喚）です。
        前提: 撃墜された弾、時間切れの弾は召喚しません。factoryが空の一覧またはnullを返したら何も積みません。生成要求の実体化はUnity側が行います。
        フィールド: queue=生成要求の積み先、factory=着地した弾から生成要求の一覧を作る関数。
    } */
    public sealed class SummonOnLandProjectileEffect : IProjectileLifecycleEffect
    {
        private readonly ProjectileSpawnQueue queue;
        private readonly Func<CharacterProjectileModel, IEnumerable<ProjectileSpawnRequest>> factory;

        /* { 処理: 積み先と生成関数を決めます。例外: nullの積み先・関数を拒否します。 } */
        public SummonOnLandProjectileEffect(ProjectileSpawnQueue queue, Func<CharacterProjectileModel, IEnumerable<ProjectileSpawnRequest>> factory)
        {
            this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void OnLaunch(CharacterProjectileModel self) { }

        public void OnTick(CharacterProjectileModel self, float deltaTime) { }

        /* { 処理: 着地した弾から生成要求を作り、登録順に待ち行列へ積みます。副作用: queueへ要求を追加します。 } */
        public void OnLanded(CharacterProjectileModel self)
        {
            var requests = factory(self);
            if (requests == null) return;
            foreach (var request in requests) queue.Enqueue(request);
        }

        public void OnDestroyed(CharacterProjectileModel self) { }

        /* { 処理: 船員への命中では何もしません。 } */
        public void OnHitCrew(CharacterProjectileModel self) { }
    }
}
