using KadokaShipBattler.Characters;

/* { 責務: 船員の跳躍モデルをUnityなしで検証します（Program.csから呼びます）。 } */
internal static class CrewJumpChecks
{
    /* { 処理: 跳躍の全シナリオを検査し、失敗時は例外を投げます。引数: check=条件と説明を受け取る検査関数。 } */
    public static void Run(Action<bool, string> check)
    {
        var jump = new CrewJumpModel(0.4f, 0.3f, 1.0f);
        check(jump.TryJump() && jump.IsAirborne && jump.IsInvulnerable, "Jump starts airborne and invulnerable");
        check(!jump.TryJump(), "Cannot jump again while airborne");
        jump.Advance(0.25f);
        check(jump.IsInvulnerable, "Invulnerable during the first part of the jump");
        jump.Advance(0.1f);
        check(jump.IsAirborne && !jump.IsInvulnerable, "Invulnerability ends before landing");
        jump.Advance(0.1f);
        check(!jump.IsAirborne && jump.CooldownRemaining == 1.0f, "Landing starts the cooldown");
        check(!jump.TryJump(), "Cannot jump during the cooldown");
        jump.Advance(0.5f);
        check(!jump.TryJump() && jump.CooldownRemaining == 0.5f, "Cooldown counts down after landing");
        jump.Advance(0.5f);
        check(jump.TryJump(), "Jump available after the cooldown");

        check(new CrewJumpModel(0.3f, 0.3f, 0f).TryJump(), "Zero cooldown allows the next jump at once");
        Rejects(() => new CrewJumpModel(0f, 0f, 0f), "Zero air time rejected");
        Rejects(() => new CrewJumpModel(0.4f, 0.5f, 0f), "Invulnerable longer than the jump rejected");
        Rejects(() => new CrewJumpModel(0.4f, 0.1f, -1f), "Negative cooldown rejected");
        Rejects(() => new CrewJumpModel(float.NaN, 0f, 0f), "NaN air time rejected");
        Rejects(() => new CrewJumpModel(0.4f, 0.1f, 0f).Advance(-0.1f), "Negative time rejected");

        void Rejects(Action action, string description)
        {
            var thrown = false;
            try { action(); } catch (ArgumentOutOfRangeException) { thrown = true; }
            check(thrown, description);
        }
    }
}
