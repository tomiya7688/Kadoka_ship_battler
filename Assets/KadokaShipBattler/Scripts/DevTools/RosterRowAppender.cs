using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace KadokaShipBattler.DevTools
{
    /* {
        責務: 仲間モンスター名簿（TSV）に1体分の行を追加します。番号と名前の重複は拒否します。
        形式: 番号・名前・見た目・生態のタブ区切り（Docs/character_roster.tsv と同じ）。
    } */
    public static class RosterRowAppender
    {
        /* {
            処理: 登録内容を名簿の1行（タブ区切り）にします。引数: request=登録内容。戻り値: 1行の文字列（改行なし）。
        } */
        public static string FormatRow(CharacterRegistrationRequest request)
        {
            return request.Number.ToString(CultureInfo.InvariantCulture) + "\t" + request.Name + "\t" + request.Look + "\t" + request.Ecology;
        }

        /* {
            処理: 既存の行と番号・名前が重ならないかを調べます。
            引数: existingLines=名簿の既存の行、request=登録内容。
            戻り値: 重複の説明の一覧。空なら追加できます。
        } */
        public static IReadOnlyList<string> FindConflicts(IEnumerable<string> existingLines, CharacterRegistrationRequest request)
        {
            var conflicts = new List<string>();
            foreach (string line in existingLines)
            {
                string[] cells = line.Split('\t');
                if (cells.Length < 2) continue;
                if (cells[0] == request.Number.ToString(CultureInfo.InvariantCulture)) conflicts.Add($"番号 {request.Number} は既にあります。");
                if (cells[1] == request.Name) conflicts.Add($"名前「{request.Name}」は既にあります。");
            }
            return conflicts;
        }

        /* {
            処理: 名簿ファイルの末尾に1行を追加します。重複があれば何も書かずに例外を投げます。
            引数: rosterPath=名簿のパス、request=登録内容。
            例外: 重複があるときは InvalidOperationException を投げます。
        } */
        public static void Append(string rosterPath, CharacterRegistrationRequest request)
        {
            string text = File.ReadAllText(rosterPath);
            var lines = text.Split('\n');
            IReadOnlyList<string> conflicts = FindConflicts(lines, request);
            if (conflicts.Count > 0) throw new InvalidOperationException(string.Join("\n", conflicts));
            string prefix = text.EndsWith("\n", StringComparison.Ordinal) || text.Length == 0 ? "" : "\n";
            File.AppendAllText(rosterPath, prefix + FormatRow(request) + "\n");
        }
    }
}
