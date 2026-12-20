using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace KadokaShipBattler.DevTools
{
    /* {
        責務: ドット絵の格子テキストを読み、Dot Editor（pixel-cli）の batch apply に渡す JSON に変換します。
        形式: 1行が1段で、セルは「.」（透明）か「#RRGGBB」（不透明）。段の数が高さ、セルの数が幅です。
        上限: 1辺は MaxSide 以下で、幅と高さは同じ正方形にします（新規作品の --size に合わせるため）。
    } */
    public static class PixelGridParser
    {
        public const int MaxSide = 64;

        /* {
            処理: 格子テキストを検証し、透明でないセルだけを pixel.paint の操作にした batch JSON を作ります。
            引数: text=格子テキスト、side=正方形の一辺（出力）。
            戻り値: batch apply に渡す JSON の文字列。
            例外: 形式が合わないときは FormatException、上限を超えるときは ArgumentException を投げます。
        } */
        public static string ToBatchJson(string text, out int side)
        {
            List<string> rows = SplitRows(text);
            side = rows.Count;
            if (side == 0 || side > MaxSide) throw new ArgumentException($"格子は1〜{MaxSide}の正方形にしてください。");
            return BuildJson(rows, side);
        }

        /* {
            処理: テキストを段に分け、空行を除き、段ごとの幅が揃っているかを確かめます。
            引数: text=格子テキスト。戻り値: 段の一覧（各段はセル1文字列の列）。
        } */
        private static List<string> SplitRows(string text)
        {
            var rows = new List<string>();
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                rows.Add(line);
            }
            return rows;
        }

        /* {
            処理: 段の一覧から pixel.paint の JSON を組み立てます。幅と高さが違うときは FormatException を投げます。
            引数: rows=段の一覧、side=一辺。戻り値: JSON の文字列。
        } */
        private static string BuildJson(List<string> rows, int side)
        {
            var ops = new StringBuilder();
            for (int y = 0; y < side; y++)
            {
                string[] cells = rows[y].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (cells.Length != side) throw new FormatException($"{y + 1}段目の幅が{side}ではありません。");
                for (int x = 0; x < side; x++)
                {
                    if (cells[x] == ".") continue;
                    AppendPaint(ops, x, y, ParseColor(cells[x], y, x));
                }
            }
            return "{\"version\":1,\"operations\":[" + ops + "]}";
        }

        /* {
            処理: 1セル分の pixel.paint 操作を、先頭に区切りを付けて追加します。
            引数: ops=追加先の文字列、x/y=座標、color=#RRGGBBFF の色。
        } */
        private static void AppendPaint(StringBuilder ops, int x, int y, string color)
        {
            if (ops.Length > 0) ops.Append(',');
            ops.Append("{\"op\":\"pixel.paint\",\"x\":").Append(x)
               .Append(",\"y\":").Append(y)
               .Append(",\"color\":\"").Append(color).Append("\"}");
        }

        /* {
            処理: 「#RRGGBB」を「#RRGGBBFF」に直します。形式が違うときは FormatException を投げます。
            引数: cell=セルの文字列、y/x=エラー表示用の位置。戻り値: 8桁の16進の色。
        } */
        private static string ParseColor(string cell, int y, int x)
        {
            bool valid = cell.Length == 7 && cell[0] == '#';
            for (int i = 1; valid && i < cell.Length; i++)
            {
                valid = Uri.IsHexDigit(cell[i]);
            }
            if (!valid) throw new FormatException($"({x + 1},{y + 1})の色「{cell}」は「.」か「#RRGGBB」にしてください。");
            return cell.ToUpper(CultureInfo.InvariantCulture) + "FF";
        }
    }
}
