using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 着地した弾の周囲にある飛行中の弾をまとめて撃墜する効果（範囲消去）です。弾名ではなく、着地点と半径だけで動きます。
        前提: 効果は着地（OnLanded）の時に1回だけ働きます。自分自身と保護タグを持つ弾は消しません。撃墜した弾にはOnDestroyedが通知されます。
        フィールド: radius=範囲の半径、candidates=対象になりうる弾の一覧を返す関数、exceptTag=保護するタグ（null可）。
        計算量: 着地1回につき対象の弾数に比例します。
    } */
    public sealed class AreaClearProjectileEffect : IProjectileLifecycleEffect
    {
        private readonly float radius;
        private readonly Func<IEnumerable<CharacterProjectileModel>> candidates;
        private readonly string exceptTag;

        /* {
            処理: 範囲と対象一覧を決めます。
            引数: radiusは0以上の有限値、candidatesは対象一覧を返す関数、exceptTagは保護するタグ（null可）。
            例外: 負・非有限の半径とnullの関数を拒否します。
        } */
        public AreaClearProjectileEffect(float radius, Func<IEnumerable<CharacterProjectileModel>> candidates, string exceptTag = null)
        {
            if (!float.IsFinite(radius) || radius < 0) throw new ArgumentOutOfRangeException(nameof(radius));
            this.radius = radius;
            this.candidates = candidates ?? throw new ArgumentNullException(nameof(candidates));
            this.exceptTag = exceptTag;
        }

        public void OnLaunch(CharacterProjectileModel self) { }

        public void OnTick(CharacterProjectileModel self, float deltaTime) { }

        /* {
            処理: 着地点を中心に、範囲内の飛行中の弾を撃墜します。
            引数: selfは着地した弾。副作用: 範囲内の他の弾を撃墜します。
        } */
        public void OnLanded(CharacterProjectileModel self)
        {
            ProjectileAreaClear.Clear(self.X, self.Y, radius, candidates(), self, exceptTag);
        }

        public void OnDestroyed(CharacterProjectileModel self) { }

        /* { 処理: 船員への命中では何もしません。 } */
        public void OnHitCrew(CharacterProjectileModel self) { }
    }
}
