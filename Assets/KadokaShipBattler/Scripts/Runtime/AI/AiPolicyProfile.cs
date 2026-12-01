using System;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.AI
{
    /* {
        責務: 方針の識別子と設定対象を表します。
        前提: 小さな列挙型は、直接使用する定義型と同じファイルに置きます。
    } */
    public enum AiPolicyId { Balanced, Bombard, Defend, Automatic, Supply, Gunner, Guard, MobileSupply, Custom }
    /* { 責務: 定義をチーム用と個人用に区別します。前提: 定義に従属する小さな型です。 } */
    public enum AiPolicyScope { Team, Individual }

    /* {
        責務: キャラ固有方針が、行動ごとの補正値を返す拡張口（Action Provider）です。
        前提: 実装は純粋で、能力制限や候補の生成条件を解除しません。返す値は有限の0から4に限り、範囲外は中立の1として扱われます。
    } */
    public interface IAiPolicyActionProvider
    {
        /* { 処理: 指定行動の補正値を返します。引数: actionは評価対象の行動。戻り値: 0から4の有限値です。 } */
        float GetWeight(AiActionType action);
    }

    /* {
        責務: 方針の表示、必要能力、行動別の重みを不変データとして保持します。
        前提: 重みは有限の0から4。指定しない行動の重みは1です。
    } */
    public sealed class AiPolicyProfile
    {
        public AiPolicyId Id { get; }
        // 方針の一意キー。標準方針は列挙名、キャラ固有方針は定義側が与える文字列です。
        public string Key { get; }
        public AiPolicyScope Scope { get; }
        public string DisplayName { get; }
        public CharacterCapability RequiredCapabilities { get; }
        public bool RequiresAttack { get; }
        public bool RequiresMobility { get; }
        private readonly float carryWeight;
        private readonly float loadWeight;
        private readonly float fireWeight;
        private readonly float defenseWeight;
        private readonly IAiPolicyActionProvider provider;

        /* {
            処理: 標準方針の識別子、表示、重みを検証して保持します。
            引数: capabilitiesは必要能力。attackとmobilityは追加条件です。
            例外: 不正な列挙値、空の表示名、範囲外の重み、Customの識別子を拒否します（Customは CreateCustom 専用）。
        } */
        public AiPolicyProfile(AiPolicyId id, AiPolicyScope scope, string displayName,
            CharacterCapability capabilities = CharacterCapability.None, bool attack = false, bool mobility = false,
            float carry = 1, float load = 1, float fire = 1, float defense = 1)
            : this(id, id.ToString(), scope, displayName, capabilities, attack, mobility, carry, load, fire, defense, null)
        {
        }

        /* {
            処理: キャラ固有方針を、キー・必要能力・Action Providerから作ります。個人方針としてのみ使えます。
            引数: keyはキャラ内で一意の空でない文字列、providerは行動別補正の提供元（null不可）。
            戻り値: Idが Custom の方針。例外: 空のキー・表示名、nullのprovider、不正な能力を拒否します。
        } */
        public static AiPolicyProfile CreateCustom(string key, string displayName, IAiPolicyActionProvider provider,
            CharacterCapability capabilities = CharacterCapability.None, bool attack = false, bool mobility = false)
        {
            if (string.IsNullOrWhiteSpace(key) || provider == null) throw new ArgumentException("Invalid custom policy.");
            return new AiPolicyProfile(AiPolicyId.Custom, key, AiPolicyScope.Individual, displayName, capabilities,
                attack, mobility, 1, 1, 1, 1, provider);
        }

        private AiPolicyProfile(AiPolicyId id, string key, AiPolicyScope scope, string displayName,
            CharacterCapability capabilities, bool attack, bool mobility,
            float carry, float load, float fire, float defense, IAiPolicyActionProvider provider)
        {
            // 無効な定義を設定画面や評価関数へ渡しません。
            const CharacterCapability supported = CharacterCapability.Combat | CharacterCapability.CarryAmmo |
                CharacterCapability.OperateCannon | CharacterCapability.BoardEnemyShip | CharacterCapability.Support;
            // Custom は provider 付きの専用経路でだけ作れます。
            var customMismatch = (id == AiPolicyId.Custom) != (provider != null);
            if (!Enum.IsDefined(typeof(AiPolicyId), id) || !Enum.IsDefined(typeof(AiPolicyScope), scope) ||
                customMismatch || (id == AiPolicyId.Custom && scope != AiPolicyScope.Individual) ||
                (capabilities & ~supported) != 0 ||
                string.IsNullOrWhiteSpace(displayName) || !UtilityRules.Range(carry, 0, 4) ||
                !UtilityRules.Range(load, 0, 4) || !UtilityRules.Range(fire, 0, 4) || !UtilityRules.Range(defense, 0, 4))
                throw new ArgumentException("Invalid policy definition.");
            Id = id;
            Key = key;
            Scope = scope;
            DisplayName = displayName;
            RequiredCapabilities = capabilities;
            RequiresAttack = attack;
            RequiresMobility = mobility;
            carryWeight = carry;
            loadWeight = load;
            fireWeight = fire;
            defenseWeight = defense;
            this.provider = provider;
        }

        /* {
            処理: 対象の行動に対応する補正値を返します。キャラ固有方針は Action Provider に問い合わせます。
            戻り値: 未対応の行動は中立の1です。Providerの値が有限の0から4でなければ中立の1です。能力制限を解除しません。
        } */
        public float GetWeight(AiActionType action)
        {
            if (provider != null)
            {
                var value = provider.GetWeight(action);
                return UtilityRules.Range(value, 0, 4) ? value : 1;
            }
            // 未実装の行動にも誤った優先順位を付けません。
            return action switch
            {
                AiActionType.CarryAmmo => carryWeight,
                AiActionType.LoadCannon => loadWeight,
                AiActionType.OperateCannon => fireWeight,
                AiActionType.DefendShip => defenseWeight,
                _ => 1
            };
        }
    }
}
