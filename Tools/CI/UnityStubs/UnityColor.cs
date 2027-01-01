// Unity の Color（RGBA の色）のコンパイル確認用スタブ。
// 名前空間・フィールド・演算子は本物の Unity に合わせ、使われているメンバーだけを定義する。
// 本体の計算は再現せず、メソッドは呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: RGBA の色を表す。
    public struct Color
    {
        // 処理: 赤成分。
        public float r;

        // 処理: 緑成分。
        public float g;

        // 処理: 青成分。
        public float b;

        // 処理: 不透明度。
        public float a;

        // 処理: RGB を指定して色を作る（不透明度 1）。
        // 引数: r — 赤。g — 緑。b — 青。
        public Color(float r, float g, float b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = 1f;
        }

        // 処理: RGBA を指定して色を作る。
        // 引数: r — 赤。g — 緑。b — 青。a — 不透明度。
        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }

        // 処理: 白 (1, 1, 1, 1) を表す。
        public static Color white => new Color(1f, 1f, 1f, 1f);

        // 処理: 黒 (0, 0, 0, 1) を表す。
        public static Color black => new Color(0f, 0f, 0f, 1f);

        // 処理: 灰色を表す。
        public static Color gray => new Color(0.5f, 0.5f, 0.5f, 1f);

        // 処理: シアンを表す。
        public static Color cyan => new Color(0f, 1f, 1f, 1f);

        // 処理: 黄色を表す。
        public static Color yellow => new Color(1f, 0.92f, 0.016f, 1f);

        // 処理: マゼンタを表す。
        public static Color magenta => new Color(1f, 0f, 1f, 1f);

        // 処理: 色に係数を掛ける（RGB と A の両方）。
        public static Color operator *(Color a, float b) => throw new System.NotSupportedException();
        public static Color operator *(float b, Color a) => throw new System.NotSupportedException();

        // 処理: HSV 値から RGB の色を作る。
        // 引数: H — 色相（0〜1）。S — 彩度（0〜1）。V — 明度（0〜1）。
        // 戻り値: 対応する色。
        public static Color HSVToRGB(float H, float S, float V) => throw new System.NotSupportedException();
    }
}
