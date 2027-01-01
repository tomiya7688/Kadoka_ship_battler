// Unity の属性（SerializeField・Header・Range・Min・RequireComponent・DisallowMultipleComponent・CreateAssetMenu）のスタブ。
// 名前・対象（AttributeUsage）・コンストラクタのシグネチャは本物の Unity に合わせる。
using System;

namespace UnityEngine
{
    // 責務: private なフィールドをインスペクターに表示させる属性を表す。
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    public sealed class SerializeField : Attribute
    {
    }

    // 責務: インスペクターでフィールドの上に見出しを表示する属性を表す。
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
    public sealed class HeaderAttribute : PropertyAttribute
    {
        // 処理: 見出しの文字列。
        public string header;

        // 処理: 見出しを指定して属性を作る。
        // 引数: header — 表示する見出し。
        public HeaderAttribute(string header) => throw new NotSupportedException();
    }

    // 責務: インスペクター用の属性の基底型を表す。
    public abstract class PropertyAttribute : Attribute
    {
    }

    // 責務: 数値フィールドの範囲をインスペクターで制限する属性を表す。
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    public sealed class RangeAttribute : PropertyAttribute
    {
        // 処理: 下限。
        public float min;

        // 処理: 上限。
        public float max;

        // 処理: 範囲を指定して属性を作る。
        // 引数: min — 下限。max — 上限。
        public RangeAttribute(float min, float max) => throw new NotSupportedException();
    }

    // 責務: 数値フィールドの下限をインスペクターで制限する属性を表す。
    [AttributeUsage(AttributeTargets.Field, Inherited = true)]
    public sealed class MinAttribute : PropertyAttribute
    {
        // 処理: 下限の値。
        public float min;

        // 処理: 下限を指定して属性を作る。
        // 引数: min — 下限。
        public MinAttribute(float min) => throw new NotSupportedException();
    }

    // 責務: 同じ GameObject に必要なコンポーネントを宣言する属性を表す。
    [AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = true)]
    public sealed class RequireComponent : Attribute
    {
        // 処理: 1 つの必須コンポーネントを指定して属性を作る。
        // 引数: requiredComponent — 必須の型。
        public RequireComponent(Type requiredComponent) => throw new NotSupportedException();

        // 処理: 2 つの必須コンポーネントを指定して属性を作る。
        // 引数: requiredComponent — 必須の型。requiredComponent2 — 必須の型。
        public RequireComponent(Type requiredComponent, Type requiredComponent2) => throw new NotSupportedException();

        // 処理: 3 つの必須コンポーネントを指定して属性を作る。
        // 引数: requiredComponent — 必須の型。requiredComponent2 — 必須の型。requiredComponent3 — 必須の型。
        public RequireComponent(Type requiredComponent, Type requiredComponent2, Type requiredComponent3)
            => throw new NotSupportedException();
    }

    // 責務: 同じ GameObject に同じ型のコンポーネントを複数付けないことを宣言する属性を表す。
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class DisallowMultipleComponent : Attribute
    {
    }

    // 責務: 読み込み時に静的メソッドを自動実行する契機を表す。
    public enum RuntimeInitializeLoadType
    {
        // 処理: 最初のシーンを読み込む前に実行する。
        BeforeSceneLoad = 0,

        // 処理: 最初のシーンを読み込んだ後に実行する。
        AfterSceneLoad = 1,

        // 処理: アセンブリ読み込み後に実行する。
        AfterAssembliesLoaded = 2,

        // 処理: スプラッシュ画面の前に実行する。
        BeforeSplashScreen = 4,

        // 処理: サブシステムの登録時に実行する。
        SubsystemRegistration = 5,
    }

    // 責務: 静的メソッドを読み込み時に自動実行することを宣言する属性を表す。
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        // 処理: 既定の契機（AfterSceneLoad）で属性を作る。
        public RuntimeInitializeOnLoadMethodAttribute() => throw new NotSupportedException();

        // 処理: 実行する契機を指定して属性を作る。
        // 引数: loadType — 実行する契機。
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) => throw new NotSupportedException();
    }

    // 責務: ScriptableObject の資産作成メニューを宣言する属性を表す。
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class CreateAssetMenuAttribute : Attribute
    {
        // 処理: 作成時の既定ファイル名。
        public string fileName;

        // 処理: メニューに表示するパス。
        public string menuName;

        // 処理: メニュー内の並び順。
        public int order;
    }
}
