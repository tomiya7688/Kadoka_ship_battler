using System;
using System.Collections.Generic;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "敵の5体を選びます。", "補足": ["同じ乱数の種なら同じ結果です。全個体の予算が同じため強さは偏りません"] } */
    public static class EnemyTeamPicker
    {
        /* { "責務": "名簿から敵5体を重複なく選びます。", "処理": "除外idを除いて並べ替え、装填役が居る5体になるまで引き直します。", "引数": ["roster: 名簿", "seed: 乱数の種", "excluded: 出さないid（省略可）"], "戻り値": ["5体のid。先頭がリーダー"], "エラー": ["候補が足りない場合はInvalidOperationException"] } */
        public static string[] Pick(MonsterRosterData roster, int seed, ICollection<string> excluded = null)
        {
            if (roster == null) throw new ArgumentNullException(nameof(roster));
            var pool = new List<string>();
            foreach (var monster in roster.monsters)
                if (excluded == null || !excluded.Contains(monster.stats.id)) pool.Add(monster.stats.id);
            if (pool.Count < RosterSelection.TeamSize) throw new InvalidOperationException("Not enough monsters for the enemy team.");
            var random = new Random(seed);
            for (var attempt = 0; attempt < 100; attempt++)
            {
                var team = new string[RosterSelection.TeamSize];
                for (var slot = 0; slot < team.Length; slot++)
                {
                    var index = random.Next(slot, pool.Count);
                    (pool[slot], pool[index]) = (pool[index], pool[slot]);
                    team[slot] = pool[slot];
                }
                if (RosterSelection.HasLoader(roster, team)) return team;
            }
            throw new InvalidOperationException("No valid enemy team.");
        }
    }
}
