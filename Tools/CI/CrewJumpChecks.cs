using System;
using KadokaShipBattler.Characters;

/* {
    "責務": { "CrewJumpChecks": "船員の跳躍モデルと跳躍の戦闘データをUnityなしで検証します（Program.csから呼びます）" },
    "処理": ["跳躍モデルの状態遷移を検査する", "戦闘データの跳躍の値を設計表と照合する", "跳躍の不正な値が拒否されるかを検査する"]
} */
internal static class CrewJumpChecks
{
    // 設計表（Docs/PlayerControlDesign.md）の跳躍の値。
    private static readonly (string Id, float Air, float Invulnerable, float Cooldown)[] Table =
    {
        ("leader", 0.4f, 0.3f, 1.0f),
        ("gunner", 0.3f, 0.2f, 1.2f),
        ("carrier", 0.5f, 0.4f, 0.8f),
        ("scout", 0.6f, 0.5f, 1.5f),
        ("defender", 0.2f, 0.1f, 2.0f),
    };

    /* {
        "責務": { "Run": "跳躍モデルの全シナリオを検査します" },
        "処理": ["跳躍・無敵・再使用の遷移を確かめる", "不正な引数の拒否を確かめる"],
        "引数": { "check": "条件と説明を受け取る検査関数" },
        "戻り値": [],
        "エラー": { "InvalidOperationException": "検査に失敗した時（検査関数が投げる）" }
    } */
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

    /* {
        "責務": { "RunData": "戦闘データの跳躍の値を設計表と照合し、不正な値の拒否を確かめます" },
        "処理": ["設計表の各キャラの値と一致するかを見る", "正しい値は受け入れ、書き忘れ・範囲外・非有限は拒否されるかを見る"],
        "引数": { "check": "条件と説明を受け取る検査関数", "crew": "読み込んだ戦闘データ（Validate済み）" },
        "戻り値": []
    } */
    public static void RunData(Action<bool, string> check, BattleCrewDefinition crew)
    {
        foreach (var row in Table)
        {
            // idは戦闘データのValidateで一意と確かめられている前提で探します。
            var stats = Array.Find(crew.characters, c => c.id == row.Id);
            check(stats != null && stats.jumpAirSeconds == row.Air && stats.jumpInvulnerableSeconds == row.Invulnerable &&
                stats.jumpCooldownSeconds == row.Cooldown, "Jump data matches the design table: " + row.Id);
        }

        check(new CharacterStats().jumpAirSeconds == 0.4f && new CharacterStats().jumpCooldownSeconds == 1f,
            "Jump defaults to the standard character values");
        check(Accepts(s => { }), "A valid jump configuration is accepted");
        check(Rejects(s => s.jumpAirSeconds = 0), "Missing jump air time is rejected");
        check(Rejects(s => s.jumpAirSeconds = float.NaN), "NaN jump air time is rejected");
        check(Rejects(s => s.jumpInvulnerableSeconds = 0.5f), "Invulnerable time longer than the jump is rejected");
        check(Rejects(s => s.jumpInvulnerableSeconds = -0.1f), "Negative invulnerable time is rejected");
        check(Rejects(s => s.jumpCooldownSeconds = -1f), "Negative cooldown is rejected");
        check(Rejects(s => s.jumpCooldownSeconds = float.PositiveInfinity), "Infinite cooldown is rejected");

        // 正しい跳躍の値を持つ比較用の1キャラを作り、変更を加えてValidateを呼びます。
        static CharacterStats Valid() => new CharacterStats
        {
            id = "jump", displayName = "Jump", maxHp = 10, moveSpeed = 1,
            jumpAirSeconds = 0.4f, jumpInvulnerableSeconds = 0.3f, jumpCooldownSeconds = 1f,
        };

        static bool Accepts(Action<CharacterStats> change)
        {
            var stats = Valid();
            change(stats);
            try { stats.Validate(); return true; }
            catch (ArgumentException) { return false; }
        }

        static bool Rejects(Action<CharacterStats> change) => !Accepts(change);
    }
}
