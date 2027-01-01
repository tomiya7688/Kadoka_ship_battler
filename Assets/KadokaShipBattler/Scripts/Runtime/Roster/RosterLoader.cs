using System;
using UnityEngine;

namespace KadokaShipBattler.Roster
{
    /* { "責務": "Resourcesから名簿と画像を読みます。" } */
    public static class RosterLoader
    {
        /* { "責務": "名簿を読み込みます。", "処理": "Resources/MonsterRoster を解析して検証します。", "引数": [], "戻り値": ["検証済みの名簿"], "エラー": ["無い、または不正な場合は例外"] } */
        public static MonsterRosterData Load()
        {
            var asset = Resources.Load<TextAsset>("MonsterRoster");
            if (asset == null) throw new InvalidOperationException("Resources/MonsterRoster.json is missing.");
            var roster = JsonUtility.FromJson<MonsterRosterData>(asset.text);
            if (roster == null) throw new InvalidOperationException("Invalid monster roster JSON.");
            roster.Validate();
            return roster;
        }

        /* { "責務": "個体の画像を読みます。", "処理": "Resources/Monsters/001 形式の名前で読みます。", "引数": ["no: 番号"], "戻り値": ["画像。無ければnull"] } */
        public static Texture2D LoadTexture(int no) => Resources.Load<Texture2D>("Monsters/" + no.ToString("D3"));
    }
}
