using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ6「帰宅」。暴風の夜道。突風の間は体が流され、傘や看板がうねりながら飛んでくる。
    /// 酔っ払いは千鳥足で進む。どちらも予告の曲線のとおりに動く。
    /// </summary>
    public partial class Sim
    {
        public Vector2 wind, gustDir = Vector2.right; public float gustWarn, gustT;
        float nextGust = 3.2f, blowT; int gusts;

        void InitStorm()
        {
            hx = 6f; hy = 4.6f; player.p = new Vector2(0, -.4f);
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector2(i % 2 == 0 ? -4.2f : 4.2f, i < 2 ? 2.9f : -2.9f) + new Vector2(R(-.6f, .6f), R(-.4f, .4f));
                if (i % 3 == 0) { Add(Kind.Bin, p, .33f, .5f); Add(Kind.Bin, p + new Vector2(.72f, .05f), .33f, .5f); } else for (int k = 0; k < 3; k++) Add(Kind.Cone, p + new Vector2((k - 1) * .62f, k % 2 * .3f), .22f, .2f);
            }
            for (int i = 0; i < 21; i++) SpawnWalker(true);
            nextSpawn = 1.5f;
        }

        void StormDirector(float dt)
        {
            int walkers = 0; foreach (var a in actors) { if (a.kind == Kind.Walker) walkers++; if (a.st == St.Idle && a.age > 7 && (a.kind == Kind.Umbrella || a.kind == Kind.Sign)) a.dead = true; }
            if (walkers < 22 && rng.NextDouble() < dt * 4) SpawnWalker(false);
            if (!finale && time >= FinaleAt) { finale = true; gustT = 0; gustWarn = 0; nextGust = time + .9f; nextSpawn = time + 2.5f; Emit(Ev.FinaleSign, Vector2.zero); }

            if (gustWarn > 0)
            {
                gustWarn -= dt;
                if (gustWarn <= 0)
                {
                    gustT = finale ? 2.3f : 2.7f; blowT = 0; Emit(Ev.GustGo, gustDir);
                    for (int i = 0, n = actors.Count; i < n; i++) { var a = actors[i]; if (a.st == St.Idle && a.Prop && Mathf.Abs(a.p.x) < 9) { a.chain = null; a.owned = false; Launch(a, gustDir * R(2.5f, 4.5f), 3); } }
                }
            }
            else if (gustT > 0)
            {
                gustT -= dt; blowT -= dt; if (blowT <= 0 && gustT > .4f && time < Duration - 1.4f) { blowT = finale ? .42f : Mathf.Lerp(.95f, .6f, time / 30f); Blow(); }
                if (gustT <= 0) nextGust = time + (finale ? .25f : 1.5f);
            }
            else if (time >= nextGust && time < Duration - 2)
            {
                Vector2[] dirs = { Vector2.right, Vector2.left, Vector2.down, Vector2.up }; Vector2 d; do d = dirs[gusts < 2 ? gusts : rng.Next(4)]; while (d == gustDir && gusts > 1);
                gustDir = d; gusts++; gustWarn = finale ? .8f : 1.1f; Emit(Ev.Gust, d);
            }
            if (time >= nextSpawn && time < Duration - 1.6f) { spawned++; Drunk(7.2f); nextSpawn = time + (finale ? 3f : Mathf.Lerp(3f, 1.9f, time / 28f)); }
        }

        void Drunk(float edge)
        {
            float s = rng.Next(2) * 2 - 1; var a = Add(Kind.Drunk, new Vector2(s * edge, Mathf.Clamp(player.p.y + R(-2, 2), -hy + .4f, hy - .4f)), .33f, 1.4f);
            a.st = St.Tele; a.t = 1.05f; a.speed = 5.4f; a.home = a.p; a.amp = stage == Stage.Storm ? 1.15f : .6f; a.freq = 1.15f; a.aim = (player.p - a.p).normalized; Emit(Ev.Warn, a.p, a);
        }

        void Blow()
        {
            bool sign = time > 11 && rng.Next(10) < 3; var n = new Vector2(-gustDir.y, gustDir.x); float side = Vector2.Dot(player.p, n) + R(-1.9f, 1.9f), far = gustDir.x != 0 ? 7.4f : 6.3f;
            var a = Add(sign ? Kind.Sign : Kind.Umbrella, n * side - gustDir * far, sign ? .48f : .36f, sign ? 3f : .9f);
            Arm(a, gustDir, 14, sign ? 6.4f : R(7.2f, 8.6f), sign ? 1f : .8f); a.age = 0; a.home = a.p; a.amp = sign ? .35f : R(.6f, 1f); a.freq = sign ? .6f : R(.7f, 1f); Emit(Ev.Warn, a.p, a, 1);
        }

        /// <summary>うねる軌道。予告線と実際の動きで同じ式を使う。</summary>
        public static Vector2 Snake(Actor a, float s) => a.home + a.aim * s + new Vector2(-a.aim.y, a.aim.x) * (a.amp * (Mathf.Sin(s * a.freq + a.seed) - Mathf.Sin(a.seed)));

        void StepWind(float dt)
        {
            wind = Vector2.MoveTowards(wind, gustT > 0 ? gustDir : Vector2.zero, dt * 3.5f); if (wind == Vector2.zero) return;
            foreach (var a in actors)
            {
                if (a.st == St.Walk) a.p += wind * ((a == player ? 1.9f : .8f) * dt);
                else if (a.st == St.Fly) a.v += wind * (7f * dt);
            }
            KeepIn();
        }
    }
}
