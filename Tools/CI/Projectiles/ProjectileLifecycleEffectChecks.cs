using KadokaShipBattler.Ammo;
using KadokaShipBattler.Characters;

/* { 責務: 着弾時の召喚と時間切れの効果を本番モデルで検証します（ProjectileChecksの一部）。 } */
internal static partial class ProjectileChecks
{
    /* { 処理: 着地したときだけ生成要求が積まれ、撃墜・時間切れでは積まれないことを確認します。 } */
    private static void SummonOnLandScenarios()
    {
        var queue = new ProjectileSpawnQueue();
        var summon = new SummonOnLandProjectileEffect(queue, p => new[]
        {
            new ProjectileSpawnRequest(p.X, p.Y, p.X + 5, p.Y, 4, 1),
            new ProjectileSpawnRequest(p.X, p.Y, p.X - 5, p.Y, 4, 1)
        });
        var landing = new CharacterProjectileModel(0, 0, 4, 0, 10, 1);
        landing.AttachLifecycle(summon);
        landing.Advance(0.2f);
        Check(queue.Count == 0, "No summon while flying");
        landing.Advance(1f);
        var spawned = queue.Drain();
        Check(spawned.Count == 2 && spawned[0].StartX == 4f && spawned[1].TargetX == -1f, "Landing queues the requests at the landing point in order");

        var shotDown = new CharacterProjectileModel(0, 0, 4, 0, 10, 1);
        shotDown.AttachLifecycle(summon);
        shotDown.Destroy();
        Check(queue.Count == 0, "Destroyed projectile summons nothing");
        var nothing = new CharacterProjectileModel(0, 0, 1, 0, 10, 1);
        nothing.AttachLifecycle(new SummonOnLandProjectileEffect(queue, p => null));
        nothing.Advance(1f);
        Check(queue.Count == 0, "Null factory result queues nothing");
        Rejects(() => new SummonOnLandProjectileEffect(null, p => null), "Null queue rejected");
        Rejects(() => new SummonOnLandProjectileEffect(queue, null), "Null factory rejected");
    }

    /* { 処理: 飛行秒数が上限に達した弾だけが撃墜され、先に着地した弾は残ることを確認します。 } */
    private static void ExpireScenarios()
    {
        var log = new LifecycleLog();
        var chain = new ProjectileLifecycleChain().Add(new ExpireAfterSecondsProjectileEffect(1f)).Add(log);
        var slow = new CharacterProjectileModel(0, 0, 100, 0, 10, 1);
        slow.AttachLifecycle(chain);
        slow.Advance(0.6f);
        Check(slow.Status == ProjectileFlightStatus.Flying, "Shot lives before the lifetime");
        Check(slow.Advance(0.4f) == ProjectileFlightStatus.Destroyed && string.Join(",", log.Events) == "launch,tick,destroyed", "Shot expires exactly at the lifetime, is notified once, and gets no tick after destruction");

        var quick = new CharacterProjectileModel(0, 0, 2, 0, 10, 1);
        quick.AttachLifecycle(new ExpireAfterSecondsProjectileEffect(5f));
        quick.Advance(1f);
        Check(quick.Status == ProjectileFlightStatus.Landed, "Landing before the lifetime is not expired");
        Rejects(() => new ExpireAfterSecondsProjectileEffect(0f), "Zero lifetime rejected");
        Rejects(() => new ExpireAfterSecondsProjectileEffect(float.NaN), "NaN lifetime rejected");
    }
}
