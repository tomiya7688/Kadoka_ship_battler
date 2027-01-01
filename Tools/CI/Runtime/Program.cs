// Runtime の .cs が dotnet でコンパイルできたことを示す最小のエントリポイント。
// 実行時の動作は検証せず、コンパイル成功の合図として OK を出力する。
using System;

namespace KadokaShipBattler.Tools.RuntimeCompile
{
    // 責務: コンパイル確認用プログラムの起動点を提供する。
    internal static class Program
    {
        // 処理: 固定の OK を標準出力へ書き、終了コード 0 を返す。
        // 引数: args — 使用しない。
        // 戻り値: 常に 0。
        // 副作用: 標準出力へ "OK" を書く。
        // エラー: なし。
        // 補足: コンパイルが通らなければこのメソッドに到達しないため、ビルド失敗が検出手段になる。
        private static int Main(string[] args)
        {
            Console.WriteLine("OK");
            return 0;
        }
    }
}
