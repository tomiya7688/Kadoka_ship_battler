using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 指定タグの相手に当たったとき、相手を別の弾に変える効果（変化）。自分は消耗しません。
        前提: 相手は撃墜され、factoryが返す生成要求が待ち行列に積まれます。factoryがnullを返したら何も変えず通常処理へ進みます。
        フィールド: tag=変化させる相手のタグ、queue=生成要求の積み先、factory=相手から新しい弾の要求を作る関数。
    } */
    public sealed class TransformOnClashProjectileEffect : IProjectileClashEffect
    {
        private readonly string tag;
        private readonly ProjectileSpawnQueue queue;
        private readonly Func<CharacterProjectileModel, ProjectileSpawnRequest?> factory;

        /* { 処理: 変化の条件と積み先を決めます。例外: 空のタグ、nullの積み先・関数を拒否します。 } */
        public TransformOnClashProjectileEffect(string tag, ProjectileSpawnQueue queue, Func<CharacterProjectileModel, ProjectileSpawnRequest?> factory)
        {
            if (string.IsNullOrWhiteSpace(tag)) throw new ArgumentException("Tag is required.", nameof(tag));
            this.tag = tag;
            this.queue = queue ?? throw new ArgumentNullException(nameof(queue));
            this.factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        public bool PreClash(CharacterProjectileModel self, CharacterProjectileModel other)
        {
            if (other == null || !other.HasTag(tag) || other.Status != ProjectileFlightStatus.Flying) return false;
            var request = factory(other);
            if (request == null) return false;
            queue.Enqueue(request.Value);
            other.Destroy();
            return true;
        }
    }
}
