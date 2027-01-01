using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 飛行中の弾が船員へ命中したとき、新しい弾の生成要求を待ち行列に積む効果（命中時の召喚）です。
        前提: 飛行中でない弾は通知されないため、何も積みません。factoryが空の一覧またはnullを返したら何も積みません。生成要求の実体化はUnity側が行います。
        補足: 現在のモデルには船への命中の通知口がないため、船員への命中（OnHitCrew）を命中として扱います。
        フィールド: queue=生成要求の積み先、factory=命中した弾から生成要求の一覧を作る関数。
    } */
    public sealed class SummonOnHitProjectileEffect : IProjectileLifecycleEffect
    {
        private readonly ProjectileSpawnQueue queue;
        private readonly Func<CharacterProjectileModel, IEnumerable<ProjectileSpawnRequest>> factory;

        /* { 処理: 積み先と生成関数を決めます。例外: nullの積み先・関数を拒否します。 } */
        public SummonOnHitProjectileEffect(ProjectileSpawnQueue queue, Func<CharacterProjectileModel, IEnumerable<ProjectileSpawnRequest>> factory)
        {
            this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public void OnLaunch(CharacterProjectileModel self) { }

        public void OnTick(CharacterProjectileModel self, float deltaTime) { }

        public void OnLanded(CharacterProjectileModel self) { }

        public void OnDestroyed(CharacterProjectileModel self) { }

        /* {
            処理: 命中した飛行中の弾から生成要求を作り、登録順に待ち行列へ積みます。
            引数: selfは命中した飛行中の弾。副作用: queueへ要求を追加します。
        } */
        public void OnHitCrew(CharacterProjectileModel self)
        {
            var requests = factory(self);
            if (requests == null) return;
            foreach (var request in requests) queue.Enqueue(request);
        }
    }
}
