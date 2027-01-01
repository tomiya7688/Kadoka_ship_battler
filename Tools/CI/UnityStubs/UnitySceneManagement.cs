// Unity の UnityEngine.SceneManagement 名前空間（SceneManager・Scene）のコンパイル確認用スタブ。
// 名前空間とシグネチャは本物の Unity に合わせ、Runtime で使われるメンバーだけを定義する。
namespace UnityEngine.SceneManagement
{
    // 責務: ビルド設定に登録されたシーンを表す。
    public struct Scene
    {
        // 処理: ビルド設定上のシーン番号を取得する。
        public int buildIndex { get; }
    }

    // 責務: シーンを単独で読み込むか、加算して読み込むかを表す。
    public enum LoadSceneMode
    {
        // 処理: 既存のシーンを閉じて単独で読み込む。
        Single = 0,

        // 処理: 既存のシーンに加算して読み込む。
        Additive = 1,
    }

    // 責務: シーンの読み込みと取得を提供する。
    public static class SceneManager
    {
        // 処理: シーンの読み込み完了時に通知されるイベント。
        public static event UnityEngine.Events.UnityAction<Scene, LoadSceneMode> sceneLoaded;

        // 処理: ビルド番号でシーンを読み込む。
        // 引数: sceneBuildIndex — ビルド設定上の番号。
        public static void LoadScene(int sceneBuildIndex) => throw new System.NotSupportedException();

        // 処理: 名前でシーンを読み込む。
        // 引数: sceneName — シーン名。
        public static void LoadScene(string sceneName) => throw new System.NotSupportedException();

        // 処理: 現在アクティブなシーンを取得する。
        // 戻り値: アクティブなシーン。
        public static Scene GetActiveScene() => throw new System.NotSupportedException();
    }
}
