using System.Text.Json;
using KadokaShipBattler.Ammo;
using KadokaShipBattler.Core;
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
        CheckFleetWiring();
        CheckSightingFilter();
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

    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    /* { 処理: 本番のJSONを読み込みます。引数: nameはData内のファイル名。戻り値: 読み込んだ設定。 } */
    private static T Load<T>(string name) => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, name)), Json)!;

    /* { 処理: 船種データから航路・弾配置が選択され、砲台・侵入口のアンカーの基準が船種を替えても変わらないことを確認します。 } */
    private static void CheckFleetWiring()
    {
        var maps = Load<BattleMapData>("PrototypeNavigation.json");
        var ammo = Load<BattleAmmoDefinition>("PrototypeAmmo.json");
        var fleet = Load<ShipFleetData>("PrototypeShips.json");
        var catalog = fleet.BuildCatalog(maps, ammo);
        Check(catalog.Count == 2, "Production fleet registers every ship type");
        var player = catalog.Get(fleet.ShipIdFor(TeamSide.Player));
        var enemy = catalog.Get(fleet.ShipIdFor(TeamSide.Enemy));
        Check(player.layout.id == ammo.playerLayout && enemy.layout.id == ammo.enemyLayout, "Ship definitions select the same spawn layouts as the ammo setup");
        Check(player.map.id == "standard" && enemy.map.id == "cargo", "Ship definitions select the navigation map types");

        // 航路は船定義の部屋構造から作られ、船種を入れ替えると航路も入れ替わります。
        var navigation = new BattleNavigation(maps, player.map.id, enemy.map.id);
        var swapped = new BattleNavigation(maps, enemy.map.id, player.map.id);
        Check(navigation.Rooms.Count == 7 && Math.Abs(navigation.Rooms[0].Bounds.maxX - -4f) < 0.0001f, "Navigation follows the player ship definition");
        Check(Math.Abs(swapped.Rooms[0].Bounds.maxX - -4.3f) < 0.0001f, "Swapping ship types swaps the navigation geometry");
        fleet.playerShip = "cargo"; fleet.enemyShip = "standard";
        Check(catalog.Get(fleet.ShipIdFor(TeamSide.Player)).layout.id == "cargo", "Swapping ship types swaps the spawn layout");

        // 砲台の位置は既存の配置を保ち、アンカーの意味（直射・曲射・侵入口）は両船で同じ項目です。
        var directWorld = ShipPlacement.ToWorld(TeamSide.Player, player.directCannonAnchor);
        var arcWorld = ShipPlacement.ToWorld(TeamSide.Enemy, enemy.arcCannonAnchor);
        Check(directWorld.x == -2f && directWorld.y == 0f && arcWorld.x == 2f && arcWorld.y == 0f, "Cannon anchors reproduce the existing cannon positions");
        foreach (var ship in new[] { player, enemy })
        {
            var boarding = ShipPlacement.ToWorld(TeamSide.Player, ship.boardingAnchor);
            Check(Array.Exists(ship.map.rooms, room => room.Contains(ship.boardingAnchor)) && boarding.x < -4f, "Boarding anchor stays on the ship side facing its own deck");
        }
        var local = new NavPoint(1.25f, -0.5f);
        var back = ShipPlacement.ToLocal(TeamSide.Enemy, ShipPlacement.ToWorld(TeamSide.Enemy, local));
        Check(back.x == local.x && back.y == local.y, "Local and world conversion round-trips");
        Check(ShipPlacement.ToWorld(TeamSide.Player, local).x == -ShipPlacement.ToWorld(TeamSide.Enemy, local).x, "Both ships mirror the same local anchor");

        // 未定義の配置・船種マップ・陣営は拒否します。
        Rejects(() => { var bad = Load<ShipFleetData>("PrototypeShips.json"); bad.ships[0].layoutId = "missing"; bad.BuildCatalog(maps, ammo); }, "Unknown spawn layout rejected");
        Rejects(() => { var bad = Load<ShipFleetData>("PrototypeShips.json"); bad.ships[0].mapType = "missing"; bad.BuildCatalog(maps, ammo); }, "Unknown map type rejected");
        Rejects(() => { var bad = Load<ShipFleetData>("PrototypeShips.json"); bad.ships = Array.Empty<ShipSpec>(); bad.BuildCatalog(maps, ammo); }, "Empty ship list rejected");
        Rejects(() => { var bad = Load<ShipFleetData>("PrototypeShips.json"); bad.enemyShip = "unregistered"; bad.BuildCatalog(maps, ammo); }, "Unregistered referenced ship id rejected");
        try { fleet.ShipIdFor((TeamSide)99); throw new InvalidOperationException("Expected rejection: unknown side"); }
        catch (ArgumentOutOfRangeException) { Check(true, "Unknown side rejected"); }
        Check(catalog.Get("standard").layout.points.Length > 0, "Own ship knowledge reads the selected definition");
        var own = ShipKnowledge.ForOwn(enemy);
        Check(own.Rooms.Count == 3 && own.Doors.Count == 4 && own.CoreRoomId == "core", "AI gets the own ship rooms, doors and core from its definition");
    }

    /* { 処理: 敵船の内部情報が、見えた位置を根拠にしたフィルタ経由でだけ渡ることを確認します。 } */
    private static void CheckSightingFilter()
    {
        var ship = Make();
        // プレイヤー船のコアの部屋（ローカル(-1.4,1.8)）は、ワールドでは(-5.4,1.8)です。
        var coreWorld = ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(-1.4f, 1.8f));
        var none = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, Array.Empty<NavPoint>());
        Check(none.Rooms.Count == 0 && none.Doors.Count == 0 && none.CoreRoomId == null, "No sightings reveal nothing about the interior");
        var seenCore = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { coreWorld });
        Check(seenCore.Rooms.Count == 1 && seenCore.CoreRoomId == "core" && seenCore.Doors.Count == 0, "A sighting inside the core room reveals only that room");
        var mainWorld = ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(-1.4f, 0f));
        var both = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { coreWorld, mainWorld });
        Check(both.Rooms.Count == 2 && both.Doors.Count == 1 && both.Doors[0].id == "core-hatch", "A door appears only when both its rooms were sighted");
        // 敵船上や橋の上で見た位置は、プレイヤー船の部屋には当たりません。
        var elsewhere = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { new NavPoint(2f, 0f), new NavPoint(0f, 0f), new NavPoint(float.NaN, 0f) });
        Check(elsewhere.Rooms.Count == 0 && elsewhere.CoreRoomId == null, "Sightings outside the ship and non-finite points reveal nothing");
        // 2部屋の共有境界（main/deckのx=0、main/coreのy=1.3）の上の観測は、どちらの部屋も明かしません。
        var wall = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(0f, 0f)), ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(-1.4f, 1.3f)) });
        Check(wall.Rooms.Count == 0 && wall.Doors.Count == 0 && wall.CoreRoomId == null, "A sighting on a shared wall reveals neither adjacent room");
        // 共有境界から丸め誤差程度（1e-5）だけ部屋の内側にずれた観測でも、隣接部屋は既知になりません。
        var nearWall = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(1e-5f, 0f)), ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(-1e-5f, 0f)), ShipPlacement.ToWorld(TeamSide.Player, new NavPoint(-1.4f, 1.3f + 1e-5f)) });
        Check(nearWall.Rooms.Count == 0 && nearWall.Doors.Count == 0 && nearWall.CoreRoomId == null, "A sighting a rounding error inside a shared wall reveals no neighbour");
        var inside = ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, new[] { mainWorld });
        Check(inside.Rooms.Count == 1 && inside.Rooms[0].id == "main" && inside.CoreRoomId == null, "A sighting inside a room reveals only that room");
        Check(!seenCore.IsOwn, "Sighting-based knowledge is enemy knowledge");
        try { ShipPlacement.ToWorld((TeamSide)99, new NavPoint(0, 0)); throw new InvalidOperationException("Expected rejection: invalid side"); }
        catch (ArgumentOutOfRangeException) { Check(true, "Invalid team side rejected by ship placement"); }
        Rejects(() => ShipKnowledge.ForEnemySightings(ship, TeamSide.Player, null!), "Null sightings rejected");
        Rejects(() => ShipKnowledge.ForEnemySightings(null!, TeamSide.Player, Array.Empty<NavPoint>()), "Null definition rejected for sightings");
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
