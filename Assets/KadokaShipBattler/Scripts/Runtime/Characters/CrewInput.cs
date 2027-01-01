using UnityEngine;

namespace KadokaShipBattler.Characters
{
    public readonly struct CrewInput
    {
        public Vector2 Movement { get; }
        public bool Interact { get; }
        public bool Attack { get; }
        public bool SwitchNext { get; }
        public bool Jump { get; }
        /* {
            処理: 1フレーム分の入力を受け取ります。
            引数: movement=移動方向、interact=拾う・操作、attack=攻撃、switchNext=次の船員へ切替、jump=ジャンプ（既定はいずれも無し）。
        } */
        public CrewInput(Vector2 movement, bool interact = false, bool attack = false, bool switchNext = false, bool jump = false)
        {
            Movement = movement;
            Interact = interact;
            Attack = attack;
            SwitchNext = switchNext;
            Jump = jump;
        }
    }

    public interface ICrewInputSource
    {
        CrewInput Read();
    }

    /* {
        "責務": "キーボードの入力を船員の入力へ変換します。",
        "処理": ["移動を軸の入力から読む", "E・Space・Tab・Jの押下を読む"]
    } */
    public sealed class KeyboardCrewInput : ICrewInputSource
    {
        public CrewInput Read() => new CrewInput(
            new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
            Input.GetKeyDown(KeyCode.E), Input.GetKeyDown(KeyCode.Space), Input.GetKeyDown(KeyCode.Tab),
            Input.GetKeyDown(KeyCode.J));
    }
}
