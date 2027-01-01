// Unity の数学型（Vector2・Vector3・Color・Rect・Mathf）のコンパイル確認用スタブ。
// 名前空間・フィールド/プロパティ・演算子は本物の Unity に合わせ、使われていないものは含めない。
// 本体の計算は再現せず、メソッドは呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: 2 次元ベクトルを表す。
    public struct Vector2
    {
        // 処理: X 成分。
        public float x;

        // 処理: Y 成分。
        public float y;

        // 処理: 成分を指定してベクトルを作る。
        // 引数: x — X 成分。y — Y 成分。
        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        // 処理: (0, 0) を表す。
        public static Vector2 zero => new Vector2(0f, 0f);

        // 処理: (1, 1) を表す。
        public static Vector2 one => new Vector2(1f, 1f);

        // 処理: (0, -1) を表す。
        public static Vector2 down => new Vector2(0f, -1f);

        // 処理: 長さを取得する。
        public float magnitude => throw new System.NotSupportedException();

        // 処理: 長さの 2 乗を取得する。
        public float sqrMagnitude => throw new System.NotSupportedException();

        // 処理: 同じ向きで長さ 1 のベクトルを取得する。
        public Vector2 normalized => throw new System.NotSupportedException();

        // 処理: 2 点間の距離を求める。
        public static float Distance(Vector2 a, Vector2 b) => throw new System.NotSupportedException();

        // 処理: 内積を求める。
        public static float Dot(Vector2 lhs, Vector2 rhs) => throw new System.NotSupportedException();

        // 処理: 長さを maxLength 以下に切り詰めたベクトルを返す。
        public static Vector2 ClampMagnitude(Vector2 vector, float maxLength) => throw new System.NotSupportedException();

        // 処理: 成分ごとの加算・減算・スカラー倍・除算を提供する。
        public static Vector2 operator +(Vector2 a, Vector2 b) => throw new System.NotSupportedException();
        public static Vector2 operator -(Vector2 a, Vector2 b) => throw new System.NotSupportedException();
        public static Vector2 operator -(Vector2 a) => throw new System.NotSupportedException();
        public static Vector2 operator *(Vector2 a, float d) => throw new System.NotSupportedException();
        public static Vector2 operator *(float d, Vector2 a) => throw new System.NotSupportedException();
        public static Vector2 operator /(Vector2 a, float d) => throw new System.NotSupportedException();

        // 処理: 近似的な等価判定を行う。
        public static bool operator ==(Vector2 lhs, Vector2 rhs) => throw new System.NotSupportedException();
        public static bool operator !=(Vector2 lhs, Vector2 rhs) => throw new System.NotSupportedException();

        // 処理: == と対になる比較を提供する（スタブでは例外）。
        public override bool Equals(object other) => throw new System.NotSupportedException();

        // 処理: == と整合するハッシュ値を返す（スタブでは例外）。
        public override int GetHashCode() => throw new System.NotSupportedException();

        // 処理: Vector3 から X と Y を取り出す暗黙変換。
        public static implicit operator Vector2(Vector3 v) => throw new System.NotSupportedException();

        // 処理: Vector2 を Z = 0 の Vector3 へ変換する暗黙変換。
        public static implicit operator Vector3(Vector2 v) => throw new System.NotSupportedException();
    }

    // 責務: 3 次元ベクトルを表す。
    public struct Vector3
    {
        // 処理: X 成分。
        public float x;

        // 処理: Y 成分。
        public float y;

        // 処理: Z 成分。
        public float z;

        // 処理: 成分を指定してベクトルを作る。
        // 引数: x — X 成分。y — Y 成分。z — Z 成分。
        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        // 処理: Z を 0 として成分を指定してベクトルを作る。
        // 引数: x — X 成分。y — Y 成分。
        public Vector3(float x, float y)
        {
            this.x = x;
            this.y = y;
            this.z = 0f;
        }

        // 処理: (0, 0, 0) を表す。
        public static Vector3 zero => new Vector3(0f, 0f, 0f);

        // 処理: (1, 1, 1) を表す。
        public static Vector3 one => new Vector3(1f, 1f, 1f);

        // 処理: (0, 1, 0) を表す。
        public static Vector3 up => new Vector3(0f, 1f, 0f);

        // 処理: 長さの 2 乗を取得する。
        public float sqrMagnitude => throw new System.NotSupportedException();

        // 処理: 成分の加算・減算・スカラー倍を提供する。
        public static Vector3 operator +(Vector3 a, Vector3 b) => throw new System.NotSupportedException();
        public static Vector3 operator -(Vector3 a, Vector3 b) => throw new System.NotSupportedException();
        public static Vector3 operator *(Vector3 a, float d) => throw new System.NotSupportedException();
        public static Vector3 operator *(float d, Vector3 a) => throw new System.NotSupportedException();

        // 処理: 近似的な等価判定を行う。
        public static bool operator ==(Vector3 lhs, Vector3 rhs) => throw new System.NotSupportedException();
        public static bool operator !=(Vector3 lhs, Vector3 rhs) => throw new System.NotSupportedException();

        // 処理: == と対になる比較を提供する（スタブでは例外）。
        public override bool Equals(object other) => throw new System.NotSupportedException();

        // 処理: == と整合するハッシュ値を返す（スタブでは例外）。
        public override int GetHashCode() => throw new System.NotSupportedException();
    }

    // 責務: 3 次元の回転を表す四元数。
    public struct Quaternion
    {
        // 処理: X 成分。
        public float x;

        // 処理: Y 成分。
        public float y;

        // 処理: Z 成分。
        public float z;

        // 処理: W 成分。
        public float w;

        // 処理: 回転なし（恒等回転）を表す。
        public static Quaternion identity => new Quaternion();
    }

    // 責務: 矩形（x, y, 幅, 高さ）を表す。
    public struct Rect
    {
        // 処理: 矩形を指定して作る。
        // 引数: x — 左端。y — 下端。width — 幅。height — 高さ。
        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        // 処理: 左端の X 座標を取得・設定する。
        public float x { get; set; }

        // 処理: 下端の Y 座標を取得・設定する。
        public float y { get; set; }

        // 処理: 幅を取得・設定する。
        public float width { get; set; }

        // 処理: 高さを取得・設定する。
        public float height { get; set; }

        // 処理: 右端の X 座標を取得・設定する。
        public float xMax { get => x + width; set => width = value - x; }

        // 処理: 上端の Y 座標を取得・設定する。
        public float yMax { get => y + height; set => height = value - y; }
    }

    // 責務: 数学の定数と関数を提供する。
    public static class Mathf
    {
        // 処理: ラジアンを度へ変換する係数。
        public const float Rad2Deg = 57.29578f;

        // 処理: 度をラジアンへ変換する係数。
        public const float Deg2Rad = 0.01745329f;

        // 処理: 2 つの値の大きい方を返す。
        public static float Max(float a, float b) => throw new System.NotSupportedException();

        // 処理: 2 つの値の小さい方を返す。
        public static float Min(float a, float b) => throw new System.NotSupportedException();

        // 処理: 値を範囲内に収める。
        // 引数: value — 対象値。min — 下限。max — 上限。
        public static float Clamp(float value, float min, float max) => throw new System.NotSupportedException();

        // 処理: 整数値を範囲内に収める。
        // 引数: value — 対象値。min — 下限。max — 上限。
        public static int Clamp(int value, int min, int max) => throw new System.NotSupportedException();

        // 処理: 値を 0 から 1 の範囲に収める。
        public static float Clamp01(float value) => throw new System.NotSupportedException();

        // 処理: 絶対値を返す。
        public static float Abs(float f) => throw new System.NotSupportedException();

        // 処理: 正弦を返す（ラジアン）。
        public static float Sin(float f) => throw new System.NotSupportedException();

        // 処理: 余弦を返す（ラジアン）。
        public static float Cos(float f) => throw new System.NotSupportedException();

        // 処理: 逆正接を返す（ラジアン）。
        public static float Atan(float f) => throw new System.NotSupportedException();

        // 処理: y/x の逆正接を返す（ラジアン）。
        public static float Atan2(float y, float x) => throw new System.NotSupportedException();
    }
}
