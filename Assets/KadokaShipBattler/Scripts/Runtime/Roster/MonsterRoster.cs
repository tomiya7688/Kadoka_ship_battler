using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "仲間モンスター1体分のデータを持ちます。", "フィールド": ["no: 番号（1から100。画像 Monsters/001 と対応）", "name: 名前", "appearance: 見た目", "ecology: 生態", "reason: 能力設計の理由", "cost: 予算点", "stats: 戦闘データ（id は m001 形式）"] } */
    [Serializable]
    public sealed class MonsterEntry
    {
        public int no;
        public string name;
        public string appearance;
        public string ecology;
        public string reason;
        public float cost;
        public CharacterStats stats;
    }

    /* { "責務": "モンスター名簿を保持し、検証と検索をします。", "フィールド": ["budget: 全個体の予算点", "monsters: 名簿"] } */
    [Serializable]
    public sealed class MonsterRosterData
    {
        public const int MonsterCount = 100;
        public float budget;
        public MonsterEntry[] monsters;

        /* { "責務": "名簿の不正を拒否します。", "処理": "件数、番号とidの一意性、能力値を調べます。", "引数": [], "戻り値": [], "エラー": ["不正な名簿はArgumentException"] } */
        public void Validate()
        {
            if (monsters == null || monsters.Length != MonsterCount)
                throw new ArgumentException("Monster roster must contain 100 monsters.");
            var numbers = new HashSet<int>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var monster in monsters)
            {
                if (monster == null || monster.stats == null || string.IsNullOrWhiteSpace(monster.name))
                    throw new ArgumentException("Invalid monster entry.");
                monster.stats.Validate();
                if (monster.no < 1 || monster.no > MonsterCount || !numbers.Add(monster.no) || !ids.Add(monster.stats.id))
                    throw new ArgumentException("Duplicate or invalid monster: " + monster.stats.id);
            }
        }

        /* { "責務": "idから個体を探します。", "処理": "名簿を順に調べます。", "引数": ["id: 戦闘データのid"], "戻り値": ["一致した個体"], "エラー": ["未知のidはArgumentException"] } */
        public MonsterEntry Find(string id)
        {
            foreach (var monster in monsters)
                if (monster.stats.id == id) return monster;
            throw new ArgumentException("Unknown monster id: " + id);
        }
    }
}
