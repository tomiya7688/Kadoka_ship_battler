using System;
using System.Collections.Generic;
using KadokaShipBattler.AI;
using KadokaShipBattler.Core;

namespace KadokaShipBattler.Characters
{
    public enum NormalAttackMode { None = 0, Contact = 1, Ranged = 2 }

    /* { "責務": "固有方針の行動別補正を戦闘データで表します。", "フィールド": ["action: 対象の行動", "weight: 0から4の補正値"] } */
    [Serializable]
    public sealed class ActionWeightStats
    {
        public AiActionType action;
        public float weight = 1f;
    }

    /* { "責務": "キャラ固有方針を戦闘データで表します。", "フィールド": ["key: キャラ内で一意のキー", "displayName: 表示名", "requiredCapabilities: 必要能力", "requiresAttack: 攻撃手段の要否", "requiresMobility: 特殊移動の要否", "weights: 行動別補正。未指定の行動は1"] } */
    [Serializable]
    public sealed class CustomPolicyStats
    {
        public string key;
        public string displayName;
        public CharacterCapability requiredCapabilities;
        public bool requiresAttack;
        public bool requiresMobility;
        public ActionWeightStats[] weights;
    }

    /* { "責務": "戦闘データの1キャラ分の能力と方針を保持し、検証します。", "フィールド": ["能力値と移動・攻撃の設定", "respawnSeconds: 戦闘不能から復帰するまでの秒数", "jumpAirSeconds: 跳んでいる秒数（正）", "jumpInvulnerableSeconds: 跳躍の中で攻撃を避けられる秒数（0以上、跳んでいる秒数以下）", "jumpCooldownSeconds: 着地後に次へ跳ぶまでの秒数（0以上）", "allowedPolicies: 選べる標準の個人方針名。空は制限なし", "customPolicies: 固有方針"] } */
    [Serializable]
    public sealed class CharacterStats
    {
        public string id;
        public string displayName;
        public float maxHp;
        public float moveSpeed;
        public float carryCapacity;
        public int maxCarryCount;
        public NormalAttackMode attackMode;
        public float attackDamage;
        public float attackRange;
        public int projectileHardness = 1;
        public bool canFly;
        public bool canPhase;
        public CharacterCapability capabilities;
        public float combatSkill;
        public float carrySkill;
        public float respawnSeconds = 10f;
        // 跳躍の既定は標準キャラ（Leader）と同じ値です。データで上書きでき、範囲外は Validate で拒否します。
        public float jumpAirSeconds = 0.4f;
        public float jumpInvulnerableSeconds = 0.3f;
        public float jumpCooldownSeconds = 1f;
        public string[] allowedPolicies;
        public CustomPolicyStats[] customPolicies;

        /* { "責務": "戦闘データの不正を読込時に拒否します。", "処理": "能力値、通常攻撃、能力フラグ、復帰時間、跳躍の値、固有方針（行動の重複指定を含む）を調べ、不正はArgumentExceptionにします。", "引数": [], "戻り値": [] } */
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName))
                throw new ArgumentException("Character id and display name are required.");
            if (!Positive(maxHp) || !NonNegative(moveSpeed) || !NonNegative(carryCapacity) || maxCarryCount < 0 ||
                !NonNegative(attackDamage) || projectileHardness < 1 || !NonNegative(attackRange) ||
                !NonNegative(combatSkill) || combatSkill > 10 || !NonNegative(carrySkill) || carrySkill > 10)
                throw new ArgumentException("Character stats must be finite and within their allowed ranges: " + id);
            if (!Enum.IsDefined(typeof(NormalAttackMode), attackMode) || attackMode != NormalAttackMode.None && attackRange <= 0)
                throw new ArgumentException("Invalid normal attack configuration: " + id);
            const CharacterCapability allowed = CharacterCapability.Combat | CharacterCapability.CarryAmmo |
                CharacterCapability.OperateCannon | CharacterCapability.BoardEnemyShip | CharacterCapability.Support;
            if ((capabilities & ~allowed) != 0)
                throw new ArgumentException("Unsupported character capability (repair is not supported): " + id);
            if (!NonNegative(respawnSeconds)) throw new ArgumentException("Invalid respawn time: " + id);
            // 跳躍は、跳んでいる時間が正で、攻撃を避ける時間がその中に収まる必要があります。
            if (!Positive(jumpAirSeconds) || !NonNegative(jumpInvulnerableSeconds) || jumpInvulnerableSeconds > jumpAirSeconds ||
                !NonNegative(jumpCooldownSeconds))
                throw new ArgumentException("Invalid jump configuration: " + id);
            var keys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var policy in customPolicies ?? Array.Empty<CustomPolicyStats>())
            {
                if (policy == null || string.IsNullOrWhiteSpace(policy.key) || string.IsNullOrWhiteSpace(policy.displayName) ||
                    !keys.Add(policy.key) || (policy.requiredCapabilities & ~allowed) != 0)
                    throw new ArgumentException("Invalid custom policy: " + id);
                // 同じ行動の補正は先頭だけが使われるため、重複指定は拒否します。
                var actions = new HashSet<AiActionType>();
                foreach (var entry in policy.weights ?? Array.Empty<ActionWeightStats>())
                    if (entry == null || !Enum.IsDefined(typeof(AiActionType), entry.action) || !actions.Add(entry.action) ||
                        !NonNegative(entry.weight) || entry.weight > 4)
                        throw new ArgumentException("Invalid custom policy weight: " + id + "/" + policy.key);
            }
        }
        private static bool NonNegative(float value) => value >= 0 && !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool Positive(float value) => value > 0 && NonNegative(value);
    }

    [Serializable]
    public sealed class CrewFormation
    {
        // Slot 0 is the leader; slots 1-4 are allies. Repeated character ids are allowed.
        public string[] slots;
    }

    [Serializable]
    public sealed class BattleCrewDefinition
    {
        public const int TeamSize = 5;
        public CharacterStats[] characters;
        public CrewFormation player;
        public CrewFormation enemy;

        public void Validate()
        {
            if (characters == null || characters.Length == 0) throw new ArgumentException("Character definitions are required.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var character in characters)
            {
                if (character == null) throw new ArgumentException("Null character definition.");
                character.Validate();
                if (!ids.Add(character.id)) throw new ArgumentException("Duplicate character id: " + character.id);
            }
            ValidateFormation(player, ids);
            ValidateFormation(enemy, ids);
        }

        public CharacterStats[] GetTeam(TeamSide side)
        {
            Validate();
            if (side != TeamSide.Player && side != TeamSide.Enemy) throw new ArgumentOutOfRangeException(nameof(side));
            var formation = side == TeamSide.Player ? player : enemy;
            var lookup = new Dictionary<string, CharacterStats>(StringComparer.Ordinal);
            foreach (var character in characters) lookup.Add(character.id, character);
            var result = new CharacterStats[TeamSize];
            for (var slot = 0; slot < TeamSize; slot++) result[slot] = lookup[formation.slots[slot]];
            return result;
        }

        private static void ValidateFormation(CrewFormation formation, HashSet<string> ids)
        {
            if (formation == null || formation.slots == null || formation.slots.Length != TeamSize)
                throw new ArgumentException("Each crew formation must have exactly five slots.");
            foreach (var id in formation.slots)
                if (id == null || !ids.Contains(id)) throw new ArgumentException("Unknown character in crew formation: " + id);
        }
    }

    public sealed class CrewHealthState
    {
        public float MaxHp { get; }
        public float CurrentHp { get; private set; }
        public bool IsAlive => CurrentHp > 0;
        public CrewHealthState(float maxHp)
        {
            if (maxHp <= 0 || float.IsNaN(maxHp) || float.IsInfinity(maxHp)) throw new ArgumentOutOfRangeException(nameof(maxHp));
            MaxHp = CurrentHp = maxHp;
        }
        /* { 処理: 復帰時にHPを満タンへ戻します。 } */
        public void Restore() => CurrentHp = MaxHp;
        public bool ApplyDamage(float damage)
        {
            if (!IsAlive || damage <= 0 || float.IsNaN(damage) || float.IsInfinity(damage)) return false;
            CurrentHp = Math.Max(0, CurrentHp - damage);
            return true;
        }
    }
}
