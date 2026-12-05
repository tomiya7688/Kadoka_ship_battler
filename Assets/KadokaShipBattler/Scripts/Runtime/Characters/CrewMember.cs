using KadokaShipBattler.Core;
using KadokaShipBattler.AI;
using UnityEngine;

namespace KadokaShipBattler.Characters
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CrewMember : MonoBehaviour
    {
        [SerializeField] private CharacterDefinition definition;
        [SerializeField] private TeamSide teamSide;
        private CrewHealthState health;
        private CrewLifecycleModel lifecycle;
        // 復帰先は生成された自船の位置です。
        private Vector3 spawnPosition;
        private Color baseColor = Color.white;

        // 戦闘不能になった時の通知です。砲台など、船員を保持する側が解放に使います。
        public event System.Action<CrewMember> Downed;

        public CharacterDefinition Definition => definition;
        public TeamSide TeamSide => teamSide;
        public float CurrentHp => Health.CurrentHp;
        public bool IsAlive => definition != null && Health.IsAlive;
        public CrewLifecycleState LifecycleState => lifecycle != null ? lifecycle.State : CrewLifecycleState.Active;
        public float RespawnRemainingSeconds => lifecycle != null ? lifecycle.RemainingSeconds : 0f;
        private CrewLifecycleModel Lifecycle => lifecycle ??= new CrewLifecycleModel(SafeRespawnSeconds(), OnDowned, OnRespawned);
        private CrewHealthState Health => health ??= new CrewHealthState(definition != null ? definition.MaxHp : 100f);
        private void Awake() => GetComponent<BoxCollider2D>().isTrigger = true;

        public void Initialize(CharacterDefinition character, TeamSide side)
        {
            definition = character;
            teamSide = side;
            health = new CrewHealthState(character != null ? character.MaxHp : 100f);
            lifecycle = null;
            spawnPosition = transform.position;
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) baseColor = renderer.color;
        }

        /* { 処理: 復帰時間を求めます。データが非有限・負の場合は既定の10秒にし、倒れた時に例外で止まらないようにします。 } */
        private float SafeRespawnSeconds()
        {
            var seconds = definition != null ? definition.RespawnSeconds : 10f;
            return float.IsFinite(seconds) && seconds >= 0f ? seconds : 10f;
        }

        /* { "責務": "戦闘不能中の復帰待ちを進めます。", "処理": "戦闘が終了していれば復帰を閉じてから、時間を進めます。", "引数": [], "戻り値": [] } */
        private void Update()
        {
            if (lifecycle == null || lifecycle.State == CrewLifecycleState.Active || Time.deltaTime <= 0f) return;
            // コア破壊と同じフレームでも、更新順に関係なく復帰させません。
            var controller = GetComponent<PlayerCrewController>();
            if (controller != null && controller.Arena != null && controller.Arena.IsFinished) lifecycle.DisableRespawn();
            lifecycle.Tick(Time.deltaTime);
        }

        /* { 処理: コアが破壊された後は復帰しないようにします。 } */
        public void DisableRespawn() => Lifecycle.DisableRespawn();

        /* { "責務": "倒れた時の後始末をします。", "処理": "保持側へ通知し、所持弾の返却、視界の消去、見た目を暗くします。予約とAIの対象外はIsAliveで自然に外れます。", "引数": [], "戻り値": [] } */
        private void OnDowned()
        {
            Downed?.Invoke(this);
            GetComponent<CrewAmmoInventory>()?.ReleaseAll();
            GetComponent<VisionSensor>()?.Clear();
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = baseColor * 0.35f;
        }

        /* { 処理: 復帰時にHPを満タンにして自船の生成位置へ戻します。 } */
        private void OnRespawned()
        {
            Health.Restore();
            transform.position = spawnPosition;
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = baseColor;
            // 飛行中や侵入先で倒れた場合も、自船で操作・AIの対象へ戻します。
            var controller = GetComponent<PlayerCrewController>();
            if (controller != null)
            {
                controller.enabled = true;
                controller.HasBoarded = false;
            }
        }

        public bool Can(CharacterCapability capability)
        {
            return IsAlive && definition.HasCapability(capability);
        }

        public bool ApplyDamage(float damage)
        {
            if (!IsAlive || !Health.ApplyDamage(damage)) return false;
            if (!IsAlive) Lifecycle.Down();
            return true;
        }
        public bool TryAttack(CrewMember target)
        {
            return target != null && target.TeamSide != teamSide && Can(CharacterCapability.Combat) &&
                definition.AttackMode != NormalAttackMode.None && target.ApplyDamage(definition.AttackDamage);
        }
    }
}
