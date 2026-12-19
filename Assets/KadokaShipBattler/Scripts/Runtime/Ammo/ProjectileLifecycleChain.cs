using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Ammo
{
    /* {
        責務: 複数のライフサイクル効果を登録順に呼び出して、1つの効果として弾へ取り付けられるようにします。
        前提: 各通知は登録順にすべての効果へ渡します。ただしOnTickは、弾が飛行中でなくなった時点で残りの効果へ渡しません。効果が例外を投げた場合は、以降の効果へは渡さず呼び出し元へ伝えます。
        補足: 効果の登録（Add）は、弾へ取り付ける前に済ませます。通知の最中に登録すると、列挙中の変更で例外になります。
        フィールド: effects=登録順の効果。
        計算量: 通知1回につき登録数に比例します。
    } */
    public sealed class ProjectileLifecycleChain : IProjectileLifecycleEffect
    {
        private readonly List<IProjectileLifecycleEffect> effects = new();

        public int Count => effects.Count;

        /* { 処理: 効果を末尾に登録します。引数: effectはnull不可。戻り値: 自身（連結用）。例外: nullを拒否します。 } */
        public ProjectileLifecycleChain Add(IProjectileLifecycleEffect effect)
        {
            effects.Add(effect ?? throw new ArgumentNullException(nameof(effect)));
            return this;
        }

        /* { 処理: 登録順にOnLaunchを渡します。 } */
        public void OnLaunch(CharacterProjectileModel self)
        {
            foreach (var effect in effects) effect.OnLaunch(self);
        }

        /* { 処理: 登録順にOnTickを渡します。途中の効果が弾を撃墜または着地させたら、残りの効果へは渡しません（撃墜の通知の後にOnTickが届かないようにするためです）。 } */
        public void OnTick(CharacterProjectileModel self, float deltaTime)
        {
            foreach (var effect in effects)
            {
                if (self.Status != ProjectileFlightStatus.Flying) return;
                effect.OnTick(self, deltaTime);
            }
        }

        /* { 処理: 登録順にOnLandedを渡します。 } */
        public void OnLanded(CharacterProjectileModel self)
        {
            foreach (var effect in effects) effect.OnLanded(self);
        }

        /* { 処理: 登録順にOnDestroyedを渡します。 } */
        public void OnDestroyed(CharacterProjectileModel self)
        {
            foreach (var effect in effects) effect.OnDestroyed(self);
        }

        /* { 処理: 登録順にOnHitCrewを渡します。途中の効果が弾を撃墜したら、残りの効果へは渡しません。 } */
        public void OnHitCrew(CharacterProjectileModel self)
        {
            foreach (var effect in effects)
            {
                if (self.Status != ProjectileFlightStatus.Flying) return;
                effect.OnHitCrew(self);
            }
        }
    }
}
