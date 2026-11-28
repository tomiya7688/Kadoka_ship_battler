using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* { 責務: 効果が新しい弾を生み出すときの要求です。Unity側が受け取って実体を作ります。 } */
    public readonly struct ProjectileSpawnRequest
    {
        public float StartX { get; }
        public float StartY { get; }
        public float TargetX { get; }
        public float TargetY { get; }
        public float Speed { get; }
        public int Hardness { get; }

        /* { 処理: 生成要求を作ります。例外: 非有限値、速度0以下、耐久1未満を拒否します。 } */
        public ProjectileSpawnRequest(float startX, float startY, float targetX, float targetY, float speed, int hardness)
        {
            if (!float.IsFinite(startX) || !float.IsFinite(startY) || !float.IsFinite(targetX) || !float.IsFinite(targetY))
                throw new ArgumentOutOfRangeException(nameof(startX));
            if (!float.IsFinite(speed) || speed <= 0) throw new ArgumentOutOfRangeException(nameof(speed));
            if (hardness < 1) throw new ArgumentOutOfRangeException(nameof(hardness));
            StartX = startX;
            StartY = startY;
            TargetX = targetX;
            TargetY = targetY;
            Speed = speed;
            Hardness = hardness;
        }
    }
}
