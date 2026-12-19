using KadokaShipBattler.Ammo;
using KadokaShipBattler.Characters;

/* { 責務: 弾のライフサイクル効果（発射・更新・着地・撃墜）を本番モデルで検証します（ProjectileChecksの一部）。 } */
internal static partial class ProjectileChecks
{
    /* { 責務: 受け取った通知を順に記録する検証用の効果です。名前付きにして、同じ記録を複数の弾で共有できるようにします。 } */
    private sealed class LifecycleLog : IProjectileLifecycleEffect
    {
        public readonly List<string> Events = new();
        public Action<CharacterProjectileModel> OnTickAction;
        public void OnLaunch(CharacterProjectileModel self) => Events.Add("launch");
        public void OnTick(CharacterProjectileModel self, float deltaTime)
        {
            Events.Add("tick");
            OnTickAction?.Invoke(self);
        }
        public void OnLanded(CharacterProjectileModel self) => Events.Add("landed");
        public void OnDestroyed(CharacterProjectileModel self) => Events.Add("destroyed");
        public void OnHitCrew(CharacterProjectileModel self) => Events.Add("hitcrew");
    }

    /* { 処理: ライフサイクル効果の全シナリオ（取り付け・撃墜・チェーン・着弾時の召喚・時間切れ）を実行します。 } */
    private static void LifecycleScenarios()
    {
        LifecycleFlightScenarios();
        LifecycleDestroyScenarios();
        LifecycleChainScenarios();
        CrewHitScenarios();
        SummonOnLandScenarios();
        ExpireScenarios();
    }

    /* { 処理: 取り付けの成功と拒否、着地までの通知の順序、着地後は通知しないことを確認します。 } */
    private static void LifecycleFlightScenarios()
    {
        var log = new LifecycleLog();
        var shot = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        shot.AttachLifecycle(log);
        Check(string.Join(",", log.Events) == "launch", "Attach notifies launch once");
        shot.Advance(0.5f);
        shot.Advance(0.4f);
        Check(string.Join(",", log.Events) == "launch,tick,tick", "Each flying update notifies a tick");
        shot.Advance(0.5f);
        Check(shot.Status == ProjectileFlightStatus.Landed && string.Join(",", log.Events) == "launch,tick,tick,landed", "Landing notifies once and not a tick");
        shot.Advance(0.5f);
        shot.Destroy();
        Check(string.Join(",", log.Events) == "launch,tick,tick,landed", "Nothing is notified after landing");

        Rejects(() => new CharacterProjectileModel(0, 0, 1, 0, 1, 1).AttachLifecycle(null), "Null lifecycle rejected");
        var twice = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        twice.AttachLifecycle(new LifecycleLog());
        Check(Throws<InvalidOperationException>(() => twice.AttachLifecycle(new LifecycleLog())), "Second lifecycle rejected");
        var started = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        started.Advance(0.1f);
        Check(Throws<InvalidOperationException>(() => started.AttachLifecycle(new LifecycleLog())), "Attach after flight start rejected");
        var gone = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        gone.Destroy();
        Check(Throws<InvalidOperationException>(() => gone.AttachLifecycle(new LifecycleLog())), "Attach to destroyed shot rejected");
    }

    /* { 処理: 船員への命中の通知が、飛行中の弾にだけ1回ずつ届き、弾の状態を変えないことを確認します。 } */
    private static void CrewHitScenarios()
    {
        var log = new LifecycleLog();
        var shot = new CharacterProjectileModel(0, 0, 10, 0, 10, 2);
        shot.AttachLifecycle(log);
        shot.NotifyHitCrew();
        Check(string.Join(",", log.Events) == "launch,hitcrew" && shot.Status == ProjectileFlightStatus.Flying && shot.RemainingHardness == 2,
            "Crew hit notifies once and keeps the shot flying with its hardness");
        shot.Destroy();
        var before = log.Events.Count;
        shot.NotifyHitCrew();
        Check(log.Events.Count == before, "Crew hit after destruction is not notified");

        var stop = new LifecycleLog();
        var chain = new ProjectileLifecycleChain().Add(new ExpireAfterSecondsProjectileEffect(0.1f)).Add(stop);
        var expiring = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        expiring.AttachLifecycle(chain);
        expiring.NotifyHitCrew();
        Check(stop.Events.Contains("hitcrew"), "Crew hit reaches later effects while the shot is flying");
    }

    /* { 処理: 衝突耐久が尽きた撃墜と、効果自身による撃墜が、どちらも1回だけ通知されることを確認します。 } */
    private static void LifecycleDestroyScenarios()
    {
        var log = new LifecycleLog();
        var fragile = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        fragile.AttachLifecycle(log);
        CharacterProjectileModel.UpdateContact(fragile, Shot(1), true);
        fragile.Advance(0.5f);
        Check(fragile.Status == ProjectileFlightStatus.Destroyed && string.Join(",", log.Events) == "launch,destroyed", "Clash destruction notifies once and stops ticks");
        fragile.Destroy();
        Check(log.Events.Count == 2, "Repeated destroy does not notify again");

        // 更新の通知の中で撃墜しても、撃墜は1回だけ通知され、Advanceは撃墜後の状態を返します。
        var selfDestruct = new LifecycleLog { OnTickAction = self => self.Destroy() };
        var timed = new CharacterProjectileModel(0, 0, 10, 0, 10, 3);
        timed.AttachLifecycle(selfDestruct);
        Check(timed.Advance(0.2f) == ProjectileFlightStatus.Destroyed && string.Join(",", selfDestruct.Events) == "launch,tick,destroyed", "Destroy inside a tick is notified once");

        // 同じ効果オブジェクトを2つの弾で共有でき、通知は弾ごとに届きます。
        var shared = new LifecycleLog();
        var first = new CharacterProjectileModel(0, 0, 10, 0, 10, 1);
        var second = new CharacterProjectileModel(0, 5, 10, 5, 10, 1);
        first.AttachLifecycle(shared);
        second.AttachLifecycle(shared);
        first.Advance(0.1f);
        Check(string.Join(",", shared.Events) == "launch,launch,tick", "One effect object serves several projectiles");
    }

    /* { 処理: チェーンが登録順にすべての効果へ通知し、nullの登録を拒否することを確認します。 } */
    private static void LifecycleChainScenarios()
    {
        var order = new List<string>();
        var chain = new ProjectileLifecycleChain().Add(new OrderedLifecycle("a", order)).Add(new OrderedLifecycle("b", order));
        var shot = new CharacterProjectileModel(0, 0, 1, 0, 10, 1);
        shot.AttachLifecycle(chain);
        shot.Advance(1f);
        Check(chain.Count == 2 && string.Join(",", order) == "a:launch,b:launch,a:landed,b:landed", "Chain notifies every effect in registration order");
        Rejects(() => new ProjectileLifecycleChain().Add(null), "Null effect rejected by chain");
    }

    /* { 責務: 自分の名前を付けて通知を共有の記録へ書き込む、チェーンの順序検証用の効果です。 } */
    private sealed class OrderedLifecycle : IProjectileLifecycleEffect
    {
        private readonly string name;
        private readonly List<string> order;
        public OrderedLifecycle(string name, List<string> order) { this.name = name; this.order = order; }
        public void OnLaunch(CharacterProjectileModel self) => order.Add(name + ":launch");
        public void OnTick(CharacterProjectileModel self, float deltaTime) => order.Add(name + ":tick");
        public void OnLanded(CharacterProjectileModel self) => order.Add(name + ":landed");
        public void OnDestroyed(CharacterProjectileModel self) => order.Add(name + ":destroyed");
        public void OnHitCrew(CharacterProjectileModel self) { }
    }

    private static bool Throws<TException>(Action action) where TException : Exception
    {
        try { action(); }
        catch (TException) { checks++; return true; }
        return false;
    }
}
