using KadokaShipBattler.Ammo;
using KadokaShipBattler.Navigation;
using KadokaShipBattler.Ships;

/* { 責務: 船定義の検証、台帳、敵船の既知情報の漏えい防止をCIで検証します。 } */
internal static class ShipChecks
{
    private static int checks;

    /* { 処理: 船定義のシナリオを順に実行します。 } */
    private static void Main()
    {
        CheckValidation();
        CheckCatalog();
        CheckKnowledge();
        CheckSwitching();
        Console.WriteLine($"{checks} ship checks passed.");
    }

    /* { 処理: 標準型の定義を作ります。引数: idは船種ID、shiftはアンカーのずらし量。戻り値: 定義。 } */
    private static ShipDefinition Make(string id = "standard", float hp = 100f)
    {
        var map = new ShipMapData
        {
            id = id,
            rooms = new[]
            {
                new RoomData { id = "main", minX = -2.8f, maxX = 0, minY = -2.3f, maxY = 1.3f },
                new RoomData { id = "deck", minX = 0, maxX = 3, minY = -2.3f, maxY = 2.3f },
                new RoomData { id = "core", minX = -2.8f, maxX = 0, minY = 1.3f, maxY = 2.3f }
            },
            doors = new[]
            {
                new DoorData { id = "main-door", from = "main", to = "deck", point = new NavPoint(0, 0), width = 0.8f, isOpen = true },
                new DoorData { id = "core-hatch", from = "main", to = "core", point = new NavPoint(-1.5f, 1.3f), width = 0.8f, isOpen = true }
            }
        };
        return new ShipDefinition
        {
            id = id,
            map = map,
            layout = new AmmoSpawnLayout { id = id + "-layout", points = new[] { new AmmoSpawnPoint { x = 0.5f, y = 0.5f } } },
            baseHullHp = hp,
            coreRoomId = "core",
            directCannonAnchor = new NavPoint(2.5f, 1.8f),
            arcCannonAnchor = new NavPoint(2.5f, -1.8f),
            boardingAnchor = new NavPoint(-2.5f, -1.5f),
            presentationId = id + "-art"
        };
    }

    /* { 処理: 不正な定義が拒否され、正しい定義が通ることを確認します。 } */
    private static void CheckValidation()
    {
        Make().Validate();
        Check(true, "Valid ship definition accepted");
        Rejects(() => { var s = Make(); s.id = " "; s.Validate(); }, "Blank id rejected");
        Rejects(() => Make(hp: 0).Validate(), "Zero hull HP rejected");
        Rejects(() => Make(hp: float.NaN).Validate(), "NaN hull HP rejected");
        Rejects(() => { var s = Make(); s.coreRoomId = "missing"; s.Validate(); }, "Unknown core room rejected");
        Rejects(() => { var s = Make(); s.directCannonAnchor = new NavPoint(99, 99); s.Validate(); }, "Anchor off the ship rejected");
        Rejects(() => { var s = Make(); s.arcCannonAnchor = s.directCannonAnchor; s.Validate(); }, "Overlapping anchors rejected");
        Rejects(() => { var s = Make(); s.boardingAnchor = new NavPoint(float.PositiveInfinity, 0); s.Validate(); }, "Non-finite anchor rejected");
        Rejects(() => { var s = Make(); s.layout.points = new AmmoSpawnPoint[0]; s.Validate(); }, "Empty spawn layout rejected");
        Rejects(() => { var s = Make(); s.map = null; s.Validate(); }, "Missing map rejected");
        Rejects(() => { var s = Make(); s.presentationId = null; s.Validate(); }, "Missing presentation rejected");
    }

    /* { 処理: 台帳の登録・取得・重複拒否を確認します。 } */
    private static void CheckCatalog()
    {
        var catalog = new ShipCatalog();
        catalog.Register(Make("standard"));
        catalog.Register(Make("heavy", 250f));
        Check(catalog.Count == 2, "Two ships registered");
        Check(catalog.Get("heavy").baseHullHp == 250f, "Ship fetched by id");
        Rejects(() => catalog.Register(Make("standard")), "Duplicate ship id rejected");
        Rejects(() => catalog.Get("nope"), "Unknown ship id rejected");
        Rejects(() => catalog.Register(Make(hp: -1)), "Invalid definition not registered");
        Check(catalog.Count == 2, "Rejected definitions are not stored");
    }

    /* { 処理: 自船は全情報、敵船は観測済み情報だけになることを確認します。 } */
    private static void CheckKnowledge()
    {
        var ship = Make();
        var own = ShipKnowledge.ForOwn(ship);
        Check(own.IsOwn && own.Rooms.Count == 3 && own.Doors.Count == 2 && own.CoreRoomId == "core", "Own ship knowledge is complete");
        var none = ShipKnowledge.ForEnemy(ship, Array.Empty<string>());
        Check(none.Rooms.Count == 0 && none.Doors.Count == 0 && none.CoreRoomId == null, "Unobserved enemy interior is hidden");
        Check(none.BoardingAnchor.x == ship.boardingAnchor.x && none.DirectCannonAnchor.x == ship.directCannonAnchor.x, "Exterior anchors stay known");
        var one = ShipKnowledge.ForEnemy(ship, new[] { "main" });
        Check(one.Rooms.Count == 1 && one.Doors.Count == 0 && one.CoreRoomId == null, "Door needs both ends observed");
        var two = ShipKnowledge.ForEnemy(ship, new[] { "main", "core", "ghost" });
        Check(two.Rooms.Count == 2 && two.Doors.Count == 1 && two.CoreRoomId == "core", "Observed core is revealed with its hatch");
        Check(!two.IsOwn, "Enemy knowledge is not own");
        Rejects(() => ShipKnowledge.ForEnemy(ship, null), "Null observation list rejected");
        Rejects(() => ShipKnowledge.ForOwn(null), "Null own definition rejected");
    }

    /* { 処理: 船種を替えても共通アンカーの意味が保たれ、船種固有の値だけが変わることを確認します。 } */
    private static void CheckSwitching()
    {
        var a = ShipKnowledge.ForOwn(Make("standard", 100));
        var heavy = Make("heavy", 250);
        heavy.directCannonAnchor = new NavPoint(2.0f, 2.0f);
        var b = ShipKnowledge.ForOwn(heavy);
        Check(a.ShipId != b.ShipId && b.DirectCannonAnchor.x == 2.0f, "Switching ship changes the anchor position");
        Check(b.ArcCannonAnchor.y == -1.8f, "Unchanged arc anchor keeps its role");
        // 直射は直射のアンカー、曲射は曲射のアンカーという対応は型の項目名で固定されます。
        Check(b.DirectCannonAnchor.y > 0 && b.ArcCannonAnchor.y < 0, "Cannon roles keep distinct anchors per ship");
    }

    /* { 処理: 操作がArgumentExceptionで拒否されることを確認します。 } */
    private static void Rejects(Action operation, string description)
    {
        try { operation(); }
        catch (ArgumentException) { Check(true, description); return; }
        throw new InvalidOperationException("Expected rejection: " + description);
    }

    /* { 処理: 条件を集計し、失敗時はCIを終了させます。 } */
    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        checks++;
        Console.WriteLine("PASS: " + description);
    }
}
