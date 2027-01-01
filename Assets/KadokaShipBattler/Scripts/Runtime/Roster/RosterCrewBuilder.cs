using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "選んだ編成を戦闘が読む定義へ変換します。" } */
    public static class RosterCrewBuilder
    {
        /* { "責務": "両陣営の編成定義を作ります。", "処理": "使う個体だけを重複なく集め、枠順を設定して検証します。", "引数": ["roster: 名簿", "player: 自軍5体のid", "enemy: 敵5体のid"], "戻り値": ["検証済みのBattleCrewDefinition"], "エラー": ["未知のidや5体でない場合はArgumentException"] } */
        public static BattleCrewDefinition Build(MonsterRosterData roster, IReadOnlyList<string> player, IReadOnlyList<string> enemy)
        {
            var characters = new List<CharacterStats>();
            var seen = new HashSet<string>();
            foreach (var team in new[] { player, enemy })
                foreach (var id in team)
                    if (seen.Add(id)) characters.Add(roster.Find(id).stats);
            var result = new BattleCrewDefinition
            {
                characters = characters.ToArray(),
                player = new CrewFormation { slots = ToArray(player) },
                enemy = new CrewFormation { slots = ToArray(enemy) }
            };
            result.Validate();
            return result;
        }

        /* { "責務": "一覧を配列へ写します。", "処理": "順に複写します。", "引数": ["source: id一覧"], "戻り値": ["配列"] } */
        private static string[] ToArray(IReadOnlyList<string> source)
        {
            var result = new string[source.Count];
            for (var index = 0; index < result.Length; index++) result[index] = source[index];
            return result;
        }
    }
}
