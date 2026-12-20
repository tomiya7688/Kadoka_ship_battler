using System.Collections.Generic;
using System.Globalization;

namespace KadokaShipBattler.DevTools
{
    /* {
        責務: Rust の pixel-cli を呼ぶ手順（作品の作成、一括描画、PNGの書き出し）を、引数の列として組み立てます。
        補足: 実行ファイルのパスは含みません。シェルを使わず引数を1つずつ渡すため、空白を含むパスも安全です。
        参照: Dot Editor の docs/CLI契約.md（--json、-p、project new、batch apply、export render）。
    } */
    public static class PixelCliPlan
    {
        /* {
            処理: 3つの手順の引数を順に返します。
            引数: side=作品の一辺、projectPath=作品ファイル、batchPath=batch JSON、pngPath=書き出すPNG、exportSide=PNGの一辺。
            戻り値: 手順ごとの引数の列（先頭から順に実行する）。
        } */
        public static IReadOnlyList<IReadOnlyList<string>> Build(int side, string projectPath, string batchPath, string pngPath, int exportSide)
        {
            string sideText = side.ToString(CultureInfo.InvariantCulture);
            string exportText = exportSide.ToString(CultureInfo.InvariantCulture);
            return new List<IReadOnlyList<string>>
            {
                new[] { "--json", "-p", projectPath, "project", "new", "--size", sideText },
                new[] { "--json", "-p", projectPath, "batch", "apply", "--file", batchPath },
                new[] { "--json", "-p", projectPath, "export", "render", "-o", pngPath, "--size", exportText },
            };
        }
    }
}
