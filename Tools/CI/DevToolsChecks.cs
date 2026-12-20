using System;
using System.Collections.Generic;
using KadokaShipBattler.DevTools;

/* { 責務: 開発者ツール（キャラクター登録）の純粋な部分（検証・格子変換・pixel-cli引数・名簿追記）をCIで検証します。 } */
internal static class DevToolsChecks
{
    /* {
        処理: 開発者ツールの検査を実行し、結果を check に渡します。
        引数: check=検査名と成否を受け取る関数。
    } */
    public static void Run(Action<bool, string> check)
    {
        CheckRequest(check);
        CheckGridParser(check);
        CheckCliPlan(check);
        CheckRosterAppender(check);
    }

    /* {
        処理: 登録入力の検証（番号、名前、見た目、生態の長さ、区切り文字、格子）を確かめます。
    } */
    private static void CheckRequest(Action<bool, string> check)
    {
        string ok = new string('あ', 80);
        var good = new CharacterRegistrationRequest(1, "テスト", "見た目", ok, "grid.txt");
        check(good.Validate().Count == 0, "devtools: 正しい入力は通る");
        check(new CharacterRegistrationRequest(0, "テスト", "見た目", ok, "g").Validate().Count > 0, "devtools: 番号0は拒否する");
        check(new CharacterRegistrationRequest(1, new string('あ', 13), "見た目", ok, "g").Validate().Count > 0, "devtools: 名前13文字は拒否する");
        check(new CharacterRegistrationRequest(1, "テスト", "見た目", "短い", "g").Validate().Count > 0, "devtools: 生態が短すぎるときは拒否する");
        check(new CharacterRegistrationRequest(1, "テ\tスト", "見た目", ok, "g").Validate().Count > 0, "devtools: タブを含む名前は拒否する");
        check(new CharacterRegistrationRequest(1, "テスト", "見た目", ok, "").Validate().Count > 0, "devtools: 格子が空なら拒否する");
    }

    /* {
        処理: 格子の変換（透明セルの除外、色の正規化、幅の検査、形式の検査、上限）を確かめます。
    } */
    private static void CheckGridParser(Action<bool, string> check)
    {
        string json = PixelGridParser.ToBatchJson(". #ff0000\n#00ff00 .", out int side);
        check(side == 2, "devtools: 格子の一辺を読む");
        check(json == "{\"version\":1,\"operations\":[{\"op\":\"pixel.paint\",\"x\":1,\"y\":0,\"color\":\"#FF0000FF\"},{\"op\":\"pixel.paint\",\"x\":0,\"y\":1,\"color\":\"#00FF00FF\"}]}", "devtools: 透明を除き色を#RRGGBBFFにする");
        check(Throws<FormatException>(() => PixelGridParser.ToBatchJson(". #ff0000\n#00ff00", out _)), "devtools: 幅が揃わない格子は拒否する");
        check(Throws<FormatException>(() => PixelGridParser.ToBatchJson("#zzzzzz .\n. .", out _)), "devtools: 不正な色は拒否する");
        check(Throws<ArgumentException>(() => PixelGridParser.ToBatchJson(Repeat(65), out _)), "devtools: 65以上の格子は拒否する");
    }

    /* {
        処理: 作品作成・一括描画・PNG書き出しの引数が、この順と内容で並ぶかを確かめます。
    } */
    private static void CheckCliPlan(Action<bool, string> check)
    {
        var plan = PixelCliPlan.Build(32, "a.json", "b.json", "c.png", 128);
        check(plan.Count == 3, "devtools: pixel-cliの手順は3つ");
        check(string.Join(" ", plan[0]) == "--json -p a.json project new --size 32", "devtools: 作品作成の引数");
        check(string.Join(" ", plan[1]) == "--json -p a.json batch apply --file b.json", "devtools: 一括描画の引数");
        check(string.Join(" ", plan[2]) == "--json -p a.json export render -o c.png --size 128", "devtools: PNG書き出しの引数");
    }

    /* {
        処理: 名簿の行の作成と、番号・名前の重複の検出を確かめます。
    } */
    private static void CheckRosterAppender(Action<bool, string> check)
    {
        var request = new CharacterRegistrationRequest(7, "テスト", "見た目", "生態", "g");
        check(RosterRowAppender.FormatRow(request) == "7\tテスト\t見た目\t生態", "devtools: 名簿の行はタブ区切り");
        var lines = new List<string> { "7\t別\t別\t別", "8\tテスト\t別\t別" };
        check(RosterRowAppender.FindConflicts(lines, request).Count == 2, "devtools: 番号と名前の重複を両方検出する");
        check(RosterRowAppender.FindConflicts(new List<string> { "9\t別\t別\t別" }, request).Count == 0, "devtools: 重ならなければ追加できる");
    }

    /* {
        処理: 指定の例外が投げられるかを調べます。引数: act=実行する処理。戻り値: 例外の型が一致すればtrue。
    } */
    private static bool Throws<T>(Func<object> act) where T : Exception
    {
        try { act(); return false; }
        catch (T) { return true; }
        catch (Exception) { return false; }
    }

    /* {
        処理: 指定の数の文字の格子テキストを作ります。引数: side=一辺。戻り値: 格子の文字列。
    } */
    private static string Repeat(int side)
    {
        return string.Join("\n", System.Linq.Enumerable.Repeat(string.Join(" ", System.Linq.Enumerable.Repeat(".", side)), side));
    }
}
