// Unity の自動レイアウト（GUILayout・GUILayoutOption）と入力イベント（Event・EventType）のコンパイル確認用スタブ。
// 名前空間とシグネチャは本物の Unity に合わせ、Runtime で使われるメンバーだけを定義する。
// 本体の処理は再現せず、メソッドは呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: 自動レイアウトの要素に与える寸法などの指定を表す。
    public class GUILayoutOption
    {
    }

    // 責務: 自動レイアウトで IMGUI の要素を並べる。
    public static class GUILayout
    {
        // 処理: 指定範囲を自動レイアウトの領域として開始する。
        // 引数: screenRect — 領域。style — 背景スタイル。
        public static void BeginArea(Rect screenRect, GUIStyle style) => throw new System.NotSupportedException();

        // 処理: BeginArea で開始した領域を終了する。
        public static void EndArea() => throw new System.NotSupportedException();

        // 処理: 横方向の並びを開始する。
        // 戻り値: 並びの領域。
        public static Rect BeginHorizontal(params GUILayoutOption[] options) => throw new System.NotSupportedException();

        // 処理: 横方向の並びを終了する。
        public static void EndHorizontal() => throw new System.NotSupportedException();

        // 処理: 自動レイアウトのスクロール領域を開始する。
        // 引数: scrollPosition — 現在のスクロール位置。options — 寸法などの指定。
        // 戻り値: 更新後のスクロール位置。
        public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options)
            => throw new System.NotSupportedException();

        // 処理: 自動レイアウトのスクロール領域を終了する。
        public static void EndScrollView() => throw new System.NotSupportedException();

        // 処理: 指定の幅の空白を入れる。
        // 引数: pixels — 空白の幅（ピクセル）。
        public static void Space(float pixels) => throw new System.NotSupportedException();

        // 処理: 残りの空き領域を埋める伸縮する空白を入れる。
        public static void FlexibleSpace() => throw new System.NotSupportedException();

        // 処理: 高さの指定を作る。
        // 引数: height — 高さ（ピクセル）。
        // 戻り値: 高さの指定。
        public static GUILayoutOption Height(float height) => throw new System.NotSupportedException();

        // 処理: 自動レイアウトで文字列を描画する。
        // 引数: text — 表示文字列。options — 寸法などの指定。
        public static void Label(string text, params GUILayoutOption[] options) => throw new System.NotSupportedException();

        // 処理: スタイルを指定して自動レイアウトで文字列を描画する。
        // 引数: text — 表示文字列。style — 描画に使うスタイル。options — 寸法などの指定。
        public static void Label(string text, GUIStyle style, params GUILayoutOption[] options)
            => throw new System.NotSupportedException();

        // 処理: 自動レイアウトでボタンを描画し、押されたかを返す。
        // 引数: text — ボタンの文字列。options — 寸法などの指定。
        // 戻り値: このフレームに押された場合 true。
        public static bool Button(string text, params GUILayoutOption[] options) => throw new System.NotSupportedException();
    }

    // 責務: 入力イベントの種類を表す。
    public enum EventType
    {
        // 処理: マウスボタンが押されたことを表す。
        MouseDown = 0,

        // 処理: マウスボタンが離されたことを表す。
        MouseUp = 1,
    }

    // 責務: 現在処理中の入力イベントを表す。
    public class Event
    {
        // 処理: 現在処理中のイベントを取得する。
        public static Event current { get; }

        // 処理: イベントの種類を取得する。
        public EventType type { get; }

        // 処理: イベントを使用済みにし、ほかの要素へ渡さないようにする。
        public void Use() => throw new System.NotSupportedException();
    }
}
