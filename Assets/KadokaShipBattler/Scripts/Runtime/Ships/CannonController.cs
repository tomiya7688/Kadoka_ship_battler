using KadokaShipBattler.Ammo;
using KadokaShipBattler.Characters;
using UnityEngine;
using KadokaShipBattler.Core;

namespace KadokaShipBattler.Ships
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CannonController : MonoBehaviour
    {
        [SerializeField] private ShipController ownerShip;
        [SerializeField] private ShipController targetShip;
        // 砲台ごとの弾道。Directはほぼ直線、Arcは山なりに飛びます。
        [SerializeField] private ProjectileTrajectoryKind trajectoryKind = ProjectileTrajectoryKind.Direct;
        private readonly CannonState state = new CannonState();
        private CrewMember loadedCharacter;

        public IAmmo LoadedRound => state.LoadedAmmo;
        public AmmoDefinition LoadedAmmo => (state.LoadedAmmo is AmmoDeckRound round ? round.Definition : state.LoadedAmmo) as AmmoDefinition;
        public bool IsLoaded => state.LoadedAmmo != null || loadedCharacter != null;
        public CrewMember LoadedCharacter => loadedCharacter;
        public ProjectileTrajectoryKind TrajectoryKind { get => trajectoryKind; set => trajectoryKind = value; }
        public ShipController OwnerShip => ownerShip != null ? ownerShip : ownerShip = GetComponentInParent<ShipController>();

        private void Awake()
        {
            if (ownerShip == null)
                ownerShip = GetComponentInParent<ShipController>();
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        public void Initialize(ShipController owner, ShipController target)
        {
            ownerShip = owner;
            targetShip = target;
        }

        public bool TryLoadFrom(CrewAmmoInventory inventory)
        {
            if (inventory == null || OwnerShip == null || loadedCharacter != null) return false;
            // 装填の判定は、人間操作もAIも共通の行動要求の入口で行います。
            var crew = inventory.GetComponent<CrewMember>();
            var actor = new AmmoActor(inventory.TeamSide, crew != null && crew.Can(CharacterCapability.CarryAmmo), inventory.State, crew == null || crew.IsAlive);
            return AmmoActionProcessor.Execute(AmmoActionRequest.Load(actor, state, OwnerShip.BattleState)).Succeeded;
        }

        /* { "責務": "船員を弾として装填します。", "処理": "同じ陣営の生存した船員を空の砲台へ入れ、操作を止めて戦闘不能の通知を受けます。", "引数": ["passenger: 装填する船員"], "戻り値": ["装填できたらtrue"] } */
        public bool TryLoadCharacter(CrewMember passenger)
        {
            if (passenger == null || OwnerShip == null || IsLoaded || !passenger.IsAlive || passenger.TeamSide != OwnerShip.TeamSide)
                return false;
            // 弾としての硬さが不正な船員は、発射時に失われないよう装填しません。
            var hardness = passenger.Definition.ProjectileHardness;
            if (hardness < 1) return false;
            // 砲台の中では行動せず、発射まで待ちます。
            loadedCharacter = passenger;
            passenger.Downed += ReleasePassenger;
            var controller = passenger.GetComponent<PlayerCrewController>();
            if (controller != null) controller.enabled = false;
            passenger.transform.position = transform.position;
            return true;
        }

        /* { "責務": "装填した船員を敵船へ発射します。", "処理": "敵船が指定された場合だけ砲台から外し、飛翔体にします。", "引数": ["target: 発射先の船"], "戻り値": ["発射できたらtrue"] } */
        private bool FireCharacterAt(ShipController target)
        {
            // 目標がない、または味方の船なら砲台に留めたままにします。
            if (target == null || OwnerShip == null || target.TeamSide == OwnerShip.TeamSide) return false;
            var passenger = loadedCharacter;
            ReleasePassenger(passenger);
            return CharacterProjectile.Launch(passenger, transform.position, target, null, trajectoryKind) != null;
        }

        /* { "責務": "装填した船員を砲台から外します。", "処理": "戦闘不能の通知を解除し、装填中の参照を消します。復帰した船員は装填対象に残りません。", "引数": ["passenger: 外す船員"], "戻り値": [] } */
        private void ReleasePassenger(CrewMember passenger)
        {
            if (passenger == null || passenger != loadedCharacter) return;
            passenger.Downed -= ReleasePassenger;
            loadedCharacter = null;
        }

        /* { "責務": "装填した弾を敵船へ発射します。", "処理": "船員が装填されていればその発射へ回します。通常砲弾は共通の行動要求の入口で取り外し、飛翔体にします。ダメージは着弾したときにだけ与えます。飛翔体を作れなければ弾を山札へ戻します。", "引数": ["target: 発射先の船"], "戻り値": ["発射できたらtrue"] } */
        public bool FireAt(ShipController target)
        {
            if (loadedCharacter != null) return FireCharacterAt(target);
            if (OwnerShip == null || target == null) return false;
            // 発射の判定と弾の取り外しは、人間操作もAIも共通の処理器で行います。
            var actor = new AmmoActor(OwnerShip.TeamSide, true, new AmmoCarryState(), true);
            var result = AmmoActionProcessor.Execute(AmmoActionRequest.Fire(actor, state, OwnerShip.BattleState, target.BattleState));
            if (!result.Succeeded || result.Launched == null) return false;
            var projectile = AmmoProjectile.Launch(result.Launched, OwnerShip.TeamSide, target, transform.position, trajectoryKind);
            if (projectile != null) return true;
            // 飛翔体を作れなかった弾は消さずに山札へ戻します。
            if (result.Launched is ITrackedAmmo tracked) tracked.ReturnToDeck();
            return false;
        }

        public bool TryInteract(CrewMember crew, CrewAmmoInventory inventory)
        {
            if (crew == null || OwnerShip == null || crew.TeamSide != OwnerShip.TeamSide)
                return false;
            if (IsLoaded) return crew.Can(CharacterCapability.OperateCannon) && FireAt(targetShip);
            if (TryLoadFrom(inventory)) return true;
            // 直接操作中で弾を持たない船員は、自分自身を弾として装填します。AIの自動操作では装填しません。
            var controller = crew.GetComponent<PlayerCrewController>();
            return inventory != null && !inventory.HasAmmo && controller != null && controller.IsDirectlyControlled && TryLoadCharacter(crew);
        }
        /* { "責務": "砲台の破棄時に保持状態を片付けます。", "処理": "装填中の船員の通知を解除し、装填済みの弾を消します。", "引数": [], "戻り値": [] } */
        private void OnDestroy()
        {
            ReleasePassenger(loadedCharacter);
            state.Clear();
        }
    }
}
