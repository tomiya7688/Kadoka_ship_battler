// Unity の静的クラス・列挙型（Time・Random・Debug・Application・Screen・Input・KeyCode・Gizmos・JsonUtility）のスタブ。
// 名前空間とシグネチャは本物の Unity に合わせ、Runtime で使われるメンバーだけを定義する。
// 本体の動作は再現せず、メソッドは呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: 実行時間の情報を提供する。
    public static class Time
    {
        // 処理: 開始からの経過秒（タイムスケール適用後）を取得する。
        public static float time { get; }

        // 処理: 前フレームからの経過秒（タイムスケール適用後）を取得する。
        public static float deltaTime { get; }

        // 処理: 開始からの経過秒（タイムスケール非適用）を取得する。
        public static float unscaledTime { get; }

        // 処理: 前フレームからの経過秒（タイムスケール非適用）を取得する。
        public static float unscaledDeltaTime { get; }

        // 処理: 時間の進む速さを取得・設定する（0 で停止）。
        public static float timeScale { get; set; }
    }

    // 責務: 乱数を提供する。
    public static class Random
    {
        // 処理: 0 以上 1 未満の乱数を返す。
        public static float value { get; }

        // 処理: 範囲内の実数乱数を返す。
        // 引数: min — 下限。max — 上限。
        public static float Range(float min, float max) => throw new System.NotSupportedException();

        // 処理: 範囲内の整数乱数を返す（上限は含まない）。
        // 引数: min — 下限。max — 上限（含まない）。
        public static int Range(int min, int max) => throw new System.NotSupportedException();
    }

    // 責務: コンソールへのログ出力を提供する。
    public static class Debug
    {
        // 処理: 通常のログを出力する。
        // 引数: message — 出力内容。
        public static void Log(object message) => throw new System.NotSupportedException();

        // 処理: 警告ログを出力する。
        // 引数: message — 出力内容。
        public static void LogWarning(object message) => throw new System.NotSupportedException();

        // 処理: エラーログを出力する。
        // 引数: message — 出力内容。
        public static void LogError(object message) => throw new System.NotSupportedException();
    }

    // 責務: 実行環境の状態を提供する。
    public static class Application
    {
        // 処理: エディタの再生中かどうかを取得する。
        public static bool isPlaying { get; }

        // 処理: バッチモードで起動しているかを取得する。
        public static bool isBatchMode { get; }

        // 処理: エディタ上で動いているかを取得する。
        public static bool isEditor { get; }

        // 処理: アプリケーションの終了を要求する（スタブでは例外）。
        public static void Quit() => throw new System.NotSupportedException();
    }

    // 責務: 画面の解像度を提供する。
    public static class Screen
    {
        // 処理: 画面の幅（ピクセル）を取得する。
        public static int width { get; }

        // 処理: 画面の高さ（ピクセル）を取得する。
        public static int height { get; }
    }

    // 責務: キーボードや軸入力の状態を提供する。
    public static class Input
    {
        // 処理: 指定キーがこのフレームで押されたかを返す。
        // 引数: key — 対象キー。
        public static bool GetKeyDown(KeyCode key) => throw new System.NotSupportedException();

        // 処理: 指定キーが押されている間 true を返す。
        // 引数: key — 対象キー。
        public static bool GetKey(KeyCode key) => throw new System.NotSupportedException();

        // 処理: 補間なしの軸入力（-1, 0, 1）を返す。
        // 引数: axisName — 入力軸名。
        public static float GetAxisRaw(string axisName) => throw new System.NotSupportedException();
    }

    // 責務: キーの識別子を表す。
    public enum KeyCode
    {
        // 処理: キー未指定を表す。
        None = 0,

        // 処理: Tab キーを表す。
        Tab,

        // 処理: Space キーを表す。
        Space,

        // 処理: M キーを表す。
        M,

        // 処理: F1 キーを表す。
        F1,

        // 処理: Escape キーを表す。
        Escape,

        // 処理: E キーを表す。
        E,

        // 処理: F キーを表す。
        F,

        // 処理: J キーを表す。
        J,

        // 処理: P キーを表す。
        P,

        // 処理: R キーを表す。
        R,
    }

    // 責務: エディタ上のギズモ描画設定と線描画を提供する。
    public static class Gizmos
    {
        // 処理: 以後の描画に使う色を取得・設定する。
        public static Color color { get; set; }

        // 処理: 2 点間に線を描く。
        // 引数: from — 始点。to — 終点。
        public static void DrawLine(Vector3 from, Vector3 to) => throw new System.NotSupportedException();
    }

    // 責務: Resources フォルダの資産を読み込む。
    public static class Resources
    {
        // 処理: パスを指定して資産を読み込む。
        // 引数: path — Resources フォルダからの相対パス（拡張子なし）。
        // 戻り値: 読み込んだ資産。見つからない場合は null。
        public static T Load<T>(string path) where T : Object => throw new System.NotSupportedException();
    }

    // 責務: JSON 文字列とオブジェクトの相互変換を提供する。
    public static class JsonUtility
    {
        // 処理: JSON 文字列を型 T のオブジェクトへ変換する。
        // 引数: json — 変換元の JSON 文字列。
        // 戻り値: 変換された値。
        public static T FromJson<T>(string json) => throw new System.NotSupportedException();
    }

    // 責務: 空間の基準（ワールドかローカル）を表す。
    public enum Space
    {
        // 処理: ワールド空間を表す。
        World = 0,

        // 処理: ローカル空間を表す。
        Self = 1,
    }
}
