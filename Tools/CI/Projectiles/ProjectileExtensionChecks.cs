using KadokaShipBattler.Ammo;
using KadokaShipBattler.Characters;

/* { 責務: 範囲消去・命中時の召喚・高硬さの盾を本番モデルで検証します（ProjectileChecksの一部）。 } */
internal static partial class ProjectileChecks
{
    /* { 処理: 範囲消去が着地点の範囲内の飛行中の弾だけを消し、保護タグと遠方の弾は残すことを確認します。 } */
    private static void AreaClearEffectScenarios()
    {
        var landing = new CharacterProjectileModel(0, 0, 2, 0, 10, 1);
        var near = new CharacterProjectileModel(2, 1, 100, 1, 10, 1);
        var far = new CharacterProjectileModel(50, 0, 100, 0, 10, 1);
        var kept = new CharacterProjectileModel(2, 0.5f, 100, 0.5f, 10, 1).AddTag("keep");
        landing.AttachLifecycle(new AreaClearProjectileEffect(3f, () => new[] { landing, near, far, kept }, "keep"));
        landing.Advance(1f);
        Check(landing.Status == ProjectileFlightStatus.Landed, "Area clear shot lands");
        Check(near.Status == ProjectileFlightStatus.Destroyed, "Area clear removes a flying projectile inside the radius");
        Check(far.Status == ProjectileFlightStatus.Flying, "Area clear keeps a projectile outside the radius");
        Check(kept.Status == ProjectileFlightStatus.Flying, "Area clear keeps a protected tagged projectile");

        var noRadius = new CharacterProjectileModel(0, 0, 2, 0, 10, 1);
        var touching = new CharacterProjectileModel(2, 0, 100, 0, 10, 1);
        noRadius.AttachLifecycle(new AreaClearProjectileEffect(0f, () => new[] { touching }));
        noRadius.Advance(1f);
        Check(touching.Status == ProjectileFlightStatus.Destroyed, "Zero radius still clears a projectile on the landing point (boundary included)");
        Rejects(() => new AreaClearProjectileEffect(-1f, () => null), "Negative radius rejected");
        Rejects(() => new AreaClearProjectileEffect(float.NaN, () => null), "NaN radius rejected");
        Rejects(() => new AreaClearProjectileEffect(1f, null), "Null candidates rejected");
    }

    /* { 処理: 命中時の召喚が飛行中の船員命中だけで生成要求を積むことを確認します。 } */
    private static void SummonOnHitScenarios()
    {
        var queue = new ProjectileSpawnQueue();
        var summon = new SummonOnHitProjectileEffect(queue, p => new[]
        {
            new ProjectileSpawnRequest(p.X, p.Y, p.X + 5, p.Y, 4, 1),
            new ProjectileSpawnRequest(p.X, p.Y, p.X - 5, p.Y, 4, 1)
        });
        var shot = new CharacterProjectileModel(0, 0, 100, 0, 10, 1);
        shot.AttachLifecycle(summon);
        Check(queue.Count == 0, "Summon on hit queues nothing before a hit");
        shot.NotifyHitCrew();
        var spawned = queue.Drain();
        Check(spawned.Count == 2 && spawned[0].TargetX == shot.X + 5, "Crew hit queues the requests in order");

        var destroyed = new CharacterProjectileModel(0, 0, 100, 0, 10, 1);
        destroyed.AttachLifecycle(summon);
        destroyed.Destroy();
        destroyed.NotifyHitCrew();
        Check(queue.Count == 0, "Destroyed projectile summons nothing on hit");

        var nothing = new CharacterProjectileModel(0, 0, 100, 0, 10, 1);
        nothing.AttachLifecycle(new SummonOnHitProjectileEffect(queue, p => null));
        nothing.NotifyHitCrew();
        Check(queue.Count == 0, "Null factory result on hit queues nothing");
        Rejects(() => new SummonOnHitProjectileEffect(null, p => null), "Null queue rejected for summon on hit");
        Rejects(() => new SummonOnHitProjectileEffect(queue, null), "Null factory rejected for summon on hit");
    }

    /* { 処理: 盾の基本例として、硬さが高い弾は通常の衝突で耐え、硬さを使い切ると撃墜されることを確認します。 } */
    private static void HighHardnessShieldScenarios()
    {
        var shield = new CharacterProjectileModel(0, 0, 100, 0, 10, 5);
        for (var i = 0; i < 4; i++) shield.Hit();
        Check(shield.Status == ProjectileFlightStatus.Flying, "High hardness shield survives the normal hits below its hardness");
        shield.Hit();
        Check(shield.Status == ProjectileFlightStatus.Destroyed, "High hardness shield is destroyed when its hardness is used up");
    }

    /* { 処理: 拡張の検査を順に実行します。 } */
    private static void ExtensionScenarios()
    {
        AreaClearEffectScenarios();
        SummonOnHitScenarios();
        HighHardnessShieldScenarios();
    }
}
