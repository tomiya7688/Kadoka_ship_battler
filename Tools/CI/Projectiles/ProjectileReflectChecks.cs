using KadokaShipBattler.Ammo;
using KadokaShipBattler.Characters;

/* { 責務: 反射・変化・範囲消去の弾効果を本番モデルで検証します（ProjectileChecksの一部）。 } */
internal static partial class ProjectileChecks
{
    /* { 処理: 反射が相手を発射元へ向け直し、耐久とタグを保ち、再反射では前回の反射位置へ戻すことを確認します。 } */
    private static void ReflectScenarios()
    {
        // 反射: 相手を発射元へ向け直し、耐久とタグは保ち、自分は消耗しません。
        var reflector = Tagged(1, null, new ReflectTaggedProjectileEffect("arrow"));
        var arrow = new CharacterProjectileModel(-10, 0, 90, 0, 10, 2).AddTag("arrow");
        arrow.Advance(1);
        Check(arrow.X > -1f, "Arrow moved before reflection");
        CharacterProjectileModel.UpdateContact(reflector, arrow, true);
        Check(arrow.Status == ProjectileFlightStatus.Flying && arrow.RemainingHardness == 2 && arrow.ReflectCount == 1 && reflector.RemainingHardness == 1, "Reflect keeps durability and does not consume reflector");
        var before = arrow.X;
        arrow.Advance(0.5f);
        Check(arrow.X < before, "Reflected arrow flies back toward origin");
        // 発射元に届くと着地します。
        for (var i = 0; i < 10 && arrow.Status == ProjectileFlightStatus.Flying; i++) arrow.Advance(1);
        Check(arrow.Status == ProjectileFlightStatus.Landed && arrow.X == -10f, "Reflected arrow lands at origin");
        // 発射直後(発射元と同じ位置)の反射でも距離0で壊れず、次の更新で着地します。
        var atOrigin = new CharacterProjectileModel(2, 3, 50, 3, 10, 2).AddTag("arrow");
        Check(atOrigin.Reflect(atOrigin.OriginX, atOrigin.OriginY) && atOrigin.Advance(0.1f) == ProjectileFlightStatus.Landed && atOrigin.X == 2f && atOrigin.Y == 3f, "Zero-distance reflection lands without error");
        // 再反射(上限2)では、発射元ではなく前回反射された位置へ撃ち返します。
        var ping = new CharacterProjectileModel(-10, 0, 90, 0, 10, 5).AddTag("arrow");
        var wall = Tagged(1, null, new ReflectTaggedProjectileEffect("arrow", 2));
        ping.Advance(1);
        var firstHitX = ping.X;
        CharacterProjectileModel.UpdateContact(wall, ping, true);
        CharacterProjectileModel.UpdateContact(wall, ping, false);
        ping.Advance(0.2f);
        CharacterProjectileModel.UpdateContact(wall, ping, true);
        Check(ping.ReflectCount == 2 && ping.LastLaunchX > -10f, "Second reflection records new launch point");
        var xAfterSecond = ping.X;
        ping.Advance(0.1f);
        Check(ping.X > xAfterSecond && ping.X <= firstHitX, "Second reflection heads back toward previous reflection point, not origin");
    }

    /* { 処理: 反射の上限、タグ不一致、不正な入力が拒否・通常処理になることを確認します。 } */
    private static void ReflectLimitScenarios()
    {
        // 反射上限に達した弾は反射されず、通常処理（耐久-1）になります。
        var again = new CharacterProjectileModel(-10, 0, 90, 0, 10, 3).AddTag("arrow");
        var once = Tagged(1, null, new ReflectTaggedProjectileEffect("arrow", 1));
        CharacterProjectileModel.UpdateContact(once, again, true);
        CharacterProjectileModel.UpdateContact(once, again, false);
        CharacterProjectileModel.UpdateContact(once, again, true);
        Check(again.ReflectCount == 1 && again.RemainingHardness == 2 && once.Status == ProjectileFlightStatus.Destroyed, "Reflection cap falls back to normal clash");

        // タグが違う弾は反射されません。
        var other = Tagged(2, "stone");
        var reflector2 = Tagged(1, null, new ReflectTaggedProjectileEffect("arrow"));
        CharacterProjectileModel.UpdateContact(reflector2, other, true);
        Check(other.ReflectCount == 0 && other.RemainingHardness == 1, "Untagged projectile is not reflected");
        Rejects(() => new ReflectTaggedProjectileEffect(" "), "Blank reflect tag rejected");
        Rejects(() => new ReflectTaggedProjectileEffect("arrow", 0), "Zero reflection cap rejected");
        Check(Tagged(1, null).Reflect(1, 1), "Flying projectile can be reflected");
        var landed = new CharacterProjectileModel(0, 0, 1, 0, 10, 1);
        landed.Advance(1);
        Check(!landed.Reflect(5, 5), "Landed projectile cannot be reflected");
        Rejects(() => Tagged(1, null).Reflect(float.NaN, 0), "Reflect rejects NaN");
    }

    /* { 処理: 変化が相手を撃墜して生成要求を積み、条件外では通常処理になることを確認します。 } */
    private static void TransformScenarios()
    {
        // 変化: 相手を撃墜して生成要求を積み、自分は消耗しません。factoryがnullなら通常処理です。
        var queue = new ProjectileSpawnQueue();
        var morph = Tagged(1, null, new TransformOnClashProjectileEffect("bomb", queue, p => new ProjectileSpawnRequest(p.X, p.Y, 0, 0, 5, 2)));
        var bomb = new CharacterProjectileModel(-5, 0, 99, 0, 10, 3).AddTag("bomb");
        CharacterProjectileModel.UpdateContact(morph, bomb, true);
        var spawned = queue.Drain();
        Check(bomb.Status == ProjectileFlightStatus.Destroyed && morph.RemainingHardness == 1 && spawned.Count == 1 && spawned[0].Hardness == 2 && spawned[0].StartX == -5f && queue.Count == 0, "Transform destroys target and queues one spawn");
        var skip = Tagged(1, null, new TransformOnClashProjectileEffect("bomb", queue, p => null));
        var bomb2 = new CharacterProjectileModel(-5, 0, 99, 0, 10, 1).AddTag("bomb");
        CharacterProjectileModel.UpdateContact(skip, bomb2, true);
        Check(queue.Count == 0 && bomb2.Status == ProjectileFlightStatus.Destroyed && skip.Status == ProjectileFlightStatus.Destroyed, "Null factory falls back to normal clash");
        var plainTarget = Tagged(2, "stone");
        CharacterProjectileModel.UpdateContact(morph, plainTarget, true);
        Check(queue.Count == 0 && plainTarget.RemainingHardness == 1, "Untagged target is not transformed");
        Rejects(() => new TransformOnClashProjectileEffect("", queue, p => null), "Blank transform tag rejected");
        Rejects(() => new ProjectileSpawnRequest(0, 0, 1, 1, 0, 1), "Zero spawn speed rejected");
        Rejects(() => new ProjectileSpawnRequest(0, 0, 1, 1, 1, 0), "Zero spawn hardness rejected");
        Rejects(() => new ProjectileSpawnRequest(float.NaN, 0, 1, 1, 1, 1), "NaN spawn rejected");
        Check(queue.Drain().Count == 0, "Drain on empty queue is empty");
    }

    /* { 処理: 範囲消去が半径内の飛行中の弾だけを消し、保護対象と不正値を扱えることを確認します。 } */
    private static void AreaClearScenarios()
    {
        // 範囲消去: 半径内の飛行中の弾だけを消し、境界を含み、保護対象は消しません。
        var center = Tagged(1, null);
        var near = new CharacterProjectileModel(3, 4, 99, 4, 1, 5);
        var far = new CharacterProjectileModel(6, 8, 99, 8, 1, 5);
        var safe = new CharacterProjectileModel(1, 1, 99, 1, 1, 5).AddTag("safe");
        var all = new List<CharacterProjectileModel> { center, near, far, safe, null };
        Check(ProjectileAreaClear.Clear(0, 0, 5, all, center, "safe") == 1 && near.Status == ProjectileFlightStatus.Destroyed, "Area clear removes only in-range unprotected projectile (boundary inclusive)");
        Check(far.Status == ProjectileFlightStatus.Flying && safe.Status == ProjectileFlightStatus.Flying && center.Status == ProjectileFlightStatus.Flying, "Out of range, protected and excluded projectiles survive");
        Check(ProjectileAreaClear.Clear(0, 0, 5, all, center, "safe") == 0, "Already destroyed projectile is not counted twice");
        Check(ProjectileAreaClear.Clear(0, 0, 0, new[] { Tagged(1, null) }) == 1, "Zero radius clears co-located projectile");
        Rejects(() => ProjectileAreaClear.Clear(0, 0, -1, all), "Negative radius rejected");
        Rejects(() => ProjectileAreaClear.Clear(float.NaN, 0, 1, all), "NaN center rejected");
        Rejects(() => ProjectileAreaClear.Clear(0, 0, 1, null), "Null list rejected");
    }
}
