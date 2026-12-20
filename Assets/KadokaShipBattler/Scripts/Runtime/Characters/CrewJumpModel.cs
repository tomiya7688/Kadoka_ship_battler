using System;

namespace KadokaShipBattler.Characters
{
    /* {
        責務: 船員の跳躍を、跳んでいる時間・攻撃を避けられる時間・再使用までの待ち時間で管理する純粋な状態機械です。
        前提: 数値はキャラクターの定義から呼び出し側が渡します。跳躍は空中にいる間だけ続き、再使用の待ちは着地してから始まります。
        フィールド: IsAirborne=跳んでいるか、IsInvulnerable=攻撃を避けられるか、CooldownRemaining=次に跳ぶまでの残り秒数。
        計算量: 1回の更新は定数時間です。
    } */
    public sealed class CrewJumpModel
    {
        private readonly float airSeconds;
        private readonly float invulnerableSeconds;
        private readonly float cooldownSeconds;
        private float airRemaining;
        private float elapsed;

        public bool IsAirborne => airRemaining > 0;
        public bool IsInvulnerable => IsAirborne && elapsed < invulnerableSeconds;
        public float CooldownRemaining { get; private set; }

        /* {
            処理: 跳躍の数値を受け取り、跳べる状態で始めます。
            引数: airSeconds=跳んでいる秒数（正）、invulnerableSeconds=攻撃を避けられる秒数（0以上で跳んでいる秒数以下）、cooldownSeconds=着地後に次へ跳ぶまでの秒数（0以上）。
            例外: 非有限値、範囲外の値を拒否します。
        } */
        public CrewJumpModel(float airSeconds, float invulnerableSeconds, float cooldownSeconds)
        {
            if (!IsFinite(airSeconds) || airSeconds <= 0) throw new ArgumentOutOfRangeException(nameof(airSeconds));
            if (!IsFinite(invulnerableSeconds) || invulnerableSeconds < 0 || invulnerableSeconds > airSeconds)
                throw new ArgumentOutOfRangeException(nameof(invulnerableSeconds));
            if (!IsFinite(cooldownSeconds) || cooldownSeconds < 0) throw new ArgumentOutOfRangeException(nameof(cooldownSeconds));
            this.airSeconds = airSeconds;
            this.invulnerableSeconds = invulnerableSeconds;
            this.cooldownSeconds = cooldownSeconds;
        }

        /* {
            処理: 跳べる状態なら跳躍を始めます。空中・再使用待ちの間は拒否します。
            戻り値: 跳べたらtrue。
        } */
        public bool TryJump()
        {
            if (IsAirborne || CooldownRemaining > 0) return false;
            airRemaining = airSeconds;
            elapsed = 0;
            return true;
        }

        /* {
            処理: 経過時間を進めます。空中なら跳躍の時間を進め、着地したら再使用の待ちを始めます。待ち中は残りを減らします。
            引数: deltaTimeは有限の0以上の秒数。例外: 負や非有限値を拒否します。
        } */
        public void Advance(float deltaTime)
        {
            if (!IsFinite(deltaTime) || deltaTime < 0) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (IsAirborne)
            {
                elapsed += deltaTime;
                airRemaining -= deltaTime;
                if (airRemaining <= 0)
                {
                    airRemaining = 0;
                    CooldownRemaining = cooldownSeconds;
                }
                return;
            }
            CooldownRemaining = Math.Max(0, CooldownRemaining - deltaTime);
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
