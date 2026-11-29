using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* { 責務: 円の範囲内の飛行中の弾をまとめて消す純粋な処理（範囲消去）です。 } */
    public static class ProjectileAreaClear
    {
        /* {
            処理: 中心から半径以内（境界を含む）の飛行中の弾を撃墜します。exceptTagを持つ弾と、exceptで指定した弾自身は消しません。
            引数: centerX/centerYは有限の中心、radiusは0以上の有限値、projectilesは対象一覧、exceptは消さない弾（null可）、exceptTagは保護するタグ（null可）。
            戻り値: 撃墜した数。例外: 非有限値・負の半径・nullの一覧を拒否します（一覧内のnull要素は無視）。
        } */
        public static int Clear(float centerX, float centerY, float radius, IEnumerable<CharacterProjectileModel> projectiles,
            CharacterProjectileModel except = null, string exceptTag = null)
        {
            if (float.IsNaN(centerX) || float.IsInfinity(centerX) || float.IsNaN(centerY) || float.IsInfinity(centerY))
                throw new ArgumentOutOfRangeException(nameof(centerX));
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));
            if (projectiles == null) throw new ArgumentNullException(nameof(projectiles));
            var radiusSquared = (double)radius * radius;
            var cleared = 0;
            foreach (var projectile in projectiles)
            {
                if (projectile == null || ReferenceEquals(projectile, except) || projectile.Status != ProjectileFlightStatus.Flying) continue;
                if (exceptTag != null && projectile.HasTag(exceptTag)) continue;
                var dx = (double)projectile.X - centerX;
                var dy = (double)projectile.Y - centerY;
                if (dx * dx + dy * dy > radiusSquared) continue;
                projectile.Destroy();
                cleared++;
            }
            return cleared;
        }
    }
}
