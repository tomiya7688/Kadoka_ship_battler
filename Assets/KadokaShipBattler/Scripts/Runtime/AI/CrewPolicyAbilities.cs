using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.AI
{
    /* {
        責務: 個人方針の選択可否に必要な能力を値として保持します。
        前提: Unityオブジェクトや敵の現在状態を参照しません。
    } */
    public sealed class CrewPolicyAbilities
    {
        private readonly CharacterCapability capabilities;
        private readonly bool canAttack;
        private readonly bool canCarry;
        private readonly bool hasSpecialMobility;
        // キャラ定義が許可する標準の個人方針。nullは制限なしです。
        private readonly HashSet<AiPolicyId> allowedPolicies;

        /* {
            処理: 攻撃、運搬、特殊移動の実行条件を確定します。
            引数: capacityは重量上限、maxCountは保持数上限です。
            例外: 重量上限と保持数の不正値を拒否します。
        } */
        public CrewPolicyAbilities(CharacterCapability capabilities, bool canAttack, float capacity,
            int maxCount, bool canFly, bool canPhase, IReadOnlyCollection<AiPolicyId> allowedPolicies = null)
        {
            // 運搬フラグだけでは、実際に弾を保持できるとは限りません。
            const CharacterCapability supported = CharacterCapability.Combat | CharacterCapability.CarryAmmo |
                CharacterCapability.OperateCannon | CharacterCapability.BoardEnemyShip | CharacterCapability.Support;
            if ((capabilities & ~supported) != 0 || !UtilityRules.Range(capacity, 0, float.MaxValue) || maxCount < 0)
                throw new ArgumentException("Invalid policy carry limits.");
            this.capabilities = capabilities;
            this.canAttack = canAttack;
            canCarry = capacity > 0 && maxCount > 0;
            hasSpecialMobility = canFly || canPhase;
            // 空の一覧は制限なしとして扱い、既存の定義を変えません。
            if (allowedPolicies != null && allowedPolicies.Count > 0) this.allowedPolicies = new HashSet<AiPolicyId>(allowedPolicies);
        }

        /* {
            処理: 選択不可の最初の理由を返します。
            戻り値: 全条件を満たす場合は空文字列です。
        } */
        public string GetUnavailableReason(AiPolicyProfile policy)
        {
            // 表示と設定APIで同じ能力条件を使います。
            if (policy == null) return "Unknown policy";
            if ((capabilities & policy.RequiredCapabilities) != policy.RequiredCapabilities) return "Required ability missing";
            // 能力を満たしていても、キャラ定義が許可していない標準方針は選べません。自由行動(Automatic)と固有方針は対象外です。
            if (allowedPolicies != null && policy.Id != AiPolicyId.Custom && policy.Id != AiPolicyId.Automatic && !allowedPolicies.Contains(policy.Id))
                return "Policy not allowed for this character";
            if (policy.RequiresAttack && !canAttack) return "No attack available";
            if ((policy.RequiredCapabilities & CharacterCapability.CarryAmmo) != 0 && !canCarry) return "Cannot carry ammo";
            if (policy.RequiresMobility && !hasSpecialMobility) return "Requires flight or phase";
            return string.Empty;
        }
    }
}
