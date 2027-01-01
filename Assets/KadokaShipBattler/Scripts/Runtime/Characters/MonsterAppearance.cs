using KadokaShipBattler.Core;

namespace KadokaShipBattler.Characters
{
    /* { "責務": "船員の定義IDから、絵に使うモンスター番号を決めます。" } */
    public static class MonsterAppearance
    {
        /* { "責務": "番号を返します。", "処理": ["名簿のID（m001形式）は数字を読む", "試作のIDは陣営ごとの固定番号を使う"], "引数": ["side: 陣営", "id: 定義ID"], "戻り値": ["1〜100の番号。対応が無ければ0"] } */
        public static int NumberFor(TeamSide side, string id)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            if (id.Length == 4 && id[0] == 'm' && int.TryParse(id.Substring(1), out var number)) return number;
            var player = side == TeamSide.Player;
            return id switch
            {
                "leader" => player ? 4 : 1,
                "gunner" => player ? 6 : 77,
                "carrier" => player ? 41 : 74,
                "scout" => player ? 61 : 13,
                "defender" => player ? 81 : 14,
                _ => 0
            };
        }
    }
}
