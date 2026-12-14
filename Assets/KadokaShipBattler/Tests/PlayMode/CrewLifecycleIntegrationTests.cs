using System.Collections;
using System.Reflection;
using KadokaShipBattler.Characters;
using KadokaShipBattler.Core;
using KadokaShipBattler.Ships;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace KadokaShipBattler.Tests
{
    /* { 責務: 船員の戦闘不能と復帰が、実際のシーンで共通の状態機械として動くことを検証します。 } */
    public sealed class CrewLifecycleIntegrationTests
    {
        private BattlePrototype arena;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return SceneManager.LoadSceneAsync("BattlePrototype");
            arena = Object.FindFirstObjectByType<BattlePrototype>();
            arena.EnemyActionsEnabled = false;
            arena.AllyActionsEnabled = false;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (arena != null) Object.Destroy(arena.gameObject);
            yield return null;
        }

        /* { 処理: 復帰時間をデータ（定義の項目）から短くします。最初の戦闘不能より前に呼びます。 } */
        private static void SetRespawnSeconds(CrewMember crew, float seconds)
        {
            var field = typeof(CharacterDefinition).GetField("respawnSeconds", BindingFlags.Instance | BindingFlags.NonPublic);
            field.SetValue(crew.Definition, seconds);
        }

        [UnityTest]
        public IEnumerator DownedCrewRespawnsAtSpawnWithFullHp()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            var spawn = crew.transform.position;
            SetRespawnSeconds(crew, 0.2f);
            crew.transform.position = spawn + new Vector3(3f, 1f, 0f);
            Assert.IsTrue(crew.ApplyDamage(crew.Definition.MaxHp));
            Assert.IsFalse(crew.IsAlive);
            Assert.AreNotEqual(CrewLifecycleState.Active, crew.LifecycleState);
            Assert.IsFalse(arena.PlayerCrew[0].IsAvailable, "Downed crew is not available to AI, switching or reservations");
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(crew.IsAlive);
            Assert.AreEqual(CrewLifecycleState.Active, crew.LifecycleState);
            Assert.AreEqual(crew.Definition.MaxHp, crew.CurrentHp, 0.001f);
            Assert.AreEqual(spawn.x, crew.transform.position.x, 0.001f);
            Assert.AreEqual(spawn.y, crew.transform.position.y, 0.001f);
        }

        /* { 処理: 敵船へ乗り込んだ船員が倒されても、同じ復帰処理で自船に戻り、乗り込み状態が解除されることを確認します。 } */
        [UnityTest]
        public IEnumerator BoardedCrewDefeatedRespawnsOnOwnShipAndClearsBoarding()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            var controller = crew.GetComponent<PlayerCrewController>();
            var spawn = crew.transform.position;
            SetRespawnSeconds(crew, 0.2f);
            controller.HasBoarded = true;
            crew.transform.position = spawn + new Vector3(8f, 0f, 0f);
            Assert.IsTrue(crew.ApplyDamage(crew.Definition.MaxHp));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(crew.IsAlive);
            Assert.IsFalse(controller.HasBoarded, "Boarding state is cleared on respawn");
            Assert.AreEqual(spawn.x, crew.transform.position.x, 0.001f);
            Assert.AreEqual(spawn.y, crew.transform.position.y, 0.001f);
        }

        /* { "責務": "装填中に倒れた船員が砲台に残らないことを確認します。", "処理": "自船の砲台へ装填して倒し、直後と復帰後の砲台と操作状態を調べます。", "引数": [], "戻り値": ["テストの進行"] } */
        [UnityTest]
        public IEnumerator DownedPassengerLeavesTheCannonAndRespawnsControllable()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            var cannon = arena.PlayerCannon;
            SetRespawnSeconds(crew, 0.2f);
            Assert.IsTrue(cannon.TryLoadCharacter(crew));
            Assert.IsTrue(crew.ApplyDamage(crew.Definition.MaxHp));
            Assert.IsFalse(cannon.IsLoaded, "Downed passenger is released from the cannon");
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(crew.IsAlive);
            Assert.IsFalse(cannon.IsLoaded);
            Assert.IsTrue(crew.GetComponent<PlayerCrewController>().enabled);
        }

        /* { "責務": "飛行中に攻撃で倒れた船員が着地しないことを確認します。", "処理": "発射直後に倒し、復帰後の位置と侵入状態を調べます。", "引数": [], "戻り値": ["テストの進行"] } */
        [UnityTest]
        public IEnumerator CrewDownedInFlightEndsTheFlightAndRespawnsAtHome()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            var controller = crew.GetComponent<PlayerCrewController>();
            var spawn = crew.transform.position;
            SetRespawnSeconds(crew, 0.2f);
            var flight = CharacterProjectile.Launch(crew, spawn, arena.EnemyShip);
            Assert.IsNotNull(flight);
            Assert.IsTrue(crew.ApplyDamage(crew.Definition.MaxHp));
            Assert.IsFalse(flight.enabled, "Flight ends as soon as the passenger is downed");
            yield return new WaitForSeconds(2f);
            Assert.IsTrue(crew.IsAlive);
            Assert.IsFalse(controller.HasBoarded);
            Assert.IsTrue(controller.enabled);
            Assert.AreEqual(spawn.x, crew.transform.position.x, 0.001f);
            Assert.AreEqual(spawn.y, crew.transform.position.y, 0.001f);
        }

        /* { "責務": "コア破壊と同じフレームの復帰を防ぐことを確認します。", "処理": "戦闘の更新より先に船員の更新を呼びます。", "引数": [], "戻り値": ["テストの進行"] } */
        [UnityTest]
        public IEnumerator CrewUpdateBeforeTheArenaDoesNotRespawnAfterTheCoreFalls()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            SetRespawnSeconds(crew, 0f);
            yield return null;
            Assert.IsTrue(crew.ApplyDamage(crew.Definition.MaxHp));
            var ship = arena.PlayerShip.BattleState;
            ship.ApplyHullDamage(ship.MaxHull);
            ship.TryDamageCore(ship.MaxCore);
            crew.SendMessage("Update");
            Assert.IsFalse(crew.IsAlive, "No respawn in the frame the core is destroyed");
        }

        [UnityTest]
        public IEnumerator DownedCrewDoesNotRespawnAfterTheCoreIsDestroyed()
        {
            var crew = arena.PlayerCrew[0].GetComponent<CrewMember>();
            SetRespawnSeconds(crew, 0.2f);
            var ship = arena.PlayerShip.BattleState;
            ship.ApplyHullDamage(ship.MaxHull);
            ship.TryDamageCore(ship.MaxCore);
            yield return null;
            Assert.IsTrue(arena.IsFinished);
            crew.ApplyDamage(crew.Definition.MaxHp);
            yield return new WaitForSeconds(0.6f);
            Assert.IsFalse(crew.IsAlive, "No respawn once the core is destroyed");
        }
    }
}
