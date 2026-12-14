using System;
using UnityEngine;

namespace KadokaShipBattler.AI
{
    /* {
        責務: 行動ごとの補正値をデータで持つ、標準のAction Providerです。指定しない行動は中立の1を返します。
        前提: 補正値は有限の0から4。範囲外は方針側で中立として扱われます。
    } */
    [CreateAssetMenu(menuName = "Kadoka Ship Battler/Action Weight Provider", fileName = "ActionWeightProvider")]
    public sealed class ActionWeightProviderAsset : ScriptableObject, IAiPolicyActionProvider
    {
        [Serializable]
        public struct Entry
        {
            public AiActionType action;
            [Range(0f, 4f)] public float weight;
        }

        [SerializeField] private Entry[] weights = new Entry[0];

        /* { 処理: 補正値の一覧を設定します。 } */
        public void SetWeights(Entry[] entries) => weights = entries ?? new Entry[0];

        /* { 処理: 指定行動の補正値を返します。未指定は1です。 } */
        public float GetWeight(AiActionType action)
        {
            foreach (var entry in weights)
                if (entry.action == action) return entry.weight;
            return 1f;
        }
    }
}
