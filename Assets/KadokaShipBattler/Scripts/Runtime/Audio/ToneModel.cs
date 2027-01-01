using System;

namespace KadokaShipBattler.Audio
{
    /* {
      "責務": { "ToneModel": "効果音の波形を、UnityEngine に依存せず純C#の配列として生成する" },
      "処理": [
        "SoundKind ごとの音の区切り（Tone）の並びを返す",
        "区切りごとに波形を作り、前後の区切りを時間順に連結する",
        "各サンプルを既定の上限内に収めて返す"
      ],
      "補足": [
        "外部素材は使わず、同じ入力からは必ず同じ配列を作る（ノイズも固定の乱数種で作る）",
        "Unity 側は返された配列を AudioClip に書き込むだけでよい"
      ]
    } */
    public static class ToneModel
    {
        // 既定のサンプルレート（Hz）です。効果音には十分な品質で、メモリを抑えます。
        public const int DefaultSampleRate = 22050;
        // 出力の絶対値の上限です。クリッピングによる割れを防ぎます。
        public const float PeakLimit = 0.9f;
        // 音の立ち上がりの長さ（秒）です。クリック音を防ぎます。
        private const float AttackSeconds = 0.005f;

        /* {
          "責務": { "Wave": "1区間の波形の種類を表す" }
        } */
        public enum Wave
        {
            Sine = 0,
            Square = 1,
            Triangle = 2,
            Noise = 3
        }

        /* {
          "責務": { "Tone": "1区間の音（波形・開始と終了の周波数・長さ・音量）を保持する" },
          "フィールド": {
            "Wave": "波形の種類",
            "StartHz": "区間の開始時の周波数（Hz）。ノイズでは使わない",
            "EndHz": "区間の終了時の周波数（Hz）。開始から直線的に変化する",
            "Seconds": "区間の長さ（秒）",
            "Volume": "区間の音量（0から1）"
          }
        } */
        public readonly struct Tone
        {
            public Wave Wave { get; }
            public float StartHz { get; }
            public float EndHz { get; }
            public float Seconds { get; }
            public float Volume { get; }

            /* {
              "責務": { "Tone": "区間の値を作り、範囲外の値を安全な値に直す" },
              "引数": {
                "wave": "波形の種類",
                "startHz": "開始の周波数（Hz）",
                "endHz": "終了の周波数（Hz）",
                "seconds": "長さ（秒）",
                "volume": "音量"
              },
              "エラー": { "ArgumentOutOfRangeException": "長さが0以下、または周波数が負の時" }
            } */
            public Tone(Wave wave, float startHz, float endHz, float seconds, float volume)
            {
                // 長さが0以下だと区間のサンプル数が作れないため、すぐに拒否する
                if (!(seconds > 0f)) throw new ArgumentOutOfRangeException(nameof(seconds));
                if (startHz < 0f || endHz < 0f) throw new ArgumentOutOfRangeException(nameof(startHz));
                Wave = wave;
                StartHz = startHz;
                EndHz = endHz;
                Seconds = seconds;
                // 音量は0から1に収める
                Volume = Math.Clamp(volume, 0f, 1f);
            }
        }

        /* {
          "責務": { "Recipe": "効果音の種類から、時間順の区間の並びを返す" },
          "引数": { "kind": "作る効果音の種類" },
          "戻り値": { "tones": "時間順に連結する区間の配列" },
          "エラー": { "ArgumentOutOfRangeException": "定義されていない種類の時" }
        } */
        public static Tone[] Recipe(SoundKind kind)
        {
            // 種類ごとに区間の並びを決める（値は周波数・長さ・音量の順）
            switch (kind)
            {
                case SoundKind.Pickup:
                    return new[] { new Tone(Wave.Sine, 660f, 990f, 0.07f, 0.5f), new Tone(Wave.Sine, 990f, 1320f, 0.09f, 0.5f) };
                case SoundKind.Load:
                    return new[] { new Tone(Wave.Noise, 0f, 0f, 0.02f, 0.4f), new Tone(Wave.Square, 330f, 330f, 0.05f, 0.25f) };
                case SoundKind.Fire:
                    return new[] { new Tone(Wave.Square, 180f, 45f, 0.25f, 0.45f), new Tone(Wave.Noise, 0f, 0f, 0.18f, 0.5f) };
                case SoundKind.Hit:
                    return new[] { new Tone(Wave.Noise, 0f, 0f, 0.12f, 0.6f), new Tone(Wave.Sine, 140f, 60f, 0.15f, 0.5f) };
                case SoundKind.Damage:
                    return new[] { new Tone(Wave.Square, 330f, 110f, 0.3f, 0.4f) };
                case SoundKind.Jump:
                    return new[] { new Tone(Wave.Sine, 300f, 900f, 0.22f, 0.45f) };
                case SoundKind.Victory:
                    return new[]
                    {
                        new Tone(Wave.Triangle, 523f, 523f, 0.12f, 0.5f),
                        new Tone(Wave.Triangle, 659f, 659f, 0.12f, 0.5f),
                        new Tone(Wave.Triangle, 784f, 784f, 0.12f, 0.5f),
                        new Tone(Wave.Triangle, 1047f, 1047f, 0.35f, 0.5f)
                    };
                case SoundKind.Defeat:
                    return new[]
                    {
                        new Tone(Wave.Triangle, 392f, 392f, 0.25f, 0.5f),
                        new Tone(Wave.Triangle, 330f, 330f, 0.25f, 0.5f),
                        new Tone(Wave.Triangle, 262f, 262f, 0.25f, 0.5f),
                        new Tone(Wave.Triangle, 196f, 196f, 0.5f, 0.5f)
                    };
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, "未定義の効果音です。");
            }
        }

        /* {
          "責務": { "Generate": "効果音の種類から、-1から1のモノラルのサンプル列を作る" },
          "処理": [
            "Recipe の区間を順に処理する",
            "区間ごとに周波数を直線的に変え、波形のサンプルを作る",
            "立ち上がりと減衰の包絡を掛け、音量と上限を掛ける",
            "ノイズは固定の乱数種から作り、毎回同じ結果にする"
          ],
          "引数": {
            "kind": "作る効果音の種類",
            "sampleRate": "サンプルレート（Hz）。0より大きい値"
          },
          "戻り値": { "samples": "-PeakLimit から PeakLimit の範囲のサンプル列" },
          "エラー": { "ArgumentOutOfRangeException": "sampleRate が0以下の時、または未定義の種類の時" }
        } */
        public static float[] Generate(SoundKind kind, int sampleRate = DefaultSampleRate)
        {
            if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
            var tones = Recipe(kind);

            // 全区間の合計サンプル数を先に求め、配列を1回だけ作る
            int total = 0;
            foreach (var tone in tones) total += SampleCount(tone, sampleRate);
            var samples = new float[total];

            // 種類ごとに固定の乱数種を使い、ノイズの再現性を保つ
            uint noiseState = (uint)kind * 2654435761u + 12345u;
            int offset = 0;
            foreach (var tone in tones)
            {
                int n = SampleCount(tone, sampleRate);
                double phase = 0.0;
                for (int i = 0; i < n; i++)
                {
                    // 区間内の位置（0から1）で周波数を直線的に変える
                    double t = n <= 1 ? 0.0 : i / (double)(n - 1);
                    double hz = tone.StartHz + (tone.EndHz - tone.StartHz) * t;
                    phase += 2.0 * Math.PI * hz / sampleRate;

                    float raw;
                    if (tone.Wave == Wave.Noise)
                    {
                        // 線形合同法で -1 から 1 の乱数を作る
                        noiseState = noiseState * 1664525u + 1013904223u;
                        raw = (noiseState >> 8) / (float)(1 << 23) - 1f;
                    }
                    else
                    {
                        raw = Waveform(tone.Wave, phase);
                    }

                    float value = raw * tone.Volume * Envelope(i, n, sampleRate);
                    samples[offset + i] = Math.Clamp(value, -PeakLimit, PeakLimit);
                }
                offset += n;
            }
            return samples;
        }

        /* {
          "責務": { "SampleCount": "区間の長さから、サンプル数を求める" },
          "引数": { "tone": "対象の区間", "sampleRate": "サンプルレート（Hz）" },
          "戻り値": { "count": "1以上のサンプル数" }
        } */
        private static int SampleCount(Tone tone, int sampleRate)
        {
            // 極端に短い区間でも1サンプルは作る
            return Math.Max(1, (int)Math.Round(tone.Seconds * sampleRate));
        }

        /* {
          "責務": { "Waveform": "位相から波形の値（-1から1）を返す" },
          "引数": { "wave": "波形の種類", "phase": "位相（ラジアン）" },
          "戻り値": { "value": "-1 から 1 の値" }
        } */
        private static float Waveform(Wave wave, double phase)
        {
            double s = Math.Sin(phase);
            switch (wave)
            {
                case Wave.Square:
                    return s >= 0.0 ? 1f : -1f;
                case Wave.Triangle:
                    return (float)(2.0 / Math.PI * Math.Asin(s));
                default:
                    return (float)s;
            }
        }

        /* {
          "責務": { "Envelope": "区間内の位置から、立ち上がりと減衰の倍率（0から1）を返す" },
          "引数": {
            "index": "区間内のサンプル番号",
            "count": "区間のサンプル数",
            "sampleRate": "サンプルレート（Hz）"
          },
          "戻り値": { "gain": "0から1の倍率" }
        } */
        private static float Envelope(int index, int count, int sampleRate)
        {
            // 立ち上がりは短い時間で1に達する（最低1サンプル）
            double attack = Math.Max(1.0, AttackSeconds * sampleRate);
            double rise = Math.Min(1.0, index / attack);
            // 区間の終わりに向けて直線的に0へ減衰する
            double fall = 1.0 - index / (double)count;
            return (float)(rise * fall);
        }
    }
}
