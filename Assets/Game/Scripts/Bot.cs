using UnityEngine;
namespace Bujini
{
    /// <summary>難易度と得点バランスを測るための自動プレイヤー。</summary>
    public static class Bot
    {
        /// mode 0:棒立ち 1:でたらめ 2:安全第一 3:引きつけてかわす
        public static Vector2 Think(Sim s, int mode, ref Vector2 mem)
        {
            if (mode == 0) return Vector2.zero;
            if (mode == 1) { if (Random.value < .03f) mem = Random.insideUnitCircle.normalized; return mem; }
            var p = s.player.p; Vector2 best = Vector2.zero; float bs = 1e9f;
            for (int i = -1; i < 16; i++)
            {
                var d = i < 0 ? Vector2.zero : new Vector2(Mathf.Cos(i * Mathf.PI / 8), Mathf.Sin(i * Mathf.PI / 8));
                float cost = i < 0 ? 0 : .05f;
                float margin = mode == 2 ? 1.6f : .42f;
                foreach (var a in s.actors)
                {
                    if (a.wind > 0 && (a.wind < .45f || mode == 2)) { float R = a.blast > 0 ? a.blast : Sim.SwingR; float g = ((a.blast > 0 ? a.goal : a.p) - (p + d * Sim.PlayerSpeed * Mathf.Min(a.wind, .3f))).magnitude - R - s.player.r; float want = mode == 2 ? 1.4f : .3f; if (g < want) cost += (want - g) * 6; continue; }
                    if (!a.Charging && a.st != St.Tele || a.scored || a.kind == Kind.Owner && a.st == St.Tele) continue;
                    if (a.st == St.Tele && (mode == 3 && !a.lunge || a.t > .3f)) continue;
                    var v = a.st == St.Tele ? a.aim * a.speed : a.v;
                    float min = 9;
                    for (float t = 0; t < .75f; t += .05f)
                    {
                        var q = p + d * (Sim.PlayerSpeed * t);
                        q.x = Mathf.Clamp(q.x, -s.hx + .2f, s.hx - .2f); q.y = Mathf.Clamp(q.y, -s.hy + .1f, s.hy - .2f); if (s.Blocked(q, .22f)) { cost += .25f; break; }
                        min = Mathf.Min(min, (a.p + v * t - q).magnitude - a.r - s.player.r);
                    }
                    if (min < margin) cost += (margin - min) * (min < .1f ? 12 : 3);
                }
                cost += (p + d).magnitude * .03f;
                if (cost < bs) { bs = cost; best = d; }
            }
            return best;
        }
    }
}
