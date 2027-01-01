using KadokaShipBattler.Audio;

/* {
  "責務": { "AudioChecks": "ToneModel が作る効果音の波形の範囲・長さ・再現性を検査する" },
  "処理": [
    "全種類の波形を作り、値が有限で上限内に収まるか確認する",
    "長さが想定の範囲か、末尾が0付近に減衰しているか確認する",
    "同じ入力から同じ配列ができるか確認する",
    "不正な引数が例外になるか確認する"
  ],
  "補足": ["失敗が1件でもあれば終了コードを1にする"]
} */
internal static class AudioChecks
{
    // 検査に使うサンプルレート（Hz）です。
    private const int SampleRate = ToneModel.DefaultSampleRate;
    // 失敗件数です。
    private static int failures;

    /* {
      "責務": { "Main": "検査を実行し、結果を表示する" },
      "処理": ["種類ごとの検査を行う", "不正引数の検査を行う", "失敗件数から終了コードを決める"],
      "戻り値": { "exitCode": "0は全件成功、1は失敗あり" }
    } */
    private static int Main()
    {
        foreach (SoundKind kind in System.Enum.GetValues(typeof(SoundKind)))
        {
            CheckWave(kind);
        }
        CheckInvalidArguments();
        CheckToneVolumeClamp();

        System.Console.WriteLine(failures == 0 ? "AudioChecks: all passed" : $"AudioChecks: {failures} failed");
        return failures == 0 ? 0 : 1;
    }

    /* {
      "責務": { "CheckWave": "1種類の波形の範囲・長さ・再現性を検査する" },
      "引数": { "kind": "検査する効果音の種類" },
      "副作用": { "failures": "失敗した検査の件数を増やす" }
    } */
    private static void CheckWave(SoundKind kind)
    {
        var first = ToneModel.Generate(kind, SampleRate);
        var second = ToneModel.Generate(kind, SampleRate);
        float peak = 0f;
        bool finite = true;
        bool withinLimit = true;
        // 全サンプルの範囲と有限性を1回の走査で確認する
        foreach (var value in first)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) finite = false;
            if (System.Math.Abs(value) > ToneModel.PeakLimit + 1e-6f) withinLimit = false;
            peak = System.Math.Max(peak, System.Math.Abs(value));
        }
        double seconds = first.Length / (double)SampleRate;
        Check(finite, $"{kind}: 値が有限");
        Check(withinLimit, $"{kind}: 上限 {ToneModel.PeakLimit} 以内");
        Check(seconds >= 0.03 && seconds <= 1.5, $"{kind}: 長さ {seconds:0.000}s が 0.03-1.5s の範囲");
        Check(peak >= 0.1f, $"{kind}: 音量の最大値 {peak:0.000} が 0.1 以上");
        Check(System.Math.Abs(first[^1]) < 0.05f, $"{kind}: 末尾が0付近に減衰");
        Check(first.Length == second.Length && Same(first, second), $"{kind}: 同じ入力で同じ配列");
    }

    /* {
      "責務": { "Same": "2つの配列が全要素で一致するかを返す" },
      "引数": { "a": "比較する配列", "b": "比較する配列" },
      "戻り値": { "same": "全要素が一致すると true" }
    } */
    private static bool Same(float[] a, float[] b)
    {
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    /* {
      "責務": { "CheckInvalidArguments": "不正な引数が例外になることを検査する" },
      "副作用": { "failures": "例外にならなかった検査の件数を増やす" }
    } */
    private static void CheckInvalidArguments()
    {
        Check(Throws<System.ArgumentOutOfRangeException>(() => ToneModel.Generate(SoundKind.Pickup, 0)), "サンプルレート0は拒否");
        Check(Throws<System.ArgumentOutOfRangeException>(() => new ToneModel.Tone(ToneModel.Wave.Sine, 440f, 440f, 0f, 0.5f)), "長さ0は拒否");
        Check(Throws<System.ArgumentOutOfRangeException>(() => new ToneModel.Tone(ToneModel.Wave.Sine, -1f, 440f, 0.1f, 0.5f)), "負の周波数は拒否");
        Check(Throws<System.ArgumentOutOfRangeException>(() => ToneModel.Recipe((SoundKind)99)), "未定義の種類は拒否");
    }

    /* {
      "責務": { "CheckToneVolumeClamp": "区間の音量が0から1に収まることを検査する" },
      "副作用": { "failures": "範囲外の音量を通した時に件数を増やす" }
    } */
    private static void CheckToneVolumeClamp()
    {
        var loud = new ToneModel.Tone(ToneModel.Wave.Square, 220f, 220f, 0.1f, 5f);
        var quiet = new ToneModel.Tone(ToneModel.Wave.Square, 220f, 220f, 0.1f, -1f);
        Check(loud.Volume == 1f && quiet.Volume == 0f, "音量は0から1に収まる");
    }

    /* {
      "責務": { "Throws": "処理が指定の例外を投げるかを返す" },
      "引数": { "action": "実行する処理" },
      "戻り値": { "thrown": "指定の例外が投げられると true" }
    } */
    private static bool Throws<T>(System.Action action) where T : System.Exception
    {
        try
        {
            action();
            return false;
        }
        catch (T)
        {
            return true;
        }
    }

    /* {
      "責務": { "Check": "条件を判定し、失敗なら表示して件数を増やす" },
      "引数": { "ok": "満たすべき条件", "name": "検査名" },
      "副作用": { "failures": "条件が偽の時に増やす" }
    } */
    private static void Check(bool ok, string name)
    {
        if (ok) return;
        failures++;
        System.Console.Error.WriteLine($"FAIL: {name}");
    }
}
