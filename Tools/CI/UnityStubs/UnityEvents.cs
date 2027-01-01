// Unity の UnityEngine.Events 名前空間（UnityAction）のコンパイル確認用スタブ。
// 名前空間と型パラメータは本物の Unity に合わせ、使われているデリゲートだけを定義する。
namespace UnityEngine.Events
{
    // 責務: 引数を 2 つ受け取る Unity のコールバックを表す。
    // 引数: arg0 — 1 つ目の引数。arg1 — 2 つ目の引数。
    public delegate void UnityAction<T0, T1>(T0 arg0, T1 arg1);
}
