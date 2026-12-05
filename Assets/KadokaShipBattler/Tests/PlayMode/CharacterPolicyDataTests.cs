using System.Text.RegularExpressions;
using KadokaShipBattler.AI;
using KadokaShipBattler.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace KadokaShipBattler.Tests
{
    /* { 責務: キャラクター定義の方針データ（許可する標準方針・固有方針）が、方針の状態へ正しく渡ることを検証します。 } */
    public sealed class CharacterPolicyDataTests
    {
        private CharacterDefinition definition;
        private ActionWeightProviderAsset provider;

        [SetUp]
        public void SetUp()
        {
            definition = ScriptableObject.CreateInstance<CharacterDefinition>();
            definition.Initialize("gunner", "Gunner", CharacterCapability.Combat | CharacterCapability.CarryAmmo | CharacterCapability.OperateCannon, 4f, 5f);
            provider = ScriptableObject.CreateInstance<ActionWeightProviderAsset>();
            provider.SetWeights(new[] { new ActionWeightProviderAsset.Entry { action = AiActionType.OperateCannon, weight = 3f } });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(definition);
            Object.DestroyImmediate(provider);
        }

        [Test]
        public void DefinitionAllowListRestrictsStandardPolicies()
        {
            definition.SetPolicyData(new[] { AiPolicyId.Supply }, null);
            var state = new AiPolicyState();
            Assert.IsTrue(state.Register(1, CrewPolicyDirector.BuildAbilities(definition), CrewPolicyDirector.BuildCustomPolicies(definition)));
            Assert.AreEqual("Policy not allowed for this character", state.GetUnavailableReason(1, AiPolicyId.Guard));
            Assert.IsFalse(state.TrySetIndividualPolicy(1, AiPolicyId.Guard));
            Assert.IsTrue(state.TrySetIndividualPolicy(1, AiPolicyId.Supply));
        }

        [Test]
        public void EmptyAllowListKeepsCapabilityOnlyRules()
        {
            var state = new AiPolicyState();
            Assert.IsTrue(state.Register(1, CrewPolicyDirector.BuildAbilities(definition), CrewPolicyDirector.BuildCustomPolicies(definition)));
            Assert.IsTrue(state.TrySetIndividualPolicy(1, AiPolicyId.Guard));
        }

        [Test]
        public void CustomPolicyFromDefinitionIsSelectableOnlyForThatCharacter()
        {
            definition.SetPolicyData(null, new[] { new CharacterCustomPolicy { key = "ace-gunner", displayName = "Ace gunner", requiredCapabilities = CharacterCapability.OperateCannon, provider = provider } });
            var other = ScriptableObject.CreateInstance<CharacterDefinition>();
            other.Initialize("other", "Other", CharacterCapability.Combat | CharacterCapability.OperateCannon, 4f, 5f);
            try
            {
                var state = new AiPolicyState();
                Assert.IsTrue(state.Register(1, CrewPolicyDirector.BuildAbilities(definition), CrewPolicyDirector.BuildCustomPolicies(definition)));
                Assert.IsTrue(state.Register(2, CrewPolicyDirector.BuildAbilities(other), CrewPolicyDirector.BuildCustomPolicies(other)));
                Assert.IsTrue(state.TrySetCustomPolicy(1, "ace-gunner"));
                Assert.AreEqual("ace-gunner", state.GetIndividualPolicyKey(1));
                Assert.AreEqual(3f, state.GetWeight(1, AiActionType.OperateCannon, 1f, false), 0.001f);
                Assert.IsFalse(state.TrySetCustomPolicy(2, "ace-gunner"), "Another character cannot use it");
            }
            finally { Object.DestroyImmediate(other); }
        }

        /* { "責務": "不正な固有方針があっても船員を登録できることを確認します。", "処理": "空キー、provider未設定、重複キーを混ぜ、有効な1件だけが残ることを調べます。", "引数": [], "戻り値": [] } */
        [Test]
        public void InvalidOrDuplicateCustomPoliciesAreSkippedWithoutBlockingRegistration()
        {
            definition.SetPolicyData(null, new[]
            {
                new CharacterCustomPolicy { key = "", displayName = "No key", provider = provider },
                new CharacterCustomPolicy { key = "no-provider", displayName = "No provider" },
                new CharacterCustomPolicy { key = "ace", displayName = "Ace", provider = provider },
                new CharacterCustomPolicy { key = "ace", displayName = "Ace again", provider = provider }
            });
            LogAssert.Expect(LogType.Warning, new Regex("Invalid custom policy ignored"));
            LogAssert.Expect(LogType.Warning, new Regex("Invalid custom policy ignored"));
            LogAssert.Expect(LogType.Warning, new Regex("Duplicate custom policy key ignored"));
            var profiles = CrewPolicyDirector.BuildCustomPolicies(definition);
            Assert.AreEqual(1, profiles.Count);
            var state = new AiPolicyState();
            Assert.IsTrue(state.Register(1, CrewPolicyDirector.BuildAbilities(definition), profiles));
            Assert.IsTrue(state.TrySetCustomPolicy(1, "ace"));
        }

        [Test]
        public void CustomPolicyDoesNotLiftCapabilityLimits()
        {
            definition.Initialize("weak", "Weak", CharacterCapability.None, 4f, 5f);
            definition.SetPolicyData(null, new[] { new CharacterCustomPolicy { key = "needs-cannon", displayName = "Needs cannon", requiredCapabilities = CharacterCapability.OperateCannon, provider = provider } });
            var state = new AiPolicyState();
            Assert.IsTrue(state.Register(1, CrewPolicyDirector.BuildAbilities(definition), CrewPolicyDirector.BuildCustomPolicies(definition)));
            Assert.IsFalse(state.TrySetCustomPolicy(1, "needs-cannon"));
            Assert.AreEqual("Required ability missing", state.GetCustomUnavailableReason(1, "needs-cannon"));
        }
    }
}
