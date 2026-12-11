using System;

namespace KadokaShipBattler.Core
{
    /* { 責務: 弾の行動要求の種類。人間操作とAIが同じ種類を使います。 } */
    public enum AmmoActionKind
    {
        Pickup,
        Load,
        Fire,
        Cancel
    }

    /* { 責務: 要求が拒否された理由。成功時はNoneです。 } */
    public enum AmmoActionFailure
    {
        None,
        InvalidRequest,
        ActorDown,
        NotCapable,
        CannotPickup,
        NothingCarried,
        WrongSide,
        CannonOccupied,
        CannotLoad,
        NothingLoaded,
        InvalidTarget
    }

    /* {
        責務: 船内の弾の行動要求です。人間のUI入力もAIの判断も、この同じ型を作って送ります。
        フィールド: Kind=種類、Actor=行動する船員、Ammo=拾う弾（Pickupのみ）、Cannon=対象の砲台（Load/Fire）、Owner/Target=Fireの自船と敵船。
    } */
    public readonly struct AmmoActionRequest
    {
        public AmmoActionKind Kind { get; }
        public AmmoActor Actor { get; }
        public IAmmo Ammo { get; }
        public CannonState Cannon { get; }
        public ShipBattleState Owner { get; }
        public ShipBattleState Target { get; }

        private AmmoActionRequest(AmmoActionKind kind, AmmoActor actor, IAmmo ammo, CannonState cannon, ShipBattleState owner, ShipBattleState target)
        {
            Kind = kind;
            Actor = actor;
            Ammo = ammo;
            Cannon = cannon;
            Owner = owner;
            Target = target;
        }

        /* { 処理: 拾う要求を作ります。 } */
        public static AmmoActionRequest Pickup(AmmoActor actor, IAmmo ammo) => new(AmmoActionKind.Pickup, actor, ammo, null, null, null);

        /* { 処理: 運んでいる弾を砲台へ装填する要求を作ります。ownerは砲台を持つ自船です。 } */
        public static AmmoActionRequest Load(AmmoActor actor, CannonState cannon, ShipBattleState owner) => new(AmmoActionKind.Load, actor, null, cannon, owner, null);

        /* { 処理: 装填済みの砲台から敵船へ発射する要求を作ります。 } */
        public static AmmoActionRequest Fire(AmmoActor actor, CannonState cannon, ShipBattleState owner, ShipBattleState target) => new(AmmoActionKind.Fire, actor, null, cannon, owner, target);

        /* { 処理: 運んでいる弾を山札へ戻す要求を作ります。 } */
        public static AmmoActionRequest Cancel(AmmoActor actor) => new(AmmoActionKind.Cancel, actor, null, null, null, null);
    }

    /* { 責務: 要求の結果です。成功か、拒否された理由を持ちます。 } */
    public readonly struct AmmoActionResult
    {
        public bool Succeeded => Failure == AmmoActionFailure.None;
        public AmmoActionFailure Failure { get; }
        // 発射に成功したときだけ、発射された弾が入ります。
        public IAmmo Launched { get; }

        public AmmoActionResult(AmmoActionFailure failure, IAmmo launched = null)
        {
            Failure = failure;
            Launched = launched;
        }
    }

    /* {
        責務: 弾を運ぶ船員の状態です。所属・生存・運搬能力・所持弾を1か所に持ちます。
        フィールド: Side=所属、IsAlive=行動できるか、CanCarry=運搬能力、Inventory=所持弾。
    } */
    public sealed class AmmoActor
    {
        public TeamSide Side { get; }
        public bool IsAlive { get; private set; } = true;
        public bool CanCarry { get; }
        public AmmoCarryState Inventory { get; }

        public AmmoActor(TeamSide side, bool canCarry, AmmoCarryState inventory, bool isAlive = true)
        {
            IsAlive = isAlive;
            Side = side;
            CanCarry = canCarry;
            Inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        /* { 処理: 戦闘不能にします。運んでいた弾は山札へ戻します。 } */
        public void Down()
        {
            if (!IsAlive) return;
            IsAlive = false;
            Inventory.Clear();
        }

        /* { 処理: 復帰させます。 } */
        public void Revive() => IsAlive = true;
    }

    /* {
        責務: 弾の拾う・装填・発射・取り消しを判定し、状態を更新する唯一の入口です。人間操作もAIも同じ要求をここへ渡します。
        前提: 判定規則の例外（能力違反、二重装填、戦闘不能、資源不足）はここに集め、呼び出し側に複製しません。純粋な計算で、割り当ては結果の構造体だけです。
    } */
    public static class AmmoActionProcessor
    {
        /* { 処理: 要求を判定して実行します。引数: 要求。戻り値: 成功か拒否理由。副作用: 成功時だけ所持弾・砲台・船の状態が変わります。 } */
        public static AmmoActionResult Execute(AmmoActionRequest request)
        {
            var actor = request.Actor;
            if (actor == null) return Fail(AmmoActionFailure.InvalidRequest);
            if (!actor.IsAlive) return Fail(AmmoActionFailure.ActorDown);
            switch (request.Kind)
            {
                case AmmoActionKind.Pickup: return Pickup(request, actor);
                case AmmoActionKind.Load: return Load(request, actor);
                case AmmoActionKind.Fire: return Fire(request, actor);
                case AmmoActionKind.Cancel: return Cancel(actor);
                default: return Fail(AmmoActionFailure.InvalidRequest);
            }
        }

        private static AmmoActionResult Pickup(AmmoActionRequest request, AmmoActor actor)
        {
            if (request.Ammo == null) return Fail(AmmoActionFailure.InvalidRequest);
            if (!actor.CanCarry) return Fail(AmmoActionFailure.NotCapable);
            return actor.Inventory.TryPickup(request.Ammo, actor.CanCarry) ? new AmmoActionResult(AmmoActionFailure.None) : Fail(AmmoActionFailure.CannotPickup);
        }

        private static AmmoActionResult Load(AmmoActionRequest request, AmmoActor actor)
        {
            if (request.Cannon == null || request.Owner == null) return Fail(AmmoActionFailure.InvalidRequest);
            if (actor.Inventory.CarriedAmmo == null) return Fail(AmmoActionFailure.NothingCarried);
            if (request.Owner.TeamSide != actor.Side || request.Owner.IsDestroyed) return Fail(AmmoActionFailure.WrongSide);
            if (request.Cannon.LoadedAmmo != null) return Fail(AmmoActionFailure.CannonOccupied);
            return request.Cannon.TryLoadFrom(actor.Inventory, request.Owner, actor.Side) ? new AmmoActionResult(AmmoActionFailure.None) : Fail(AmmoActionFailure.CannotLoad);
        }

        /* { "責務": "発射要求を判定し、砲台から弾を取り外して返します。", "処理": "要求の不備・陣営・装填の有無を順に確かめ、砲台のDetachで弾を外します。ダメージと山札への返却は着弾側が行い、ここでは与えません。", "引数": ["request: 発射要求", "actor: 行動する船員"], "戻り値": ["成功なら取り外した弾を含む結果、拒否なら理由"] } */
        private static AmmoActionResult Fire(AmmoActionRequest request, AmmoActor actor)
        {
            if (request.Cannon == null || request.Owner == null || request.Target == null) return Fail(AmmoActionFailure.InvalidRequest);
            if (request.Owner.TeamSide != actor.Side) return Fail(AmmoActionFailure.WrongSide);
            if (request.Cannon.LoadedAmmo == null) return Fail(AmmoActionFailure.NothingLoaded);
            var ammo = request.Cannon.Detach(request.Owner, request.Target);
            return ammo != null ? new AmmoActionResult(AmmoActionFailure.None, ammo) : Fail(AmmoActionFailure.InvalidTarget);
        }

        private static AmmoActionResult Cancel(AmmoActor actor)
        {
            if (actor.Inventory.CarriedAmmo == null) return Fail(AmmoActionFailure.NothingCarried);
            actor.Inventory.Clear();
            return new AmmoActionResult(AmmoActionFailure.None);
        }

        private static AmmoActionResult Fail(AmmoActionFailure failure) => new(failure);
    }
}
