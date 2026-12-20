using System;
using System.Diagnostics;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace KadokaShipBattler.DevTools.Editor
{
    /* {
        責務: 開発者ツールの「キャラクター登録」画面です。格子ファイルから Rust の pixel-cli で参考画像を作り、名簿に1行追加します。
        処理: 入力の検証、pixel-cli の実行（シェルを使わず引数を分けて渡す）、PNGの配置、名簿への追記を順に行います。
        補足: ゲームの実行時コードは使いません。pixel-cli のパスは EditorPrefs に保存します。
    } */
    public sealed class CharacterRegistrationWindow : EditorWindow
    {
        private const string CliPrefKey = "KadokaShipBattler.DevTools.PixelCliPath";
        private const int ExportSide = 128;

        private int number = 1;
        private string characterName = "";
        private string look = "";
        private string ecology = "";
        private string gridPath = "";
        private string status = "";

        /* {
            処理: メニューから登録画面を開きます。
        } */
        [MenuItem("Tools/KadokaShipBattler/開発者ツール/キャラクター登録")]
        public static void Open()
        {
            GetWindow<CharacterRegistrationWindow>("キャラクター登録");
        }

        /* {
            処理: 入力欄と登録ボタンを描きます。
        } */
        private void OnGUI()
        {
            number = EditorGUILayout.IntField("番号", number);
            characterName = EditorGUILayout.TextField("名前", characterName);
            look = EditorGUILayout.TextField("見た目", look);
            ecology = EditorGUILayout.TextArea(ecology, GUILayout.MinHeight(60));
            gridPath = EditorGUILayout.TextField("格子ファイル", gridPath);
            EditorGUILayout.Space();
            if (GUILayout.Button("pixel-cli の場所を選ぶ")) ChooseCli();
            if (GUILayout.Button("登録")) Register();
            if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Info);
        }

        /* {
            処理: pixel-cli の実行ファイルを選び、EditorPrefs に保存します。
        } */
        private void ChooseCli()
        {
            string path = EditorUtility.OpenFilePanel("pixel-cli を選ぶ", "", "");
            if (!string.IsNullOrEmpty(path)) EditorPrefs.SetString(CliPrefKey, path);
        }

        /* {
            処理: 入力を検証し、画像を作って名簿に追加します。途中で失敗したら名簿には書きません。
        } */
        private void Register()
        {
            var request = new CharacterRegistrationRequest(number, characterName, look, ecology, gridPath);
            var errors = new List<string>(request.Validate());
            string cli = EditorPrefs.GetString(CliPrefKey, "");
            if (!File.Exists(cli)) errors.Add("pixel-cli の場所を選んでください。");
            if (errors.Count > 0) { status = string.Join("\n", errors); return; }
            try
            {
                string rosterPath = RepoPath("Docs/character_roster.tsv");
                var conflicts = RosterRowAppender.FindConflicts(File.ReadAllLines(rosterPath), request);
                if (conflicts.Count > 0) { status = string.Join("\n", conflicts); return; }
                string png = BuildImage(cli, request.GridPath, out string summary);
                File.Copy(png, RepoPath($"Docs/CharacterArt/{number:000}.png"), true);
                RosterRowAppender.Append(rosterPath, request);
                status = $"{number} 番「{characterName}」を登録しました。{summary}";
            }
            catch (Exception e)
            {
                status = "登録に失敗しました: " + e.Message;
            }
        }

        /* {
            処理: 格子を batch に変換し、pixel-cli で作品を作って PNG を書き出します。一時フォルダは最後に消します。
            引数: cli=pixel-cli のパス、grid=格子ファイルのパス、summary=結果の説明（出力）。
            戻り値: 書き出したPNGの一時パス。
        } */
        private static string BuildImage(string cli, string grid, out string summary)
        {
            string temp = Path.Combine(Path.GetTempPath(), "kadoka-register-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            try
            {
                string batchJson = PixelGridParser.ToBatchJson(File.ReadAllText(grid), out int side);
                string batchPath = Path.Combine(temp, "batch.json");
                string project = Path.Combine(temp, "art.json");
                string png = Path.Combine(temp, "art.png");
                File.WriteAllText(batchPath, batchJson);
                foreach (var args in PixelCliPlan.Build(side, project, batchPath, png, ExportSide))
                {
                    RunCli(cli, args);
                }
                summary = $"元の格子は {side}×{side}。";
                return png;
            }
            finally
            {
                Directory.Delete(temp, true);
            }
        }

        /* {
            処理: pixel-cli を1回実行し、終了コードが0でなければ例外を投げます。シェルは使いません。
            引数: cli=実行ファイル、args=引数の列。
            例外: 終了コードが0以外のときは InvalidOperationException を投げます。
        } */
        private static void RunCli(string cli, IReadOnlyList<string> args)
        {
            var info = new ProcessStartInfo(cli)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            foreach (string arg in args) info.ArgumentList.Add(arg);
            using var process = Process.Start(info);
            Task<string> errorText = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new InvalidOperationException($"pixel-cli が失敗しました: {errorText.Result}{output}");
        }

        /* {
            処理: プロジェクトの親（リポジトリのルート）からの相対パスを絶対パスにします。引数: relative=相対パス。戻り値: 絶対パス。
        } */
        private static string RepoPath(string relative)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
        }
    }
}
