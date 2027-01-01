using UnityEngine;

namespace KadokaShipBattler.Characters
{
    /*
    {
      "責務": { "CrewSpriteView": "モンスター番号から船員の画像を読み、SpriteRendererへ適用する" },
      "フィールド": {
        "MinMonsterNumber": "設定できる最小の番号（1）",
        "MaxMonsterNumber": "設定できる最大の番号（100）",
        "ResourceFolder": "Resources内の画像フォルダのパス（Monsters/）"
      },
      "処理": ["番号を検証する", "Resourcesから画像を読む", "SpriteRendererの画像・色・向きを設定する"],
      "補足": [
        "画像は Assets/KadokaShipBattler/Resources/Monsters/001.png 〜 100.png を想定する",
        "読めない場合は何も変更しない（呼び出し側が既存の見た目を保てる）",
        "状態を持たない static クラスなので、インスタンスは作らない"
      ]
    }
    */
    public static class CrewSpriteView
    {
        // 番号付き画像の最小と最大（Monsters/001 〜 100）
        public const int MinMonsterNumber = 1;
        public const int MaxMonsterNumber = 100;

        // Resources 内のフォルダ名（拡張子と番号の桁数は同期スクリプトの規則に従う）
        private const string ResourceFolder = "Monsters/";

        /*
        {
          "責務": { "Apply": "モンスター番号の画像をSpriteRendererへ設定し、色を白にする" },
          "処理": [
            "対象とSpriteRendererと番号を検証する",
            "Resources.Load<Sprite>で画像を読む",
            "画像が読めたら、SpriteRendererの画像・色(白)・左右反転を設定する"
          ],
          "引数": {
            "target": "SpriteRendererを持つGameObject",
            "monsterNumber": "モンスター番号（1〜100）",
            "flipX": "trueなら左右を反転する（省略時は反転しない）"
          },
          "戻り値": { "applied": "画像を適用できたらtrue。対象・番号・画像のいずれかが不正なら何も変えずfalse" },
          "副作用": { "target のSpriteRenderer": "sprite・color・flipXを書き換える（失敗時は変更しない）" },
          "エラー": { "不正な入力": "target が null、番号が範囲外、SpriteRenderer が無い、画像が読めない場合は false を返す" }
        }
        */
        public static bool Apply(GameObject target, int monsterNumber, bool flipX = false)
        {
            // 対象が無い、または番号が範囲外なら何もしない
            if (target == null || !IsValidNumber(monsterNumber))
            {
                return false;
            }

            // 描画部品が無い対象には画像を置けないため何もしない
            var spriteRenderer = target.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                return false;
            }

            // 画像が読めなければ既存の見た目を残す
            var sprite = LoadSprite(monsterNumber);
            if (sprite == null)
            {
                return false;
            }

            // 画像の色は白にして、画像本来の色をそのまま出す
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = Color.white;
            spriteRenderer.flipX = flipX;
            return true;
        }

        /*
        {
          "責務": { "SetFlipX": "表示中の船員の左右の向きだけを切り替える" },
          "処理": ["対象のSpriteRendererを探す", "見つかればflipXを設定する"],
          "引数": {
            "target": "SpriteRendererを持つGameObject",
            "flipX": "trueなら左右を反転する"
          },
          "戻り値": { "changed": "向きを変えられたらtrue。対象またはSpriteRendererが無いとfalse" },
          "副作用": { "target のSpriteRenderer": "flipXだけを書き換える" }
        }
        */
        public static bool SetFlipX(GameObject target, bool flipX)
        {
            // 対象が無ければ何もしない
            if (target == null)
            {
                return false;
            }

            // 描画部品が無ければ向きを変えられない
            var spriteRenderer = target.GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                return false;
            }

            spriteRenderer.flipX = flipX;
            return true;
        }

        /*
        {
          "責務": { "IsValidNumber": "モンスター番号が1〜100の範囲か判定する" },
          "処理": ["最小と最大の範囲に入るか比べる"],
          "引数": { "monsterNumber": "判定するモンスター番号" },
          "戻り値": { "valid": "範囲内ならtrue" }
        }
        */
        private static bool IsValidNumber(int monsterNumber)
        {
            return monsterNumber >= MinMonsterNumber && monsterNumber <= MaxMonsterNumber;
        }

        /*
        {
          "責務": { "LoadSprite": "モンスター番号に対応する画像をResourcesから読む" },
          "処理": ["番号を3桁の文字列にする", "Resources.Load<Sprite>でパスを指定して読む"],
          "引数": { "monsterNumber": "読み込むモンスター番号（1〜100）" },
          "戻り値": { "sprite": "読めた画像。無ければnull" }
        }
        */
        private static Sprite LoadSprite(int monsterNumber)
        {
            // 同期スクリプトの命名（001, 002, ...）に合わせて3桁にする
            var path = ResourceFolder + monsterNumber.ToString("D3");
            return Resources.Load<Sprite>(path);
        }
    }
}
