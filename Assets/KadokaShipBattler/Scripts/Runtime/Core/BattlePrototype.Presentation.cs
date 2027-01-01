using KadokaShipBattler.Characters;
using UnityEngine;

namespace KadokaShipBattler.Core
{
    // 戦闘の見た目とHUDです。進行の処理は BattlePrototype.cs にあります。
    public sealed partial class BattlePrototype
    {
        /* { "責務": "船員へモンスターの絵と陣営の目印を付けます。", "処理": ["定義IDに対応する番号の絵を読み込む", "絵を読めた時は足元に陣営色の目印を付ける"], "引数": ["crew: 船員", "side: 陣営", "id: 定義ID"], "戻り値": [] } */
        private void ApplyAppearance(GameObject crew, TeamSide side, string id)
        {
            var number = MonsterAppearance.NumberFor(side, id);
            if (!CrewSpriteView.Apply(crew, number, side == TeamSide.Enemy)) return;
            var mark = Visual("Team Mark", crew.transform.position, Vector2.one, side == TeamSide.Player ? new Color(0.2f, 0.9f, 1) : new Color(1, 0.3f, 0.25f), 2);
            mark.transform.SetParent(crew.transform, false);
            mark.transform.localPosition = new Vector3(0, -0.5f, 0);
            mark.transform.localScale = new Vector3(0.8f, 0.15f, 1);
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(10, 10, 760, 165), "Kadoka Ship Battler - Battle Prototype");
            GUI.Label(new Rect(25, 35, 730, 25), "WASD / Arrows: move   E: pickup / load / fire   Space: attack   J: jump   Tab: switch crew   Esc: pause   M: mute   R: restart");
            GUI.Label(new Rect(25, 60, 610, 25), $"Player hull {PlayerShip.CurrentHull:0} / core {PlayerShip.CurrentCore:0}     Enemy hull {EnemyShip.CurrentHull:0} / core {EnemyShip.CurrentCore:0}");
            if (PlayerController != null)
            {
                var inventory = PlayerController.GetComponent<CrewAmmoInventory>();
                var member = PlayerController.GetComponent<CrewMember>();
                GUI.Label(new Rect(25, 85, 730, 25), $"Control: {member.Definition.DisplayName} HP {member.CurrentHp:0}/{member.Definition.MaxHp:0}   Carry: {inventory.Count}/{inventory.MaxCarryCount}   Weight: {inventory.CurrentWeight:0.#}/{inventory.CarryCapacity:0.#}   Loaded: {PlayerCannon.IsLoaded}");
            }
            GUI.Label(new Rect(25, 110, 730, 25), $"White marker: controlled crew. Yellow ammo: weight 2. Orange ammo: weight 3. Bridge: {(EnemyShip.IsHullBreached ? "OPEN" : "LOCKED")}");
            GUI.Label(new Rect(25, 135, 730, 25), $"Deck waiting: Player {PlayerAmmo.Deck.WaitingCount}/25   Enemy {EnemyAmmo.Deck.WaitingCount}/25   Ground ammo expires after 60s");
            GUI.Label(new Rect(10, 185, 800, 30), IsFinished ? (PlayerWon ? "VICTORY - enemy core destroyed" : "DEFEAT - player core destroyed") :
                "Yellow: ammo   Gray: cannon   Purple: core. Breach the hull, cross the bridge, then attack the core.");
        }
    }
}
