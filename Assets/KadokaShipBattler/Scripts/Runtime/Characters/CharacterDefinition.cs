using KadokaShipBattler.AI;
using UnityEngine;

namespace KadokaShipBattler.Characters
{
    [CreateAssetMenu(menuName = "Kadoka Ship Battler/Character Definition", fileName = "CharacterDefinition")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        [SerializeField] private string characterId = "character";
        [SerializeField] private string displayName = "Character";
        [SerializeField] private CharacterCapability capabilities = CharacterCapability.None;

        [Header("Base stats")]
        [Min(0f)][SerializeField] private float moveSpeed = 4f;
        [Range(0f, 10f)][SerializeField] private float combatSkill = 5f;
        [Range(0f, 10f)][SerializeField] private float carrySkill = 5f;
        [Min(0f)][SerializeField] private float carryCapacity = 5f;
        [Min(0)][SerializeField] private int maxCarryCount = 1;
        [Min(1f)][SerializeField] private float maxHp = 100f;
        [SerializeField] private NormalAttackMode attackMode = NormalAttackMode.Contact;
        [Min(0f)][SerializeField] private float attackDamage = 25f;
        [Min(0f)][SerializeField] private float attackRange = 0.9f;
        [Min(1)][SerializeField] private int projectileHardness = 1;
        [SerializeField] private bool canFly;
        [SerializeField] private bool canPhase;
        // 戦闘不能から自船へ復帰するまでの秒数。データから変更できます。
        [Min(0f)][SerializeField] private float respawnSeconds = 10f;
        // 跳躍の数値。跳んでいる秒数、その中で攻撃を避けられる秒数、着地後に次へ跳ぶまでの秒数です。
        [Header("Jump")]
        [Min(0.01f)][SerializeField] private float jumpAirSeconds = 0.4f;
        [Min(0f)][SerializeField] private float jumpInvulnerableSeconds = 0.3f;
        [Min(0f)][SerializeField] private float jumpCooldownSeconds = 1f;
        // 選べる標準の個人方針。空なら能力条件だけで決まります。自由行動は常に選べます。
        [SerializeField] private AiPolicyId[] allowedPolicyIds = new AiPolicyId[0];
        // このキャラだけが選べる固有方針。
        [SerializeField] private CharacterCustomPolicy[] customPolicies = new CharacterCustomPolicy[0];

        // 戦闘データから作った補正値アセット。この定義と一緒に破棄します。
        private readonly System.Collections.Generic.List<ActionWeightProviderAsset> ownedProviders = new();

        public string CharacterId => characterId;
        public string DisplayName => displayName;
        public CharacterCapability Capabilities => capabilities;
        public float MoveSpeed => moveSpeed;
        public float CombatSkill => combatSkill;
        public float CarrySkill => carrySkill;
        public float CarryCapacity => carryCapacity;
        public int MaxCarryCount => maxCarryCount;
        public float MaxHp => maxHp;
        public NormalAttackMode AttackMode => attackMode;
        public float AttackDamage => attackDamage;
        public float AttackRange => attackRange;
        public int ProjectileHardness => projectileHardness;
        public bool CanFly => canFly;
        public bool CanPhase => canPhase;
        public float RespawnSeconds => respawnSeconds;
        public float JumpAirSeconds => jumpAirSeconds;
        public float JumpInvulnerableSeconds => jumpInvulnerableSeconds;
        public float JumpCooldownSeconds => jumpCooldownSeconds;
        public System.Collections.Generic.IReadOnlyList<AiPolicyId> AllowedPolicyIds => allowedPolicyIds ?? new AiPolicyId[0];
        public System.Collections.Generic.IReadOnlyList<CharacterCustomPolicy> CustomPolicies => customPolicies ?? new CharacterCustomPolicy[0];

        /* { 処理: 許可する標準方針と固有方針を設定します。引数: allowedは許可する標準方針（空は制限なし）、customsは固有方針。 } */
        public void SetPolicyData(AiPolicyId[] allowed, CharacterCustomPolicy[] customs)
        {
            allowedPolicyIds = allowed ?? new AiPolicyId[0];
            customPolicies = customs ?? new CharacterCustomPolicy[0];
        }

        public void Initialize(string id, string name, CharacterCapability allowedCapabilities, float speed, float combat,
            float capacity = 5f, int maxCount = 1)
        {
            if (capacity < 0 || float.IsNaN(capacity) || float.IsInfinity(capacity))
                throw new System.ArgumentOutOfRangeException(nameof(capacity));
            if (maxCount < 0) throw new System.ArgumentOutOfRangeException(nameof(maxCount));
            characterId = id;
            displayName = name;
            capabilities = allowedCapabilities & ~CharacterCapability.Repair;
            moveSpeed = Mathf.Max(0f, speed);
            combatSkill = Mathf.Clamp(combat, 0f, 10f);
            carryCapacity = capacity;
            maxCarryCount = maxCount;
            attackDamage = Mathf.Max(1f, combatSkill * 5f);
        }

        /* { "責務": "戦闘データからキャラ定義を設定します。", "処理": "能力値、復帰時間、跳躍の値、許可する標準方針、固有方針を反映します。", "引数": ["stats: 戦闘データの1キャラ分"], "戻り値": [], "エラー": ["不正なデータ、未知または個人用でない方針名はArgumentException"] } */
        public void Initialize(CharacterStats stats)
        {
            if (stats == null) throw new System.ArgumentNullException(nameof(stats));
            stats.Validate();
            Initialize(stats.id, stats.displayName, stats.capabilities, stats.moveSpeed, stats.combatSkill,
                stats.carryCapacity, stats.maxCarryCount);
            carrySkill = stats.carrySkill;
            maxHp = stats.maxHp;
            attackMode = stats.attackMode;
            attackDamage = stats.attackDamage;
            attackRange = stats.attackRange;
            projectileHardness = stats.projectileHardness;
            canFly = stats.canFly;
            canPhase = stats.canPhase;
            respawnSeconds = stats.respawnSeconds;
            jumpAirSeconds = stats.jumpAirSeconds;
            jumpInvulnerableSeconds = stats.jumpInvulnerableSeconds;
            jumpCooldownSeconds = stats.jumpCooldownSeconds;
            DestroyOwnedProviders();
            SetPolicyData(ParsePolicies(stats), BuildPolicyData(stats));
        }

        /* { "責務": "標準方針の名前を列挙値へ変換します。", "処理": "個人方針の一覧にある名前だけを受け付けます。", "引数": ["stats: 戦闘データ"], "戻り値": ["許可する標準方針。指定なしは空"] } */
        private static AiPolicyId[] ParsePolicies(CharacterStats stats)
        {
            var names = stats.allowedPolicies ?? new string[0];
            var result = new AiPolicyId[names.Length];
            for (var index = 0; index < names.Length; index++)
            {
                var found = false;
                foreach (var profile in AiPolicyCatalog.Individual)
                {
                    if (profile.Id.ToString() != names[index]) continue;
                    result[index] = profile.Id;
                    found = true;
                }
                if (!found) throw new System.ArgumentException("Unknown individual policy: " + stats.id + "/" + names[index]);
            }
            return result;
        }

        /* { "責務": "固有方針のデータを定義へ変換します。", "処理": "行動別補正のアセットを実行時に作り、固有方針へ渡します。", "引数": ["stats: 戦闘データ"], "戻り値": ["固有方針。指定なしは空"] } */
        private CharacterCustomPolicy[] BuildPolicyData(CharacterStats stats)
        {
            var source = stats.customPolicies ?? new CustomPolicyStats[0];
            var result = new CharacterCustomPolicy[source.Length];
            for (var index = 0; index < source.Length; index++)
            {
                var data = source[index];
                var weights = data.weights ?? new ActionWeightStats[0];
                var entries = new ActionWeightProviderAsset.Entry[weights.Length];
                for (var entry = 0; entry < weights.Length; entry++)
                    entries[entry] = new ActionWeightProviderAsset.Entry { action = weights[entry].action, weight = weights[entry].weight };
                var provider = CreateInstance<ActionWeightProviderAsset>();
                provider.SetWeights(entries);
                ownedProviders.Add(provider);
                result[index] = new CharacterCustomPolicy
                {
                    key = data.key,
                    displayName = data.displayName,
                    requiredCapabilities = data.requiredCapabilities,
                    requiresAttack = data.requiresAttack,
                    requiresMobility = data.requiresMobility,
                    provider = provider
                };
            }
            return result;
        }

        /* { "責務": "この定義が作った補正値アセットを破棄します。", "処理": "実行中と編集中で適切な破棄を使います。", "引数": [], "戻り値": [] } */
        private void DestroyOwnedProviders()
        {
            foreach (var provider in ownedProviders)
            {
                if (provider == null) continue;
                if (Application.isPlaying) Destroy(provider);
                else DestroyImmediate(provider);
            }
            ownedProviders.Clear();
        }

        /* { "責務": "定義の破棄時に所有物を片付けます。", "処理": "作成した補正値アセットを破棄します。", "引数": [], "戻り値": [] } */
        private void OnDestroy() => DestroyOwnedProviders();

        public bool HasCapability(CharacterCapability capability)
        {
            return (capability & CharacterCapability.Repair) == 0 && (capabilities & capability) == capability;
        }
    }
}
