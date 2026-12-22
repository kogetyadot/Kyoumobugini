using System.Text;
using Bujini;
using UnityEngine;

/// <summary>自動プレイヤー4種で各ステージを40回ずつ遊び、得点の平均を出す。</summary>
public static class Balance
{
    /// <summary>ビルドせずに計測だけ行う(-executeMethod Balance.Report)。</summary>
    public static void Report() => Debug.Log("Balance:\n" + Run());

    public const int Count = 7;
    public static string Run()
    {
        var sb = new StringBuilder(); string[] nm = { "idle", "random", "safe", "graze" };
        for (int st = 0; st < Count; st++) for (int m = 0; m < 4; m++)
            {
                float sc = 0, h = 0, near = 0, ch = 0, vic = 0, np = 0, cp = 0, mc = 0; int maxA = 0, N = 40; float lo = 1e9f, hi = 0;
                for (int g = 0; g < N; g++)
                {
                    Random.InitState(g); var s = new Sim(g, (Stage)st); Vector2 mem = Vector2.right, inp = Vector2.zero; int f = 0;
                    while (!s.over) { if (f++ % 5 == 0) inp = Bot.Think(s, m, ref mem); s.Step(1 / 60f, inp); s.events.Clear(); maxA = Mathf.Max(maxA, s.actors.Count); }
                    sc += s.score; h += s.hits; near += s.nearMisses; ch += s.maxChain; vic += s.victims; np += s.nearPts; cp += s.chainPts; mc += s.maxCombo; lo = Mathf.Min(lo, s.score); hi = Mathf.Max(hi, s.score);
                }
                sb.AppendLine($"stage{st} {nm[m]}: score {sc / N:0} ({lo}-{hi}) near {np / N:0} chain {cp / N:0} | hits {h / N:0.0} misses {near / N:0.0} maxCombo {mc / N:0.0} maxChain {ch / N:0.0} victims {vic / N:0.0} maxActors {maxA}");
            }
        return sb.ToString();
    }
}
