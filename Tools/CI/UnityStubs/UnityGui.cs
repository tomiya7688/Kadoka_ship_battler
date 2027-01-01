// Unity の IMGUI（GUI・GUISkin・GUIStyle・TextAnchor・FontStyle）のコンパイル確認用スタブ。
// 名前空間とシグネチャは本物の Unity に合わせ、Runtime で使われるメンバーだけを定義する。
// 本体の描画は再現せず、メソッドは呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: IMGUI の見た目（スタイル）をまとめた資産を表す。
    public class GUISkin : ScriptableObject
    {
        // 処理: 箱の描画に使うスタイルを取得する。
        public GUIStyle box { get; }

        // 処理: ラベルの描画に使うスタイルを取得する。
        public GUIStyle label { get; }
    }

    // 責務: IMGUI の 1 要素の見た目を表す。
    public class GUIStyle
    {
        // 処理: 既定の値で空のスタイルを作る。
        public GUIStyle() => throw new System.NotSupportedException();

        // 処理: 別のスタイルの値を複製してスタイルを作る。
        // 引数: other — 複製元のスタイル。
        public GUIStyle(GUIStyle other) => throw new System.NotSupportedException();

        // 処理: 文字の大きさを取得・設定する。
        public int fontSize { get; set; }

        // 処理: 文字の配置を取得・設定する。
        public TextAnchor alignment { get; set; }

        // 処理: 文字の装飾（太字など）を取得・設定する。
        public FontStyle fontStyle { get; set; }

        // 処理: 折り返しを有効にするかを取得・設定する。
        public bool wordWrap { get; set; }
    }

    // 責務: 文字列の配置位置を表す。
    public enum TextAnchor
    {
        // 処理: 左上に配置する。
        UpperLeft = 0,

        // 処理: 中央に配置する。
        MiddleCenter = 4,
    }

    // 責務: 文字の装飾を表す。
    public enum FontStyle
    {
        // 処理: 装飾なしを表す。
        Normal = 0,

        // 処理: 太字を表す。
        Bold = 1,
    }

    // 責務: 矩形指定で IMGUI の要素を描画・操作する。
    public static class GUI
    {
        // 処理: 以後の要素を有効にするかを取得・設定する。
        public static bool enabled { get; set; }

        // 処理: 既定のスキン（見た目の資産）を取得・設定する。
        public static GUISkin skin { get; set; }

        // 処理: 以後の要素の描画順（大きいほど手前）を取得・設定する。
        public static int depth { get; set; }

        // 処理: 以後の要素の描画色を取得・設定する。
        public static Color color { get; set; }

        // 処理: 矩形に箱と文字列を描画する。
        // 引数: position — 描画範囲。text — 表示文字列。
        public static void Box(Rect position, string text) => throw new System.NotSupportedException();

        // 処理: 矩形に文字列を描画する。
        // 引数: position — 描画範囲。text — 表示文字列。
        public static void Label(Rect position, string text) => throw new System.NotSupportedException();

        // 処理: 矩形にボタンを描画し、押されたかを返す。
        // 引数: position — 描画範囲。text — ボタンの文字列。
        // 戻り値: このフレームに押された場合 true。
        public static bool Button(Rect position, string text) => throw new System.NotSupportedException();

        // 処理: 矩形にテクスチャを描画する。
        // 引数: position — 描画範囲。image — 描画するテクスチャ。
        public static void DrawTexture(Rect position, Texture image) => throw new System.NotSupportedException();

        // 処理: 矩形にスクロール領域を開始する。
        // 引数: position — 表示範囲。scrollPosition — 現在のスクロール位置。viewRect — 内容の範囲。
        // 戻り値: 更新後のスクロール位置。
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect)
            => throw new System.NotSupportedException();

        // 処理: BeginScrollView で開始したスクロール領域を終了する。
        public static void EndScrollView() => throw new System.NotSupportedException();
    }
}
