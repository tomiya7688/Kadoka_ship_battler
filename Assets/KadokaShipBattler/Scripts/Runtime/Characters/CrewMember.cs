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
        // 跳躍の状態は定義から作り、戦闘不能や初期化でやり直します。
        private CrewJumpModel jump;
        private Vector3 baseScale = Vector3.one;
        // 跳んでいる間の見た目の倍率です。
        private const float AirborneScale = 1.25f;

        // 戦闘不能になった時の通知です。砲台など、船員を保持する側が解放に使います。
        public event System.Action<CrewMember> Downed;

        public CharacterDefinition Definition => definition;
        public TeamSide TeamSide => teamSide;
        public float CurrentHp => Health.CurrentHp;
        public bool IsAlive => definition != null && Health.IsAlive;
        public CrewLifecycleState LifecycleState => lifecycle != null ? lifecycle.State : CrewLifecycleState.Active;
        public float RespawnRemainingSeconds => lifecycle != null ? lifecycle.RemainingSeconds : 0f;
        public bool IsAirborne => Jump != null && Jump.IsAirborne;
        public bool IsJumpInvulnerable => Jump != null && Jump.IsInvulnerable;
        public float JumpCooldownRemaining => Jump != null ? Jump.CooldownRemaining : 0f;
        private CrewJumpModel Jump => jump ??= CreateJump();
        private CrewLifecycleModel Lifecycle => lifecycle ??= new CrewLifecycleModel(SafeRespawnSeconds(), OnDowned, OnRespawned);
        private CrewHealthState Health => health ??= new CrewHealthState(definition != null ? definition.MaxHp : 100f);
        /* {
            "責務": { "Awake": "当たり判定を触れる形にし、見た目の基準の大きさを覚えます" },
            "処理": ["当たり判定を触れる形にする", "生成時の拡大率を基準として覚える"],
            "引数": {},
            "戻り値": []
        } */
        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            baseScale = transform.localScale;
        }

        public void Initialize(CharacterDefinition character, TeamSide side)
        {
            definition = character;
            teamSide = side;
            health = new CrewHealthState(character != null ? character.MaxHp : 100f);
            lifecycle = null;
            ResetJump();
            spawnPosition = transform.position;
            var renderer = GetComponent<SpriteRenderer>();
            if (renderer != null) baseColor = renderer.color;
        }

        /* {
            "責務": { "ResetJump": "跳躍の状態を定義の値からやり直します" },
            "処理": "保持中の跳躍を捨て、次に使う時に定義から作ります",
            "引数": {},
            "戻り値": []
        } */
        private void ResetJump() => jump = null;

        /* { "責務": "跳躍を取りやめます。", "処理": "砲台から撃ち出される時に、跳躍の無敵と拡大を残さないようにします。", "引数": [], "戻り値": [] } */
        public void CancelJump()
        {
            ResetJump();
            transform.localScale = baseScale;
        }

        /* {
            "責務": { "CreateJump": "定義の跳躍の値から跳躍モデルを作ります" },
            "処理": "定義がなければ跳べないものとしてnullを返します",
            "引数": {},
            "戻り値": ["跳躍モデル。定義が無ければnull"],
            "エラー": { "ArgumentOutOfRangeException": "定義の跳躍の値が不正（CrewJumpModelの検査）" }
        } */
        private CrewJumpModel CreateJump()
        {
            if (definition == null) return null;
            return new CrewJumpModel(definition.JumpAirSeconds, definition.JumpInvulnerableSeconds, definition.JumpCooldownSeconds);
        }

        /* {
            "責務": { "TryJump": "跳躍を始めます" },
            "処理": "生きていて跳べる時だけ跳躍を始め、跳んだら見た目を大きくします",
            "引数": {},
            "戻り値": ["跳べたらtrue"]
        } */
        public bool TryJump()
        {
            if (!IsAlive) return false;
            var started = Jump != null && Jump.TryJump();
            if (started) UpdateAirborneVisual();
            return started;
        }

        /* {
            "責務": { "AdvanceJump": "跳躍の時間を進め、跳んでいる間の見た目を更新します" },
            "処理": ["跳躍モデルの経過時間を進める", "跳んでいる間だけ大きく見せる"],
            "引数": { "deltaTime": "進める秒数（0以上）" },
            "戻り値": []
        } */
        public void AdvanceJump(float deltaTime)
        {
            if (Jump == null) return;
            Jump.Advance(deltaTime);
            UpdateAirborneVisual();
        }

        /* {
            "責務": { "UpdateAirborneVisual": "跳んでいる間だけ見た目を大きくします" },
            "処理": "跳躍の状態に合わせて拡大率を決めます",
            "引数": {},
            "戻り値": []
        } */
        private void UpdateAirborneVisual()
        {
            transform.localScale = IsAirborne ? baseScale * AirborneScale : baseScale;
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

        /* {
            "責務": { "OnDowned": "倒れた時の後始末をします" },
            "処理": "保持側へ通知し、所持弾の返却、視界の消去、跳躍の停止と大きさの復元、見た目を暗くします。予約とAIの対象外はIsAliveで自然に外れます",
            "引数": {},
            "戻り値": []
        } */
        private void OnDowned()
        {
            Downed?.Invoke(this);
            GetComponent<CrewAmmoInventory>()?.ReleaseAll();
            GetComponent<VisionSensor>()?.Clear();
            // 倒れたら跳躍も止め、見た目を元の大きさへ戻します。
            ResetJump();
            transform.localScale = baseScale;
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

        /* {
            "責務": { "ApplyDamage": "攻撃や弾による損傷を受けます" },
            "処理": ["跳躍で攻撃を避けている間は受けない", "生きていてHPが減る時だけ損傷を適用する", "HPが尽きたら戦闘不能にする"],
            "引数": { "damage": "受ける損傷量" },
            "戻り値": ["損傷を受けたらtrue。避けた場合や既に戦闘不能ならfalse"]
        } */
        public bool ApplyDamage(float damage)
        {
            // 跳躍で避けている間は、攻撃も弾も受けません。
            if (IsJumpInvulnerable) return false;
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
