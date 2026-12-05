using System;
using KadokaShipBattler.Characters;
using UnityEngine;

namespace KadokaShipBattler.AI
{
    /* {
        責務: キャラクター固有方針の定義データです。キー・表示名・必要能力・行動別補正（Action Provider）を持ちます。
        前提: AIコードにキャラ名の分岐を置かず、このデータとProviderだけで固有方針を追加します。能力制限は解除しません。
        フィールド: key=キャラ内で一意のキー、displayName=表示名、requiredCapabilities=必要能力、requiresAttack/requiresMobility=攻撃・特殊移動の必要、provider=行動別補正の提供元。
    } */
    [Serializable]
    public sealed class CharacterCustomPolicy
    {
        public string key;
        public string displayName;
        public CharacterCapability requiredCapabilities;
        public bool requiresAttack;
        public bool requiresMobility;
        public ActionWeightProviderAsset provider;

        /* { "責務": "固有方針の定義を純粋な方針へ変換します。", "処理": "定義の値と補正の提供元を渡します。", "引数": [], "戻り値": ["固有方針"], "エラー": ["キー・表示名・providerが不正ならArgumentException"] } */
        public AiPolicyProfile ToProfile() =>
            // Unity上で未設定・破棄済みのアセットは、nullとして渡して拒否させます。
            AiPolicyProfile.CreateCustom(key, displayName, provider != null ? provider : null, requiredCapabilities, requiresAttack, requiresMobility);
    }
}
