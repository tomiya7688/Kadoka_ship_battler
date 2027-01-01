// Unity の UnityEngine 名前空間にある型のうち、Runtime で使われるものだけのコンパイル確認用スタブ。
// 名前空間・継承関係・シグネチャは本物の Unity に合わせる。本体の動作は再現せず、呼ばれると例外を投げる。
namespace UnityEngine
{
    // 責務: 全 Unity オブジェクトの基底型を表す。
    // 補足: 本物の fake null（== による破棄判定）は再現しない。
    public class Object
    {
        // 処理: 名前を取得・設定する。
        public string name { get; set; }

        // 処理: オブジェクトの破棄を予約する（スタブでは例外）。
        // 引数: obj — 破棄対象。t — 遅延秒数。
        public static void Destroy(Object obj, float t = 0.0f) => throw new System.NotSupportedException();

        // 処理: 指定したオブジェクトをシーン切り替え後も残すように設定する（スタブでは例外）。
        // 引数: target — 対象のオブジェクト。
        public static void DontDestroyOnLoad(Object target) => throw new System.NotSupportedException();

        // 処理: オブジェクトを即座に破棄する（スタブでは例外）。
        // 引数: obj — 破棄対象。allowDestroyingAssets — 資産の破棄を許可するか。
        public static void DestroyImmediate(Object obj, bool allowDestroyingAssets = false) => throw new System.NotSupportedException();

        // 処理: インスタンスごとに固有の ID を返す。
        public int GetInstanceID() => throw new System.NotSupportedException();

        // 処理: 型 T のオブジェクトを 1 つ探して返す。
        // 戻り値: 見つからない場合は null。
        public static T FindFirstObjectByType<T>() where T : Object => throw new System.NotSupportedException();
    }

    // 責務: GameObject に付くコンポーネントの基底型を表す。
    public class Component : Object
    {
        // 処理: このコンポーネントが付いている GameObject を取得する。
        public GameObject gameObject { get; }

        // 処理: このコンポーネントの Transform を取得する。
        public Transform transform { get; }

        // 処理: 自身と親をたどって型 T のコンポーネントを 1 つ取得する。
        public T GetComponentInParent<T>() => throw new System.NotSupportedException();

        // 処理: 同じ GameObject 上の型 T のコンポーネントを取得する。
        // 戻り値: 見つからない場合は null。
        public T GetComponent<T>() => throw new System.NotSupportedException();

        // 処理: 自身と子孫から型 T のコンポーネントを 1 つ取得する。
        public T GetComponentInChildren<T>() => throw new System.NotSupportedException();

        // 処理: 自身と子孫から型 T のコンポーネントをすべて取得する。
        public T[] GetComponentsInChildren<T>() => throw new System.NotSupportedException();
    }

    // 責務: 有効・無効を切り替えられるコンポーネントの基底型を表す。
    public class Behaviour : Component
    {
        // 処理: 有効かどうかを取得・設定する。
        public bool enabled { get; set; }

        // 処理: 自身と親 GameObject が有効かどうかを取得する。
        public bool isActiveAndEnabled { get; }
    }

    // 責務: ゲームスクリプトの基底型を表す。
    // 補足: Awake や Update などのメッセージ関数は本物と同じく基底に宣言しない。
    public class MonoBehaviour : Behaviour
    {
    }

    // 責務: シーン上のオブジェクトを表す。
    public sealed class GameObject : Object
    {
        // 処理: 名前を指定して GameObject を作る。
        // 引数: name — 名前。
        public GameObject(string name) => throw new System.NotSupportedException();

        // 処理: GameObject を作る（名前なし）。
        public GameObject() => throw new System.NotSupportedException();

        // 処理: この GameObject の Transform を取得する。
        public Transform transform { get; }

        // 処理: 有効かどうかを取得する。
        public bool activeSelf { get; }

        // 処理: 親を含めて有効かどうかを取得する。
        public bool activeInHierarchy { get; }

        // 処理: 有効・無効を設定する。
        // 引数: value — 設定値。
        public void SetActive(bool value) => throw new System.NotSupportedException();

        // 処理: 型 T のコンポーネントを追加する。
        // 戻り値: 追加したコンポーネント。
        public T AddComponent<T>() where T : Component => throw new System.NotSupportedException();

        // 処理: 型 T のコンポーネントを取得する。
        public T GetComponent<T>() => throw new System.NotSupportedException();
    }

    // 責務: 位置・回転・拡大率を表す。
    public class Transform : Component
    {
        // 処理: ワールド座標の位置を取得・設定する。
        public Vector3 position { get; set; }

        // 処理: 親基準のローカル位置を取得・設定する。
        public Vector3 localPosition { get; set; }

        // 処理: ローカル拡大率を取得・設定する。
        public Vector3 localScale { get; set; }

        // 処理: ワールド座標の回転を取得・設定する。
        public Quaternion rotation { get; set; }

        // 処理: 親を変更する。
        // 引数: parent — 新しい親。
        public void SetParent(Transform parent) => throw new System.NotSupportedException();

        // 処理: 親を変更し、必要ならワールド座標の位置を保つ。
        // 引数: parent — 新しい親。worldPositionStays — ワールド座標を保つか。
        public void SetParent(Transform parent, bool worldPositionStays) => throw new System.NotSupportedException();

        // 処理: 指定した Transform の子孫かどうかを返す。
        // 引数: parent — 親候補。
        public bool IsChildOf(Transform parent) => throw new System.NotSupportedException();
    }

    // 責務: データ資産として使う ScriptableObject の基底型を表す。
    public class ScriptableObject : Object
    {
        // 処理: 型 T の ScriptableObject をメモリ上に作る。
        // 戻り値: 作成されたインスタンス。
        public static T CreateInstance<T>() where T : ScriptableObject => throw new System.NotSupportedException();
    }

    // 責務: 描画コンポーネントの基底型を表す。
    public class Renderer : Component
    {
    }

    // 責務: スプライトを描画するコンポーネントを表す。
    public sealed class SpriteRenderer : Renderer
    {
        // 処理: 描画するスプライトを取得・設定する。
        public Sprite sprite { get; set; }

        // 処理: 描画色を取得・設定する。
        public Color color { get; set; }

        // 処理: 描画順序を取得・設定する。
        public int sortingOrder { get; set; }

        // 処理: 左右反転を取得・設定する。
        public bool flipX { get; set; }
    }

    // 責務: 音声データ（効果音）を表す。
    public sealed class AudioClip : Object
    {
        // 処理: サンプル数・チャンネル数・周波数を指定して空の音声データを作る。
        // 引数: name — 名前。lengthSamples — サンプル数。channels — チャンネル数。frequency — サンプルレート。stream — ストリーミングするか。
        // 戻り値: 作成された音声データ。
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream)
            => throw new System.NotSupportedException();

        // 処理: サンプル値を書き込む。
        // 引数: data — 書き込むサンプル値の配列。offsetSamples — 書き込み開始位置。
        public bool SetData(float[] data, int offsetSamples) => throw new System.NotSupportedException();
    }

    // 責務: 音を受け取る側のコンポーネントを表す。
    public sealed class AudioListener : Behaviour
    {
    }

    // 責務: 音声データを再生するコンポーネントを表す。
    public sealed class AudioSource : Behaviour
    {
        // 処理: 有効になった時に自動再生するかを取得・設定する。
        public bool playOnAwake { get; set; }

        // 処理: 3D 音響の度合い（0 で 2D）を取得・設定する。
        public float spatialBlend { get; set; }

        // 処理: 音声データを 1 回だけ再生する。
        // 引数: clip — 再生する音声データ。volumeScale — 音量（0〜1）。
        public void PlayOneShot(AudioClip clip, float volumeScale) => throw new System.NotSupportedException();
    }

    // 責務: 2D 衝突判定の基底型を表す。
    public class Collider2D : Behaviour
    {
        // 処理: トリガーかどうかを取得・設定する。
        public bool isTrigger { get; set; }
    }

    // 責務: 箱形の 2D 衝突判定を表す。
    public sealed class BoxCollider2D : Collider2D
    {
    }

    // 責務: 描画視点となるカメラを表す。
    public sealed class Camera : Behaviour
    {
        // 処理: 正射影かどうかを取得・設定する。
        public bool orthographic { get; set; }

        // 処理: 正射影の半分の高さを取得・設定する。
        public float orthographicSize { get; set; }

        // 処理: 背景色を取得・設定する。
        public Color backgroundColor { get; set; }
    }

    // 責務: テクスチャの基底型を表す。
    public class Texture : Object
    {
        // 処理: 幅をピクセル単位で取得する。
        public int width { get; }

        // 処理: 高さをピクセル単位で取得する。
        public int height { get; }
    }

    // 責務: 2D テクスチャを表す。
    public class Texture2D : Texture
    {
        // 処理: 幅と高さを指定してテクスチャを作る。
        // 引数: width — 幅。height — 高さ。
        public Texture2D(int width, int height) => throw new System.NotSupportedException();

        // 処理: 白一色の共有テクスチャを取得する。
        public static Texture2D whiteTexture { get; }

        // 処理: 指定座標の色を設定する（反映には Apply が必要）。
        // 引数: x — X 座標。y — Y 座標。color — 設定する色。
        public void SetPixel(int x, int y, Color color) => throw new System.NotSupportedException();

        // 処理: SetPixel などの変更をテクスチャへ反映する。
        public void Apply() => throw new System.NotSupportedException();
    }

    // 責務: テクスチャから切り出した 2D スプライトを表す。
    public class Sprite : Object
    {
        // 処理: テクスチャの一部からスプライトを作る。
        // 引数: texture — 元テクスチャ。rect — 切り出し範囲。pivot — 中心位置（0〜1）。pixelsPerUnit — 単位あたりのピクセル数。
        // 戻り値: 作成したスプライト。
        public static Sprite Create(Texture2D texture, Rect rect, Vector2 pivot, float pixelsPerUnit)
            => throw new System.NotSupportedException();
    }

    // 責務: テキストとして読み込んだ資産を表す。
    public class TextAsset : Object
    {
        // 処理: 資産の本文を取得する。
        public string text { get; }
    }
}
