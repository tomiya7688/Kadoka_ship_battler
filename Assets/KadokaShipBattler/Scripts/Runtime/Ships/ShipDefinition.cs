using System;
using System.Collections.Generic;
using KadokaShipBattler.Ammo;
using KadokaShipBattler.Core;
using KadokaShipBattler.Navigation;

namespace KadokaShipBattler.Ships
{
    /* {
        責務: 船種ごとに変わる部屋構造・弾出現地点・船体HPと、全船種で意味が同じアンカーを1つにまとめる船定義です。
        前提: アンカーの意味（直射砲台・曲射砲台・侵入口）は全船種共通で、船種が変えるのは位置だけです。コア破壊ルール・25枠デッキ・5人編成は船定義に含めません。
        フィールド: id=船種ID、map=部屋とドア、layout=弾出現地点、baseHullHp=基本船体HP、coreRoomId=コアのある部屋、directCannonAnchor/arcCannonAnchor/boardingAnchor=共通の意味を持つ基準位置、presentationId=見た目の参照ID。
    } */
    [Serializable]
    public sealed class ShipDefinition
    {
        public string id;
        public ShipMapData map;
        public AmmoSpawnLayout layout;
        public float baseHullHp;
        public string coreRoomId;
        public NavPoint directCannonAnchor;
        public NavPoint arcCannonAnchor;
        public NavPoint boardingAnchor;
        public string presentationId;

        /* { 処理: 定義の整合性を検証します。引数: なし。戻り値: なし。例外: 不正な定義はArgumentExceptionで拒否します。 } */
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Ship id is required.");
            if (map == null) throw new ArgumentException("Ship map is required.");
            map.Validate();
            if (layout == null || layout.points == null || layout.points.Length == 0 || string.IsNullOrWhiteSpace(layout.id))
                throw new ArgumentException("Ammo spawn layout is required.");
            foreach (var point in layout.points)
                if (point == null || !NavPoint.Finite(point.x) || !NavPoint.Finite(point.y)) throw new ArgumentException("Invalid ammo spawn point.");
            if (!NavPoint.Finite(baseHullHp) || baseHullHp <= 0) throw new ArgumentException("Base hull HP must be positive.");
            if (string.IsNullOrWhiteSpace(coreRoomId) || Array.Find(map.rooms, room => room.id == coreRoomId) == null)
                throw new ArgumentException("Core room must exist in the ship map.");
            if (string.IsNullOrWhiteSpace(presentationId)) throw new ArgumentException("Presentation id is required.");
            // 3つのアンカーは船体上にあり、互いに別の位置でなければ意味が区別できません。
            RequireOnShip(directCannonAnchor);
            RequireOnShip(arcCannonAnchor);
            RequireOnShip(boardingAnchor);
            if (SamePoint(directCannonAnchor, arcCannonAnchor) || SamePoint(directCannonAnchor, boardingAnchor) || SamePoint(arcCannonAnchor, boardingAnchor))
                throw new ArgumentException("Anchors must be distinct.");
        }

        private void RequireOnShip(NavPoint point)
        {
            if (!point.IsFinite) throw new ArgumentException("Anchor must be finite.");
            foreach (var room in map.rooms)
                if (room.Contains(point)) return;
            throw new ArgumentException("Anchor must lie on the ship.");
        }

        private static bool SamePoint(NavPoint a, NavPoint b) => NavPoint.Distance(a, b) < 0.0001f;
    }

    /* { 責務: 船定義を船種IDで登録・取得する台帳です。重複と未登録IDを拒否します。 } */
    public sealed class ShipCatalog
    {
        private readonly Dictionary<string, ShipDefinition> ships = new(StringComparer.Ordinal);

        public int Count => ships.Count;

        /* { 処理: 検証済みの定義を登録します。例外: 不正な定義と重複IDを拒否します。 } */
        public void Register(ShipDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            if (!ships.TryAdd(definition.id, definition)) throw new ArgumentException("Duplicate ship id: " + definition.id);
        }

        /* { 処理: 船種IDから定義を取得します。例外: 未登録IDを拒否します。 } */
        public ShipDefinition Get(string id)
        {
            if (id == null || !ships.TryGetValue(id, out var definition)) throw new ArgumentException("Unknown ship id: " + id);
            return definition;
        }
    }

    /* { 責務: AIに渡す船の既知情報です。自船は全情報、敵船は観測済みの部屋とその間のドアだけを持ちます。 } */
    public sealed class ShipKnowledge
    {
        public string ShipId { get; }
        public IReadOnlyList<RoomData> Rooms { get; }
        public IReadOnlyList<DoorData> Doors { get; }
        // 未観測ならnull。自船は常に値があります。
        public string CoreRoomId { get; }
        public NavPoint DirectCannonAnchor { get; }
        public NavPoint ArcCannonAnchor { get; }
        public NavPoint BoardingAnchor { get; }
        public bool IsOwn { get; }

        private ShipKnowledge(string shipId, IReadOnlyList<RoomData> rooms, IReadOnlyList<DoorData> doors, string coreRoomId, ShipDefinition source, bool isOwn)
        {
            ShipId = shipId;
            Rooms = rooms;
            Doors = doors;
            CoreRoomId = coreRoomId;
            DirectCannonAnchor = source.directCannonAnchor;
            ArcCannonAnchor = source.arcCannonAnchor;
            BoardingAnchor = source.boardingAnchor;
            IsOwn = isOwn;
        }

        /* { 処理: 自船の既知情報（全部屋・全ドア・コア位置）を作ります。 } */
        public static ShipKnowledge ForOwn(ShipDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            definition.Validate();
            return new ShipKnowledge(definition.id, Array.AsReadOnly(definition.map.rooms), Array.AsReadOnly(definition.map.doors), definition.coreRoomId, definition, true);
        }

        /* {
            処理: 敵船の既知情報を作ります。外から見えるアンカー（砲台・侵入口）は常に含め、内部の部屋は観測済みIDだけ、ドアは両端が観測済みのものだけ含めます。
            引数: definitionは敵船定義、observedRoomIdsは観測済みの部屋ID。戻り値: 敵船の既知情報。補足: コアの部屋は観測済みの時だけ明かします。船体HPは含めません。
        } */
        public static ShipKnowledge ForEnemy(ShipDefinition definition, IEnumerable<string> observedRoomIds)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (observedRoomIds == null) throw new ArgumentNullException(nameof(observedRoomIds));
            definition.Validate();
            var observed = new HashSet<string>(observedRoomIds, StringComparer.Ordinal);
            var rooms = new List<RoomData>();
            foreach (var room in definition.map.rooms)
                if (observed.Contains(room.id)) rooms.Add(room);
            var doors = new List<DoorData>();
            foreach (var door in definition.map.doors)
                if (observed.Contains(door.from) && observed.Contains(door.to)) doors.Add(door);
            var core = observed.Contains(definition.coreRoomId) ? definition.coreRoomId : null;
            return new ShipKnowledge(definition.id, rooms.AsReadOnly(), doors.AsReadOnly(), core, definition, false);
        }

        /* {
            責務: 敵船上で実際に見えた位置（ワールド座標）だけを根拠に、敵船の既知情報を作ります。
            処理: 各位置を船のローカル座標へ直し、その位置が内部（境界を除く）にある部屋だけを観測済みとして、ForEnemyのフィルタへ渡します。許容誤差0.001fは、ワールドとローカルの変換の丸め誤差で境界上の点が内部扱いになり、隣の部屋を明かすのを防ぐためです。壁の上の観測は何も明かしません。見えていない部屋・ドア・コアは含まれません。
            引数: definitionは敵船定義、sideはその船の陣営、worldSightingsは船員・コア・弾などを見た位置。戻り値: 敵船の既知情報。
        } */
        public static ShipKnowledge ForEnemySightings(ShipDefinition definition, TeamSide side, IEnumerable<NavPoint> worldSightings)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (worldSightings == null) throw new ArgumentNullException(nameof(worldSightings));
            definition.Validate();
            var observed = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sighting in worldSightings)
            {
                if (!sighting.IsFinite) continue;
                var local = ShipPlacement.ToLocal(side, sighting);
                // 境界上の観測は隣の部屋まで明かしてしまうため、部屋の内部（境界を除く）だけを観測済みにします。
                // 丸め誤差で境界上の点が内部に入らないよう、許容誤差0.001fだけ境界の内側へ寄せて判定します。
                foreach (var room in definition.map.rooms)
                    if (local.x > room.minX + 0.001f && local.x < room.maxX - 0.001f && local.y > room.minY + 0.001f && local.y < room.maxY - 0.001f) observed.Add(room.id);
            }
            return ForEnemy(definition, observed);
        }
    }

    /* { 責務: 船のローカル座標とワールド座標を相互変換します。前提: プレイヤー船は中心x=-4、敵船は中心x=4で左右反転し、BattleNavigationの配置と同じです。 } */
    public static class ShipPlacement
    {
        public const float ShipCenterX = 4f;

        /* { 処理: 船のローカル座標をワールド座標へ変換します。引数: sideはPlayerまたはEnemy、localは船ローカルの位置。戻り値: ワールド位置。例外: 他の陣営値はArgumentOutOfRangeExceptionです。 } */
        public static NavPoint ToWorld(TeamSide side, NavPoint local)
        {
            RequireSide(side);
            return new NavPoint(side == TeamSide.Player ? -ShipCenterX + local.x : ShipCenterX - local.x, local.y);
        }

        /* { 処理: ワールド座標を船のローカル座標へ変換します。引数: sideはPlayerまたはEnemy、worldはワールド位置。戻り値: 船ローカルの位置。例外: 他の陣営値はArgumentOutOfRangeExceptionです。 } */
        public static NavPoint ToLocal(TeamSide side, NavPoint world)
        {
            RequireSide(side);
            return new NavPoint(side == TeamSide.Player ? world.x + ShipCenterX : ShipCenterX - world.x, world.y);
        }

        /* { 処理: 陣営値がPlayerまたはEnemyであることを検査します。引数: sideは検査する陣営。戻り値: なし。例外: 他の値はArgumentOutOfRangeExceptionです。 } */
        private static void RequireSide(TeamSide side)
        {
            if (side != TeamSide.Player && side != TeamSide.Enemy) throw new ArgumentOutOfRangeException(nameof(side));
        }
    }

    /* {
        責務: 船種の組み立て用データ（JSON）です。部屋構造は船種マップID、弾配置は配置ID、それ以外は船定義の値を持ちます。
        フィールド: id=船種ID、mapType=部屋構造の種類ID、layoutId=弾出現地点の配置ID、baseHullHp=基本船体HP、coreRoomId=コアの部屋、各アンカー=共通の意味を持つ基準位置、presentationId=見た目ID。
    } */
    [Serializable]
    public sealed class ShipSpec
    {
        public string id;
        public string mapType;
        public string layoutId;
        public float baseHullHp;
        public string coreRoomId;
        public NavPoint directCannonAnchor;
        public NavPoint arcCannonAnchor;
        public NavPoint boardingAnchor;
        public string presentationId;
    }

    /* {
        責務: 船種の一覧と、各陣営が使う船種IDを持つ設定データです。航路（部屋・ドア）と弾配置の選択はここから行います。
        フィールド: ships=船種の一覧、playerShip=プレイヤー船の船種ID、enemyShip=敵船の船種ID。
    } */
    [Serializable]
    public sealed class ShipFleetData
    {
        public ShipSpec[] ships;
        public string playerShip;
        public string enemyShip;

        /* {
            処理: 航路マップと弾配置の定義から、検証済みの船種台帳を作ります。
            引数: mapsは船種ごとの部屋構造、ammoは弾出現地点の配置を含む弾設定。戻り値: 船種台帳。
            例外: 未定義の船種マップ・配置、不正な定義はArgumentExceptionで拒否します。
        } */
        public ShipCatalog BuildCatalog(BattleMapData maps, BattleAmmoDefinition ammo)
        {
            if (maps == null) throw new ArgumentNullException(nameof(maps));
            if (ammo == null || ammo.layouts == null) throw new ArgumentException("Ammo layouts are required.");
            if (ships == null || ships.Length == 0) throw new ArgumentException("Ship specs are required.");
            var catalog = new ShipCatalog();
            for (var index = 0; index < ships.Length; index++)
            {
                var spec = ships[index];
                if (spec == null) throw new ArgumentException($"ships[{index}]: Null ship spec.");
                try
                {
                    var layout = Array.Find(ammo.layouts, candidate => candidate != null && candidate.id == spec.layoutId)
                        ?? throw new ArgumentException("Unknown spawn layout: " + spec.layoutId);
                    // 空ID・重複ID・非有限アンカーはRegister内の検証が拒否し、ここで設定箇所を付けて再送出します。
                    catalog.Register(new ShipDefinition
                    {
                        id = spec.id,
                        map = maps.GetType(spec.mapType),
                        layout = layout,
                        baseHullHp = spec.baseHullHp,
                        coreRoomId = spec.coreRoomId,
                        directCannonAnchor = spec.directCannonAnchor,
                        arcCannonAnchor = spec.arcCannonAnchor,
                        boardingAnchor = spec.boardingAnchor,
                        presentationId = spec.presentationId
                    });
                }
                catch (ArgumentException ex)
                {
                    throw new ArgumentException($"ships[{index}] (id='{spec.id}'): {ex.Message}", ex);
                }
            }
            // 両陣営が参照する船種IDは登録済みでなければなりません。
            RequireRegistered(catalog, playerShip, nameof(playerShip));
            RequireRegistered(catalog, enemyShip, nameof(enemyShip));
            return catalog;
        }

        /* {
            責務: 陣営が参照する船種IDが台帳に登録済みであることを検査します。
            処理: IDが空、または未登録なら、設定項目名つきで拒否します。
            引数: catalogは構築済みの台帳、shipIdは参照されたID、fieldは設定項目名。戻り値: なし。例外: 違反はArgumentExceptionです。
        } */
        private static void RequireRegistered(ShipCatalog catalog, string shipId, string field)
        {
            if (string.IsNullOrWhiteSpace(shipId)) throw new ArgumentException(field + ": ship id is required.");
            try { catalog.Get(shipId); }
            catch (ArgumentException) { throw new ArgumentException(field + ": unregistered ship id '" + shipId + "'."); }
        }

        /* { 処理: 陣営が使う船種IDを返します。引数: sideはPlayerまたはEnemy。戻り値: 船種ID。例外: 他の値はArgumentOutOfRangeExceptionです。 } */
        public string ShipIdFor(TeamSide side)
        {
            if (side != TeamSide.Player && side != TeamSide.Enemy) throw new ArgumentOutOfRangeException(nameof(side));
            return side == TeamSide.Player ? playerShip : enemyShip;
        }
    }
}
