using KadokaShipBattler.Characters;
using NUnit.Framework;
using UnityEngine;

namespace KadokaShipBattler.Tests
{
    /* {
        "責務": { "CrewJumpTests": "跳躍中の船員が攻撃を受けず、跳躍の終わりで受けるようになることを確かめます" },
        "フィールド": {},
        "処理": ["跳躍の値を持つ定義から船員を作る", "跳躍の攻撃を避ける時間の中と後でダメージを比べる"]
    } */
    public sealed class CrewJumpTests
    {
        /* {
            "責務": { "JumpInvulnerabilityBlocksDamageUntilItEnds": "攻撃を避ける時間の中はダメージを受けず、過ぎた後は受けることを確かめます" },
            "処理": ["跳んでダメージを与えようとし、HPが変わらないことを見る", "攻撃を避ける時間を過ぎてからダメージを与え、HPが減ることを見る"],
            "引数": {},
            "戻り値": []
        } */
        [Test]
        public void JumpInvulnerabilityBlocksDamageUntilItEnds()
        {
            var definition = ScriptableObject.CreateInstance<CharacterDefinition>();
            definition.Initialize(new CharacterStats
            {
                id = "jump", displayName = "Jump", maxHp = 100, moveSpeed = 1,
                jumpAirSeconds = 0.4f, jumpInvulnerableSeconds = 0.3f, jumpCooldownSeconds = 1f,
            });
            var go = new GameObject("CrewJumpTest");
            try
            {
                var crew = go.AddComponent<CrewMember>();
                crew.Initialize(definition, TeamSide.Player);

                Assert.IsTrue(crew.TryJump());
                // 跳んでいる間の最初は攻撃を避けられます。
                Assert.IsFalse(crew.ApplyDamage(30f));
                Assert.AreEqual(100f, crew.CurrentHp);

                crew.AdvanceJump(0.35f);
                Assert.IsTrue(crew.IsAirborne && !crew.IsJumpInvulnerable);
                // 攻撃を避けられる時間を過ぎたので、ダメージを受けます。
                Assert.IsTrue(crew.ApplyDamage(30f));
                Assert.AreEqual(70f, crew.CurrentHp);
            }
            finally
            {
                Object.Destroy(go);
                Object.Destroy(definition);
            }
        }
    }
}
