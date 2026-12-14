using KadokaShipBattler.Characters;
using KadokaShipBattler.Core;
using UnityEngine;

namespace KadokaShipBattler.AI
{
    /* {
        責務: プレイヤーチームの方針状態をUnityの船員へ接続します。
        前提: 一つのBattlePrototypeに一つだけ作成します。敵の戦術は別の接続で実装します。
    } */
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AiPolicyPanel))]
    public sealed class CrewPolicyDirector : MonoBehaviour
    {
        private readonly AiPolicyState state = new();
        // 船員ごとに、登録で採用した固有方針を保持します。
        private readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.IReadOnlyList<AiPolicyProfile>> registeredCustomPolicies = new();
        public BattlePrototype Arena { get; private set; }
        public AiPolicyId TeamPolicy => state.TeamPolicy;

        /* { 処理: 同じGameObject上の戦闘を取得します。前提: BattlePrototypeの生成完了後に船員が登録します。 } */
        private void Awake() => Arena = GetComponent<BattlePrototype>();

        /* { "責務": "プレイヤー船員の能力と固有方針を登録します。", "処理": "方針状態へ登録し、成功したら採用した固有方針を保持します。", "引数": ["actor: 同じ戦闘のプレイヤー船員"], "戻り値": ["登録できたらtrue。所属違い、未初期化、重複はfalse"] } */
        public bool Register(PlayerCrewController actor)
        {
            // 他の戦闘や敵側の設定を混入させません。
            if (actor == null || Arena == null || actor.Arena != Arena || actor.TeamSide != TeamSide.Player) return false;
            var definition = actor.GetComponent<CrewMember>().Definition;
            if (definition == null) return false;
            var profiles = BuildCustomPolicies(definition);
            if (!state.Register(actor.GetInstanceID(), BuildAbilities(definition), profiles)) return false;
            registeredCustomPolicies[actor.GetInstanceID()] = profiles;
            return true;
        }

        /* { 処理: キャラ定義から、能力と許可された標準方針を作ります。戻り値: 個人方針の選択可否に使う能力。 } */
        public static CrewPolicyAbilities BuildAbilities(CharacterDefinition definition) =>
            new CrewPolicyAbilities(definition.Capabilities,
                definition.AttackMode != NormalAttackMode.None && definition.AttackDamage > 0,
                definition.CarryCapacity, definition.MaxCarryCount, definition.CanFly, definition.CanPhase,
                new System.Collections.Generic.List<AiPolicyId>(definition.AllowedPolicyIds));

        /* { "責務": "キャラ定義の固有方針を、純粋な方針の一覧へ変換します。", "処理": "不正な定義と重複キーは警告して除き、残りを定義順に返します。", "引数": ["definition: 変換元のキャラ定義"], "戻り値": ["固有方針（なければ空）"], "副作用": ["除いた定義を警告ログへ出します"] } */
        public static System.Collections.Generic.IReadOnlyList<AiPolicyProfile> BuildCustomPolicies(CharacterDefinition definition)
        {
            var profiles = new System.Collections.Generic.List<AiPolicyProfile>();
            var keys = new System.Collections.Generic.HashSet<string>(System.StringComparer.Ordinal);
            foreach (var custom in definition.CustomPolicies)
            {
                if (custom == null) continue;
                // 1件の不正な定義で、船員の登録全体が失敗しないようにします。
                try
                {
                    var profile = custom.ToProfile();
                    if (keys.Add(profile.Key)) profiles.Add(profile);
                    else Debug.LogWarning($"Duplicate custom policy key ignored: {definition.DisplayName}/{profile.Key}");
                }
                catch (System.ArgumentException error)
                {
                    Debug.LogWarning($"Invalid custom policy ignored: {definition.DisplayName}/{custom.key}: {error.Message}");
                }
            }
            return profiles;
        }

        /* { "責務": "登録できた固有方針を画面へ渡します。", "処理": "登録時に採用した方針だけを返し、除いた定義は含めません。", "引数": ["actor: 対象の船員"], "戻り値": ["固有方針。未登録の船員は空"] } */
        public System.Collections.Generic.IReadOnlyList<AiPolicyProfile> GetCustomPolicies(PlayerCrewController actor) =>
            actor != null && registeredCustomPolicies.TryGetValue(actor.GetInstanceID(), out var profiles)
                ? profiles
                : System.Array.Empty<AiPolicyProfile>();

        /* { "責務": "現在の個人方針を一意に識別します。", "処理": "固有方針は定義のキー、標準方針は列挙名を返します。", "引数": ["actor: 同じ戦闘の登録済み船員"], "戻り値": ["方針のキー"] } */
        public string GetIndividualPolicyKey(PlayerCrewController actor) => state.GetIndividualPolicyKey(actor.GetInstanceID());

        /* { 処理: 固有方針を設定します。戻り値: 定義に無い方針、能力不足、戦闘終了はfalseです。 } */
        public bool TrySetCustomPolicy(PlayerCrewController actor, string key)
        {
            if (!string.IsNullOrEmpty(GetCustomUnavailableReason(actor, key))) return false;
            return state.TrySetCustomPolicy(actor.GetInstanceID(), key);
        }

        /* { 処理: 固有方針の拒否理由を返します。戻り値: 選択可能なら空文字列です。 } */
        public string GetCustomUnavailableReason(PlayerCrewController actor, string key)
        {
            if (Arena == null || Arena.IsFinished) return "Battle finished";
            if (actor == null || actor.Arena != Arena || actor.TeamSide != TeamSide.Player) return "Player crew only";
            if (!actor.IsAvailable) return "Crew unavailable";
            return state.GetCustomUnavailableReason(actor.GetInstanceID(), key);
        }

        /* { 処理: 戦闘中の共通方針を変更します。戻り値: 戦闘終了や不正な指定はfalseです。 } */
        public bool TrySetTeamPolicy(AiPolicyId policyId)
        {
            // 操作対象が死亡しても、残る船員へのチーム指示は継続します。
            return Arena != null && !Arena.IsFinished && state.TrySetTeamPolicy(policyId);
        }

        /* { 処理: 生存中の所属船員の個人方針を変更します。戻り値: 設定不可時はfalseです。 } */
        public bool TrySetIndividualPolicy(PlayerCrewController actor, AiPolicyId policyId)
        {
            // 設定の可否はUIと外部呼出しで一致させます。
            if (GetUnavailableReason(actor, policyId).Length != 0) return false;
            return state.TrySetIndividualPolicy(actor.GetInstanceID(), policyId);
        }

        /* { 処理: 画面と設定APIで共有する拒否理由を返します。戻り値: 選択可能なら空文字列です。 } */
        public string GetUnavailableReason(PlayerCrewController actor, AiPolicyId policyId)
        {
            // 戦闘の状態と所属を先に確認します。
            if (Arena == null || Arena.IsFinished) return "Battle finished";
            if (actor == null || actor.Arena != Arena || actor.TeamSide != TeamSide.Player) return "Player crew only";
            if (!actor.IsAvailable) return "Crew unavailable";
            return state.GetUnavailableReason(actor.GetInstanceID(), policyId);
        }

        /* { 処理: 登録船員の個人設定を取得します。前提: 同じ戦闘の登録済み船員です。 } */
        public AiPolicyId GetIndividualPolicy(PlayerCrewController actor) => state.GetIndividualPolicy(actor.GetInstanceID());

        /* { 処理: 登録船員に対する方針と戦況の重みを取得します。前提: 侵入の有無は本人または味方の新しい観測で求めます。 } */
        public float GetWeight(PlayerCrewController actor, AiActionType action, float hullFraction, bool hasObservedInvader) =>
            state.GetWeight(actor.GetInstanceID(), action, hullFraction, hasObservedInvader);
    }
}
