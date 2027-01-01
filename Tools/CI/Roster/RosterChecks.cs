using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using KadokaShipBattler.Core;
using KadokaShipBattler.Roster;

/* { "責務": "名簿の件数・一意性・予算と、選択・敵編成・変換を検査します。", "引数": ["args[0]: 名簿のパス（省略時は既定の位置）"], "戻り値": ["成功0"] } */
internal static class RosterChecks
{
    private static int Main(string[] args)
    {
        var path = args.Length > 0 ? args[0] : "Assets/KadokaShipBattler/Resources/MonsterRoster.json";
        var roster = JsonSerializer.Deserialize<MonsterRosterData>(File.ReadAllText(path),
            new JsonSerializerOptions { IncludeFields = true })!;
        roster.Validate();
        Check(roster.monsters.Select(m => m.name).Distinct().Count() == 100, "names are unique");
        Check(roster.monsters.All(m => Math.Abs(m.cost - roster.budget) <= 0.5f), "every monster is within budget");
        Check(roster.monsters.Select(m => (m.stats.attackMode, m.stats.attackDamage, m.stats.attackRange)).Distinct().Count() == 100, "attacks are unique");

        var selection = new RosterSelection(roster);
        Check(!selection.CanConfirm, "empty selection cannot confirm");
        for (var no = 1; no <= 5; no++) Check(selection.Toggle("m00" + no), "add");
        Check(!selection.Toggle("m006") && selection.CanConfirm, "sixth is rejected");
        Check(selection.Toggle("m001") && selection.Ids.Count == 4 && selection.Ids[0] == "m002", "toggle removes");
        selection.Clear();
        Check(selection.Ids.Count == 0, "clear");
        Check(!RosterSelection.HasLoader(roster, new[] { "m028" }), "carry-only monster cannot load");
        try { selection.Toggle("none"); Check(false, "unknown id"); } catch (ArgumentException) { }

        var player = new[] { "m001", "m002", "m003", "m004", "m005" };
        for (var seed = 0; seed < 200; seed++)
        {
            var enemy = EnemyTeamPicker.Pick(roster, seed, new HashSet<string>(player));
            Check(enemy.Distinct().Count() == 5 && !enemy.Intersect(player).Any() && RosterSelection.HasLoader(roster, enemy), "enemy team");
            Check(enemy.SequenceEqual(EnemyTeamPicker.Pick(roster, seed, new HashSet<string>(player))), "enemy is reproducible");
        }
        var crew = RosterCrewBuilder.Build(roster, player, EnemyTeamPicker.Pick(roster, 1));
        Check(crew.GetTeam(TeamSide.Player)[0].id == "m001" && crew.GetTeam(TeamSide.Enemy).Length == 5, "crew");
        RosterCrewBuilder.Build(roster, player, player);
        Console.WriteLine("Roster checks passed.");
        return 0;
    }

    /* { "責務": "条件を確かめます。", "引数": ["ok: 条件", "message: 失敗時の説明"], "戻り値": [], "エラー": ["不成立は例外"] } */
    private static void Check(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException("Roster check failed: " + message);
    }
}
