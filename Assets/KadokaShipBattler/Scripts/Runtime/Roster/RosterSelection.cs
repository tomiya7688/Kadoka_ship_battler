using System;
using System.Collections.Generic;
using KadokaShipBattler.Characters;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "プレイヤーが5体を選ぶ状態を管理します。", "フィールド": ["Ids: 選んだ順のid。先頭がリーダー"], "補足": ["Unityに依存しません"] } */
    public sealed class RosterSelection
    {
        public const int TeamSize = BattleCrewDefinition.TeamSize;
        private readonly MonsterRosterData roster;
        private readonly List<string> ids = new List<string>();

        public IReadOnlyList<string> Ids => ids;
        public bool IsFull => ids.Count == TeamSize;
        public bool CanConfirm => IsFull && HasLoader(roster, ids);

        /* { "責務": "空の選択を作ります。", "処理": "名簿を保持します。", "引数": ["roster: 名簿"], "戻り値": [] } */
        public RosterSelection(MonsterRosterData roster)
        {
            this.roster = roster ?? throw new ArgumentNullException(nameof(roster));
        }

        /* { "責務": "指定のidが選択済みか調べます。", "処理": "一覧を調べます。", "引数": ["id: 個体のid"], "戻り値": ["選択済みならtrue"] } */
        public bool Contains(string id) => ids.Contains(id);

        /* { "責務": "個体の選択を切り替えます。", "処理": "選択済みなら外し、未選択で空きがあれば追加します。", "引数": ["id: 個体のid"], "戻り値": ["状態が変わればtrue"], "エラー": ["未知のidはArgumentException"] } */
        public bool Toggle(string id)
        {
            roster.Find(id);
            if (ids.Remove(id)) return true;
            if (IsFull) return false;
            ids.Add(id);
            return true;
        }

        /* { "責務": "選択を全て外します。", "処理": "一覧を空にします。", "引数": [], "戻り値": [] } */
        public void Clear() => ids.Clear();

        /* { "責務": "一覧をまとめて置き換えます。", "処理": "外してから順に追加します。", "引数": ["next: 新しいid"], "戻り値": [] } */
        public void Replace(IEnumerable<string> next)
        {
            ids.Clear();
            foreach (var id in next) if (!ids.Contains(id)) Toggle(id);
        }

        /* { "責務": "編成が戦闘を進められるか調べます。", "処理": "弾を持って砲へ装填できる個体が1体以上いるか確認します。", "引数": ["roster: 名簿", "team: id一覧"], "戻り値": ["いればtrue"] } */
        public static bool HasLoader(MonsterRosterData roster, IEnumerable<string> team)
        {
            const CharacterCapability needed = CharacterCapability.CarryAmmo | CharacterCapability.OperateCannon;
            foreach (var id in team)
            {
                var stats = roster.Find(id).stats;
                if ((stats.capabilities & needed) == needed && stats.maxCarryCount > 0 && stats.carryCapacity >= 2) return true;
            }
            return false;
        }
    }
}
