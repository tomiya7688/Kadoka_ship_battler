# 開発者ツールの設計

## 要約

開発者ツールは、ゲーム本体とは分けます。ゲーム本体（`Scripts/Runtime`）は開発者ツールを参照しません。開発者ツールは Editor 専用の `KadokaShipBattler.DevTools` にまとめ、キャラクター登録では Rust の `pixel-cli` を外部プロセスとして呼びます。

## 分け方

- ゲーム本体: `Assets/KadokaShipBattler/Scripts/Runtime`。開発者ツールの名前空間を使いません。
- 開発者ツール: `Assets/KadokaShipBattler/Scripts/DevTools`。Editor 専用です。純粋な検証と変換は Editor の画面に依存させず、CI で検査します。
- 分離の検査: `tools/check_devtools_separation.py` が、ゲーム本体のasmdefと名前空間の参照を確かめます。

## キャラクター登録の流れ

1. 画面（`Tools > KadokaShipBattler > 開発者ツール > キャラクター登録`）に番号・名前・見た目・生態・格子ファイルを入力します。
2. `CharacterRegistrationRequest` が入力を検証します（番号1以上、名前1〜12字、見た目1〜40字、生態60〜140字、タブと改行は不可）。
3. `PixelGridParser` が格子（`.` は透明、`#RRGGBB` は色、正方形）を batch JSON に変換します。
4. `PixelCliPlan` の3手順を `pixel-cli` で実行します。作品の作成、一括描画、PNG書き出し（128px）です。
5. 名簿（`Docs/character_roster.tsv`）と画像（`Docs/CharacterArt/NNN.png`）に追加します。番号か名前が重なれば何も書きません。

## pixel-cli の準備

`pixel-cli` は Dot Editor リポジトリの Rust ワークスペースでビルドします。

```bash
cargo build --release --manifest-path rust/Cargo.toml -p hyper-dot-cli
```

画面の「pixel-cli の場所を選ぶ」で、ビルドした `rust/target/release/pixel-cli` を選びます。場所は EditorPrefs に保存します。

## 参考資料の置き場

既存の図鑑や参考画像は、リポジトリ直下の `reference/` に置きます。このフォルダは `.gitignore` で除外し、コミットしません。第三者の著作物を取得して使うことは、この設計の対象外です。

## 未確認

- Unity の Editor 画面（`CharacterRegistrationWindow`）は、Unity を動かせないためコンパイルと動作を確かめていません。純粋な検証と変換は CI で確かめています。
