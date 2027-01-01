using System;
using KadokaShipBattler.Characters;
using UnityEngine;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "5体を選ぶIMGUI画面を描きます。", "処理": "OnGUIからDrawを呼びます。画面遷移は持ちません。", "フィールド": ["Selection: 選択状態", "Roster: 名簿"], "副作用": ["画像をResourcesから読み込みます"] } */
    public sealed class RosterSelectScreen
    {
        private const float Cell = 84f;
        private const float DetailWidth = 300f;
        private readonly Texture2D[] textures = new Texture2D[MonsterRosterData.MonsterCount + 1];
        private Vector2 scroll;
        private MonsterEntry focused;
        private int seed;

        public MonsterRosterData Roster { get; }
        public RosterSelection Selection { get; }

        /* { "責務": "画面を初期化します。", "処理": "名簿を読み込み（指定があれば使い）、空の選択を作ります。", "引数": ["roster: 名簿。nullならResourcesから読む", "seed: 敵とおまかせの乱数の種"], "戻り値": [] } */
        public RosterSelectScreen(MonsterRosterData roster = null, int seed = 0)
        {
            Roster = roster ?? RosterLoader.Load();
            Selection = new RosterSelection(Roster);
            focused = Roster.monsters[0];
            this.seed = seed != 0 ? seed : Environment.TickCount;
        }

        /* { "責務": "選んだ自軍と自動選択の敵から戦闘定義を作ります。", "処理": "自軍と重ならない敵を選んで変換します。", "引数": [], "戻り値": ["BattleCrewDefinition"], "エラー": ["5体未満など確定できない場合はInvalidOperationException"] } */
        public BattleCrewDefinition BuildCrew()
        {
            if (!Selection.CanConfirm) throw new InvalidOperationException("Select five monsters first.");
            var enemy = EnemyTeamPicker.Pick(Roster, ++seed, new System.Collections.Generic.HashSet<string>(Selection.Ids));
            return RosterCrewBuilder.Build(Roster, Selection.Ids, enemy);
        }

        /* { "責務": "画面全体を描きます。", "処理": "一覧、詳細、選択枠、操作ボタンを描きます。", "引数": ["area: 描画範囲"], "戻り値": ["出撃が押されたフレームだけtrue"] } */
        public bool Draw(Rect area)
        {
            GUI.Box(area, "仲間を5体選んでください（最初の1体がリーダー）");
            var listRect = new Rect(area.x + 10, area.y + 30, area.width - DetailWidth - 30, area.height - 100);
            DrawList(listRect);
            DrawDetail(new Rect(listRect.xMax + 10, listRect.y, DetailWidth, listRect.height));
            return DrawFooter(new Rect(area.x + 10, listRect.yMax + 10, area.width - 20, 50));
        }

        /* { "責務": "100体の一覧を描きます。", "処理": "幅に合わせた列数で並べ、クリックで選択を切り替えます。", "引数": ["rect: 範囲"], "戻り値": [] } */
        private void DrawList(Rect rect)
        {
            var columns = Mathf.Max(1, (int)((rect.width - 20) / Cell));
            var rows = (Roster.monsters.Length + columns - 1) / columns;
            scroll = GUI.BeginScrollView(rect, scroll, new Rect(0, 0, columns * Cell, rows * Cell));
            for (var index = 0; index < Roster.monsters.Length; index++)
            {
                var monster = Roster.monsters[index];
                var cell = new Rect(index % columns * Cell, index / columns * Cell, Cell - 4, Cell - 4);
                var chosen = Selection.Contains(monster.stats.id);
                var previous = GUI.color;
                if (chosen) GUI.color = Color.yellow;
                if (GUI.Button(cell, ""))
                {
                    focused = monster;
                    Selection.Toggle(monster.stats.id);
                }
                GUI.color = previous;
                DrawPortrait(new Rect(cell.x + 16, cell.y + 4, 48, 48), monster);
                GUI.Label(new Rect(cell.x + 2, cell.y + 52, cell.width, 28), monster.no + " " + monster.name);
            }
            GUI.EndScrollView();
        }

        /* { "責務": "画像を描きます。", "処理": "読み込みを1回だけ行い、無ければ番号を出します。", "引数": ["rect: 範囲", "monster: 個体"], "戻り値": [] } */
        private void DrawPortrait(Rect rect, MonsterEntry monster)
        {
            if (textures[monster.no] == null) textures[monster.no] = RosterLoader.LoadTexture(monster.no);
            if (textures[monster.no] != null) GUI.DrawTexture(rect, textures[monster.no]);
            else GUI.Label(rect, monster.no.ToString());
        }

        /* { "責務": "最後に押した個体の能力と生態を描きます。", "処理": "戦闘データを文章にして表示します。", "引数": ["rect: 範囲"], "戻り値": [] } */
        private void DrawDetail(Rect rect)
        {
            GUI.Box(rect, focused.no + " " + focused.name);
            var s = focused.stats;
            var attack = s.attackMode == NormalAttackMode.Ranged ? "射撃" : "打撃";
            var traits = (s.canFly ? "飛行 " : "") + (s.canPhase ? "すり抜け " : "");
            DrawPortrait(new Rect(rect.x + (rect.width - 96) / 2, rect.y + 25, 96, 96), focused);
            var text = $"{focused.appearance}\n\n体力 {s.maxHp:0}　速さ {s.moveSpeed:0.0}\n" +
                $"運搬 {s.maxCarryCount}個 / 重さ {s.carryCapacity:0}\n{attack} 威力 {s.attackDamage:0}　射程 {s.attackRange:0.##}\n" +
                $"硬さ {s.projectileHardness}　復帰 {s.respawnSeconds:0}秒　{traits}\n\n{focused.ecology}";
            GUI.Label(new Rect(rect.x + 10, rect.y + 130, rect.width - 20, rect.height - 140), text);
        }

        /* { "責務": "選択枠と操作ボタンを描きます。", "処理": "枠を押すと外し、おまかせ・解除・出撃を受け付けます。", "引数": ["rect: 範囲"], "戻り値": ["出撃が押されたらtrue"] } */
        private bool DrawFooter(Rect rect)
        {
            var width = (rect.width - 330) / RosterSelection.TeamSize;
            for (var slot = 0; slot < RosterSelection.TeamSize; slot++)
            {
                var id = slot < Selection.Ids.Count ? Selection.Ids[slot] : null;
                var label = id == null ? (slot == 0 ? "リーダー" : "空き") : Roster.Find(id).name;
                if (GUI.Button(new Rect(rect.x + slot * width, rect.y, width - 4, 40), label) && id != null) Selection.Toggle(id);
            }
            var x = rect.xMax - 320;
            if (GUI.Button(new Rect(x, rect.y, 100, 40), "おまかせ")) Selection.Replace(EnemyTeamPicker.Pick(Roster, ++seed));
            if (GUI.Button(new Rect(x + 105, rect.y, 100, 40), "全て外す")) Selection.Clear();
            var enabled = GUI.enabled;
            GUI.enabled = enabled && Selection.CanConfirm;
            var pressed = GUI.Button(new Rect(x + 210, rect.y, 110, 40), "出撃");
            GUI.enabled = enabled;
            return pressed;
        }
    }
}
