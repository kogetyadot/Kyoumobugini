using System.Collections.Generic;
using System.Text;
using Bujini;
using UnityEngine;

/// <summary>全ステージを色々な処理速度と操作で回し、起きてはいけない状態を数える。</summary>
public static class Check
{
    /// <summary>ビルドせずに検査と得点の計測を行う(-executeMethod Check.Report)。</summary>
    public static void Report() { Debug.Log("Check:\n" + Run() + "\nBalance:\n" + Balance.Run()); }

    public static string Run()
    {
        var bad = new SortedDictionary<string, int>(); int games = 0, peak = 0; var sb = new StringBuilder();
        void Bad(string k, Sim s) { k = $"stage{(int)s.stage} {k}"; bad.TryGetValue(k, out int n); bad[k] = n + 1; if (n == 0) sb.AppendLine($"NG {k} (t={s.time:0.0})"); }
        float[] dts = { 1 / 144f, 1 / 60f, 1 / 30f, 1 / 90f };
        for (int st = 0; st < Balance.Count; st++) for (int g = 0; g < 48; g++)
            {
                Random.InitState(g * 7 + st); var s = new Sim(1000 + g, (Stage)st); Vector2 mem = Vector2.right, inp = Vector2.zero; float dt = dts[g % 4], down = 0, next = 0; var stuck = new Dictionary<Actor, float>(); int lastScore = 0; games++;
                try
                {
                    int guard = 0;
                    while (!s.over && guard++ < 20000)
                    {
                        if (s.time >= next) { next = s.time + .08f; inp = g % 6 == 5 ? (g % 12 == 5 ? new Vector2(1, 1) : new Vector2(-1, .2f)) : Bot.Think(s, g % 6 % 4, ref mem); } // 6回に1回は隅へ押し続ける
                        s.Step(dt, inp); var p = s.player.p; peak = Mathf.Max(peak, s.actors.Count);
                        if (float.IsNaN(p.x + p.y)) { Bad("player NaN", s); break; }
                        if (Mathf.Abs(p.x) > s.hx + .01f || Mathf.Abs(p.y) > s.hy + .01f) Bad("player out of area", s);
                        if (s.player.z < .7f && s.Blocked(p, .1f)) Bad("player inside furniture", s);
                        if (s.score < lastScore) Bad("score went down", s); lastScore = s.score;
                        down = s.player.st == St.Fly || s.player.st == St.Down ? down + dt : 0; if (down > 3) { Bad("player down too long", s); down = 0; }
                        if (s.actors.Count > 130) Bad("too many actors", s);
                        foreach (var e in s.events) if ((e.type == Ev.Warn || e.type == Ev.Impact || e.type == Ev.Wall) && e.a == null) Bad("event without actor " + e.type, s);
                        s.events.Clear();
                        foreach (var a in s.actors)
                        {
                            if (float.IsNaN(a.p.x + a.p.y + a.z) || a.p.magnitude > 40) { Bad($"{a.kind} bad position", s); a.dead = true; continue; }
                            if (a == s.player || a.seat) continue;
                            bool odd = a.st == St.Walk && a.leave || a.st == St.Tele && a.kind != Kind.Owner || a.st == St.Dash && a.kind != Kind.Vac && a.kind != Kind.Owner || a.st == St.Fly || a.st == St.Stumble || a.enter; // 長く続くはずのない状態
                            if (!odd) { stuck.Remove(a); continue; }
                            stuck.TryGetValue(a, out float t); t += dt; stuck[a] = t; if (t > 11) { Bad($"{a.kind} stuck in {a.st}{(a.leave ? " leaving" : "")}{(a.enter ? " entering" : "")}", s); stuck[a] = -99; }
                        }
                    }
                    if (!s.over) Bad("never ends", s);
                }
                catch (System.Exception e) { Bad("exception " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0], s); }
            }
        sb.AppendLine($"Check games {games} peakActors {peak} problems {bad.Count}"); foreach (var q in bad) sb.AppendLine($"NGsum {q.Key}: {q.Value}");
        return sb.ToString();
    }
}
