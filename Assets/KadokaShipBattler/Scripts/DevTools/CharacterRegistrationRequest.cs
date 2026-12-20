using System.Collections.Generic;

namespace KadokaShipBattler.DevTools
{
    /* {
        責務: 開発者ツールから登録するキャラクター1体の入力を表し、登録の前に内容を検証します。
        フィールド: Number=名簿の番号、Name=名前、Look=見た目、Ecology=生態、GridPath=ドット絵の格子ファイル。
        補足: ゲームの実行時コードからは参照しません（開発者ツール専用）。
    } */
    public sealed class CharacterRegistrationRequest
    {
        public int Number { get; }
        public string Name { get; }
        public string Look { get; }
        public string Ecology { get; }
        public string GridPath { get; }

        /* {
            処理: 入力の値をそのまま保持します。検証は Validate で行います。
            引数: number=番号、name=名前、look=見た目、ecology=生態、gridPath=格子ファイルのパス。
        } */
        public CharacterRegistrationRequest(int number, string name, string look, string ecology, string gridPath)
        {
            Number = number;
            Name = name;
            Look = look;
            Ecology = ecology;
            GridPath = gridPath;
        }

        /* {
            処理: 登録に必要な条件を調べ、違反の説明を集めます。
            戻り値: 違反の説明の一覧。空なら登録できます。
            補足: 名簿TSVを壊さないように、タブと改行は文字列に使えません。
        } */
        public IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            if (Number < 1) errors.Add("番号は1以上にしてください。");
            if (IsEmpty(Name) || Name.Length > 12) errors.Add("名前は1〜12文字にしてください。");
            if (IsEmpty(Look) || Look.Length > 40) errors.Add("見た目は1〜40文字にしてください。");
            if (Ecology == null || Ecology.Length < 60 || Ecology.Length > 140) errors.Add("生態は60〜140文字にしてください。");
            if (HasSeparator(Name) || HasSeparator(Look) || HasSeparator(Ecology)) errors.Add("タブと改行は使えません。");
            if (IsEmpty(GridPath)) errors.Add("ドット絵の格子ファイルを指定してください。");
            return errors;
        }

        /* {
            処理: 文字列が空または空白だけかを調べます。引数: value=調べる文字列。戻り値: 空ならtrue。
        } */
        private static bool IsEmpty(string value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        /* {
            処理: 名簿の区切りに使う文字（タブ・改行）が含まれるかを調べます。引数: value=調べる文字列。戻り値: 含むならtrue。
        } */
        private static bool HasSeparator(string value)
        {
            return value != null && value.IndexOfAny(new[] { '\t', '\r', '\n' }) >= 0;
        }
    }
}
