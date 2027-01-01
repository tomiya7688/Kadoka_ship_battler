using KadokaShipBattler.Ammo;
using KadokaShipBattler.Ships;
using UnityEngine;

namespace KadokaShipBattler.Characters
{
    /* {
        責務: 砲台から発射されたキャラクターを、飛行中の弾として動かし、弾同士の衝突と敵船への着地を処理します。
        前提: 発射中の船員は行動不能にし、着地したら船員として行動へ復帰させます。撃ち落とされた船員は戦闘不能になります。
        計算量: 衝突判定は飛行中の弾の組に比例します。同時に飛ぶ弾は少数です。
    } */
    [DisallowMultipleComponent]
    public sealed class CharacterProjectile : MonoBehaviour
    {
        public const float ClashDistance = ProjectileClashField.ClashDistance;
        public const float FlightSpeed = 6f;
        private CharacterProjectileModel model;
        private CrewMember crew;
        private PlayerCrewController controller;

        public CharacterProjectileModel Model => model;

        /* { "責務": "船員を弾として発射します。", "処理": "操作を止めて飛行を始め、飛行中に倒れた通知を購読します。", "引数": ["passenger: 生存中の船員", "from: 砲台の位置", "target: 敵船", "behaviour: 弾の追加挙動（省略可）", "trajectoryKind: 弾道の種類"], "戻り値": ["飛行中の弾。船員か敵船が使えなければnull"] } */
        public static CharacterProjectile Launch(CrewMember passenger, Vector2 from, ShipController target, IProjectileBehaviour behaviour = null,
            ProjectileTrajectoryKind trajectoryKind = ProjectileTrajectoryKind.Direct)
        {
            if (passenger == null || target == null || !passenger.IsAlive) return null;
            // 撃ち出された後に跳躍の無敵が残ると撃墜できないため、先に取りやめます。
            passenger.CancelJump();
            // 飛行中は通常の行動を止め、発射位置から動かします。
            var projectile = passenger.GetComponent<CharacterProjectile>() ?? passenger.gameObject.AddComponent<CharacterProjectile>();
            projectile.crew = passenger;
            projectile.controller = passenger.GetComponent<PlayerCrewController>();
            projectile.model = new CharacterProjectileModel(from.x, from.y, target.transform.position.x,
                target.transform.position.y, FlightSpeed, passenger.Definition.ProjectileHardness, behaviour, null, trajectoryKind);
            if (projectile.controller != null) projectile.controller.enabled = false;
            // 着地後に無効化された再利用コンポーネントでも、再び飛行を更新します。
            projectile.enabled = true;
            // 同じ船員を再発射しても、購読は1つにします。
            passenger.Downed -= projectile.EndFlight;
            passenger.Downed += projectile.EndFlight;
            passenger.transform.position = new Vector3(from.x, from.y, 0f);
            ProjectileClashField.Register(projectile.model, passenger.TeamSide);
            return projectile;
        }

        /* { 処理: 飛行を進め、衝突を判定し、着地または撃墜の結果を反映します。 } */
        private void Update()
        {
            if (model == null || !enabled) return;
            // 他の弾に撃ち落とされた場合も、この更新で結果を反映します。
            if (model.Status == ProjectileFlightStatus.Destroyed) { Shootdown(); return; }
            if (!(Time.deltaTime > 0f) || float.IsInfinity(Time.deltaTime)) return;
            model.Advance(Time.deltaTime);
            transform.position = new Vector3(model.X, model.Y, 0f);
            ResolveClashes();
            if (model.Status == ProjectileFlightStatus.Landed) Land();
            else if (model.Status == ProjectileFlightStatus.Destroyed) Shootdown();
        }

        /* { 処理: 飛行中の敵対する弾（通常砲弾・キャラクター弾）との重なりをモデルへ渡します。重なり始めの1回だけ耐久が減ります。 } */
        private void ResolveClashes() => ProjectileClashField.Resolve(model, crew.TeamSide);

        /* { "責務": "敵船内へ着地した船員を行動へ復帰させます。", "処理": "通知の購読と衝突の登録を外し、侵入状態で操作を戻します。", "引数": [], "戻り値": [] } */
        private void Land()
        {
            crew.Downed -= EndFlight;
            ProjectileClashField.Unregister(model);
            // 着地した船員は、相手船の船体が無傷でもその部屋を移動できます。
            if (controller != null)
            {
                controller.HasBoarded = true;
                controller.enabled = true;
            }
            enabled = false;
        }

        /* { 処理: 撃ち落とされた船員を戦闘不能にします。 } */
        private void Shootdown()
        {
            ProjectileClashField.Unregister(model);
            crew.ApplyDamage(crew.Definition.MaxHp);
            enabled = false;
        }

        /* { "責務": "飛行を終了します。", "処理": "衝突の登録を外して更新を止めます。飛行中に攻撃で倒れた場合は着地させません。", "引数": ["downed: 倒れた船員"], "戻り値": [] } */
        private void EndFlight(CrewMember downed)
        {
            downed.Downed -= EndFlight;
            ProjectileClashField.Unregister(model);
            enabled = false;
        }

        /* { "責務": "破棄時の後始末をします。", "処理": "通知の購読と衝突の登録を外します。", "引数": [], "戻り値": [] } */
        private void OnDestroy()
        {
            if (crew != null) crew.Downed -= EndFlight;
            ProjectileClashField.Unregister(model);
        }
    }
}
