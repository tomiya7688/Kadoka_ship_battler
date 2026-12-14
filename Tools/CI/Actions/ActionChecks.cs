using KadokaShipBattler.Core;

/* { 責務: 弾の行動要求（拾う→装填→発射）の判定規則が、人間操作とAIで同一であることをCIで検証します。 } */
internal static class ActionChecks
{
    private static int checks;

    /* { 責務: テスト用の追跡弾。段階と山札への返却回数を記録します。 } */
    private sealed class TestAmmo : ITrackedAmmo
    {
        public float Damage { get; }
        public float Weight { get; }
        public bool CanCarry { get; private set; } = true;
        public int Returns { get; private set; }

        public TestAmmo(float damage = 10f, float weight = 1f)
        {
            Damage = damage;
            Weight = weight;
        }

        public bool TryCarry() { if (!CanCarry) return false; CanCarry = false; return true; }
        public bool TryLoad() => !CanCarry;
        public bool ReturnToDeck() { CanCarry = true; Returns++; return true; }
    }

    /* { 処理: 全シナリオを実行します。 } */
    private static void Main()
    {
        CheckHappyPath();
        CheckFailures();
        CheckSameRulesForHumanAndAi();
        Console.WriteLine($"{checks} action checks passed.");
    }

    /* { 責務: 1つの試験場面（自船・敵船・砲台・船員）をまとめます。 } */
    private sealed class Scene
    {
        public ShipBattleState Own = new(TeamSide.Player, 100f, 50f);
        public ShipBattleState Enemy = new(TeamSide.Enemy, 100f, 50f);
        public CannonState Cannon = new();
        public AmmoActor Crew = new(TeamSide.Player, true, new AmmoCarryState(10f, 1));
    }

    /* { 処理: 拾う→装填→発射が通り、敵船の船体が減ることを確認します。 } */
    private static void CheckHappyPath()
    {
        var s = new Scene();
        var ammo = new TestAmmo(30f);
        Check(Run(AmmoActionRequest.Pickup(s.Crew, ammo)).Succeeded, "Pickup succeeds");
        Check(Run(AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own)).Succeeded, "Load succeeds");
        Check(s.Cannon.LoadedAmmo == ammo && s.Crew.Inventory.Count == 0, "Loaded ammo moves from crew to cannon");
        var fire = Run(AmmoActionRequest.Fire(s.Crew, s.Cannon, s.Own, s.Enemy));
        Check(fire.Succeeded && fire.Launched == ammo, "Fire succeeds and reports the launched ammo");
        // 処理器は弾を取り外すだけで、ダメージと山札返却は着弾側が行います。
        Check(Math.Abs(s.Enemy.CurrentHull - 100f) < 0.001f && ammo.Returns == 0 && s.Cannon.LoadedAmmo == null, "Fire detaches the ammo without damaging or returning it");
        s.Enemy.ApplyHullDamage(fire.Launched.Damage);
        ((ITrackedAmmo)fire.Launched).ReturnToDeck();
        Check(Math.Abs(s.Enemy.CurrentHull - 70f) < 0.001f && ammo.Returns == 1, "Impact side damages the hull and returns ammo to deck");
        var cancel = new Scene();
        var other = new TestAmmo();
        Run(AmmoActionRequest.Pickup(cancel.Crew, other));
        Check(Run(AmmoActionRequest.Cancel(cancel.Crew)).Succeeded && other.Returns == 1 && cancel.Crew.Inventory.Count == 0, "Cancel returns carried ammo to the deck");
    }

    /* { 処理: 能力違反、二重装填、資源不足、戦闘不能、不正な要求が理由付きで拒否されることを確認します。 } */
    private static void CheckFailures()
    {
        var s = new Scene();
        var weak = new AmmoActor(TeamSide.Player, false, new AmmoCarryState(10f, 1));
        Check(Run(AmmoActionRequest.Pickup(weak, new TestAmmo())).Failure == AmmoActionFailure.NotCapable, "Capability violation is rejected");
        Check(Run(AmmoActionRequest.Pickup(s.Crew, null)).Failure == AmmoActionFailure.InvalidRequest, "Null ammo is rejected");
        Check(Run(AmmoActionRequest.Pickup(s.Crew, new TestAmmo(weight: 99f))).Failure == AmmoActionFailure.CannotPickup, "Overweight pickup is rejected");
        Check(Run(AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own)).Failure == AmmoActionFailure.NothingCarried, "Load without ammo is rejected");
        Check(Run(AmmoActionRequest.Cancel(s.Crew)).Failure == AmmoActionFailure.NothingCarried, "Cancel without ammo is rejected");
        Check(Run(AmmoActionRequest.Fire(s.Crew, s.Cannon, s.Own, s.Enemy)).Failure == AmmoActionFailure.NothingLoaded, "Fire an empty cannon is rejected");

        Run(AmmoActionRequest.Pickup(s.Crew, new TestAmmo()));
        Run(AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own));
        var second = new TestAmmo();
        Run(AmmoActionRequest.Pickup(s.Crew, second));
        Check(Run(AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own)).Failure == AmmoActionFailure.CannonOccupied, "Double load is rejected");
        Check(s.Crew.Inventory.CarriedAmmo == second, "Rejected load keeps the carried ammo");

        var wrongSide = new Scene();
        Run(AmmoActionRequest.Pickup(wrongSide.Crew, new TestAmmo()));
        Check(Run(AmmoActionRequest.Load(wrongSide.Crew, wrongSide.Cannon, wrongSide.Enemy)).Failure == AmmoActionFailure.WrongSide, "Loading the enemy cannon is rejected");
        Check(Run(AmmoActionRequest.Fire(wrongSide.Crew, wrongSide.Cannon, wrongSide.Enemy, wrongSide.Own)).Failure == AmmoActionFailure.WrongSide, "Firing for the other side is rejected");

        var friendly = new Scene();
        Run(AmmoActionRequest.Pickup(friendly.Crew, new TestAmmo()));
        Run(AmmoActionRequest.Load(friendly.Crew, friendly.Cannon, friendly.Own));
        var ally = new ShipBattleState(TeamSide.Player, 100f, 50f);
        Check(Run(AmmoActionRequest.Fire(friendly.Crew, friendly.Cannon, friendly.Own, ally)).Failure == AmmoActionFailure.InvalidTarget, "Friendly fire is rejected");
        Check(friendly.Cannon.LoadedAmmo != null, "Rejected fire keeps the loaded ammo");

        // 破壊済みの船からは発射できず、装填した弾は保持されます。
        var wrecked = new Scene();
        Run(AmmoActionRequest.Pickup(wrecked.Crew, new TestAmmo()));
        Run(AmmoActionRequest.Load(wrecked.Crew, wrecked.Cannon, wrecked.Own));
        wrecked.Own.ApplyHullDamage(100f);
        wrecked.Own.TryDamageCore(50f);
        Check(wrecked.Own.IsDestroyed, "Setup: own ship destroyed");
        Check(Run(AmmoActionRequest.Fire(wrecked.Crew, wrecked.Cannon, wrecked.Own, wrecked.Enemy)).Failure == AmmoActionFailure.InvalidTarget, "Firing from a destroyed ship is rejected");
        Check(wrecked.Cannon.LoadedAmmo != null, "Rejected fire from a destroyed ship keeps the ammo");

        var down = new Scene();
        var held = new TestAmmo();
        Run(AmmoActionRequest.Pickup(down.Crew, held));
        down.Crew.Down();
        Check(held.Returns == 1 && down.Crew.Inventory.Count == 0, "Downed crew returns carried ammo");
        Check(Run(AmmoActionRequest.Pickup(down.Crew, new TestAmmo())).Failure == AmmoActionFailure.ActorDown, "Downed crew cannot act");
        down.Crew.Revive();
        Check(Run(AmmoActionRequest.Pickup(down.Crew, new TestAmmo())).Succeeded, "Revived crew can act again");
        Check(Run(default).Failure == AmmoActionFailure.InvalidRequest, "Default request is rejected");
    }

    /* { 処理: 同じ場面に対し、人間操作（UI入力の列）とAI（判断の列）が同じ要求を作り、同じ結果と最終状態になることを確認します。 } */
    private static void CheckSameRulesForHumanAndAi()
    {
        var human = new Scene();
        var ai = new Scene();
        var humanResults = new List<AmmoActionFailure>();
        var aiResults = new List<AmmoActionFailure>();
        // 人間は入力の順に、AIは判断の順に、同じ型の要求を作ります。意図的に失敗する要求（二重装填、空の発射）を混ぜます。
        foreach (var step in new[] { "pickup", "load", "pickup", "load", "fire", "fire", "cancel" })
        {
            humanResults.Add(Run(FromHumanInput(step, human)).Failure);
            aiResults.Add(Run(FromAiDecision(step, ai)).Failure);
        }
        Check(humanResults.SequenceEqual(aiResults), "Human and AI get identical results for the same sequence");
        Check(human.Enemy.CurrentHull == ai.Enemy.CurrentHull && human.Cannon.LoadedAmmo == null && ai.Cannon.LoadedAmmo == null, "Human and AI end in the same state");
        Check(humanResults.Contains(AmmoActionFailure.CannonOccupied) || humanResults.Contains(AmmoActionFailure.NothingLoaded), "The sequence exercised rejected requests");
    }

    /* { 処理: 人間の入力名から要求を作ります。 } */
    private static AmmoActionRequest FromHumanInput(string input, Scene s) => input switch
    {
        "pickup" => AmmoActionRequest.Pickup(s.Crew, new TestAmmo(20f)),
        "load" => AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own),
        "fire" => AmmoActionRequest.Fire(s.Crew, s.Cannon, s.Own, s.Enemy),
        _ => AmmoActionRequest.Cancel(s.Crew)
    };

    /* { 処理: AIの判断名から要求を作ります。人間と同じファクトリだけを使い、独自の判定規則を持ちません。 } */
    private static AmmoActionRequest FromAiDecision(string decision, Scene s) => decision switch
    {
        "pickup" => AmmoActionRequest.Pickup(s.Crew, new TestAmmo(20f)),
        "load" => AmmoActionRequest.Load(s.Crew, s.Cannon, s.Own),
        "fire" => AmmoActionRequest.Fire(s.Crew, s.Cannon, s.Own, s.Enemy),
        _ => AmmoActionRequest.Cancel(s.Crew)
    };

    /* { 処理: 要求を唯一の入口で実行します。 } */
    private static AmmoActionResult Run(AmmoActionRequest request) => AmmoActionProcessor.Execute(request);

    /* { 処理: 条件を集計し、失敗時はCIを終了させます。 } */
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        checks++;
        Console.WriteLine("PASS: " + description);
    }
}
