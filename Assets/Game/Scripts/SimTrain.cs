using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ2「満員電車」。狭い車内で、揺れのたびに乗客がまとめて滑ってくる。
    /// 進行方向は右(+x)。ブレーキで右へ、加速で左へ流される。
    /// </summary>
    public partial class Sim
    {
        public const float SwingR = 1.6f, WarnTime = 1.0f, WindTime = .95f;
        public static readonly float[] DoorX = { -4f, 0f, 4f };

        public readonly int stage;
        public float hx = HX, hy = HY;              // このステージで動ける範囲
        public float trainV = 1, trainX, doorOpen, warn;
        public int doorSide = 1; public bool doors;
        public Vector2 lurchDir, sway;              // sway: 見た目の傾き
        float trainTarget = 1, runT; int beat, runs;

        enum B { Sway, Curve, Arrive, Open, Close, Depart, Sign, Brake, Back }
        // 時刻, 種類, 滑る人の割合
        static readonly (float t, B b, float f)[] Beats = {
            (1.8f, B.Sway, .30f), (5.2f, B.Sway, .42f), (8.6f, B.Curve, .5f), (11.8f, B.Arrive, .45f),
            (14.4f, B.Open, 0), (18.2f, B.Close, 0), (19.2f, B.Depart, .5f),
            (22.4f, B.Curve, .55f), (25.3f, B.Sway, .6f), (28.2f, B.Sway, .65f),
            (31.2f, B.Sign, 0), (32.2f, B.Brake, 1), (35.5f, B.Back, 1), (38.7f, B.Brake, 1), (41.7f, B.Back, 1) };

        void InitTrain()
        {
            hx = 6.0f; hy = 3.0f; player.p = new Vector2(0, -.4f);
            for (int i = 0; i < 18; i++) Passenger(Kind.Walker, FreeSpot());
            for (int i = 0; i < 2; i++) { var a = Passenger(Kind.Pack, FreeSpot()); a.r = .36f; a.mass = 1.6f; a.think = 4.5f + i * 3.5f; }
            for (int i = 0; i < 3; i++) Add(Kind.Case, FreeSpot(), .34f, 1.5f);
            for (int i = 0; i < 3; i++) Add(Kind.Orange, FreeSpot(), .13f, .06f);
        }

        Vector2 FreeSpot()
        {
            Vector2 best = Vector2.zero; float bd = -1;
            for (int k = 0; k < 8; k++)
            {
                var p = new Vector2(R(-hx + .4f, hx - .4f), R(-hy + .2f, hy - .2f)); float d = (p - player.p).magnitude * .7f;
                if (Blocked(p, .4f)) continue;
                foreach (var a in actors) if (a != player) d = Mathf.Min(d, (a.p - p).magnitude);
                if (d > bd) { bd = d; best = p; }
            }
            return best;
        }
        Actor Passenger(Kind k, Vector2 p) { var a = Add(k, p, .3f, 1f); a.st = St.Walk; a.speed = 1.2f; a.think = R(1, 5); a.face = rng.Next(2) * 2 - 1; return a; }

        void TrainDirector(float dt)
        {
            trainV = Mathf.MoveTowards(trainV, trainTarget, dt * (finale ? 1.6f : .55f)); trainX += trainV * 15f * dt;
            doorOpen = Mathf.MoveTowards(doorOpen, doors ? 1 : 0, dt * 3.5f);
            sway = Vector2.Lerp(sway, warn > 0 ? -lurchDir * .35f : Vector2.zero, dt * 4);
            if (warn > 0) { warn -= dt; if (warn <= 0) { sway = lurchDir; Emit(Ev.LurchGo, Vector2.zero, null, finale ? 1 : 0); } }

            while (beat < Beats.Length && time >= Beats[beat].t)
            {
                var (_, b, f) = Beats[beat++]; float s = rng.Next(2) * 2 - 1;
                switch (b)
                {
                    case B.Sway: Lurch(new Vector2(s, 0), f, 7.4f); break;
                    case B.Curve: Lurch(new Vector2(0, s), f, 6.4f); break;
                    case B.Arrive: doorSide = (int)s; trainTarget = 0; Lurch(Vector2.right, f, 7.4f, 3); break;
                    case B.Open: doors = true; trainV = 0; runs = 0; runT = .9f; Alight(); Emit(Ev.Doors, new Vector2(0, doorSide * 3.5f), null, 1); break;
                    case B.Close: doors = false; foreach (var a in actors) a.leave = false; Emit(Ev.Doors, new Vector2(0, doorSide * 3.5f), null, 0); break;
                    case B.Depart: trainTarget = 1; Lurch(Vector2.left, f, 7.4f, 4); break;
                    case B.Sign: finale = true; Emit(Ev.FinaleSign, Vector2.zero); break;
                    case B.Brake: trainTarget = .25f; Lurch(Vector2.right, f, 8.8f, 1); break;
                    case B.Back: trainTarget = 1.3f; Lurch(Vector2.left, f, 8.8f, 2); break;
                }
            }
            if (doors && runs < 4) { runT -= dt; if (runT <= 0) { runT = .68f; Rush(runs++); } }
            for (int i = 0; i < actors.Count; i++) if (actors[i].kind == Kind.Pack) StepPack(actors[i], dt);
        }

        /// <summary>揺れの予告。滑る人はこの時点で決まり、赤く光る。残りは踏ん張る(=将棋倒しの的になる)。</summary>
        void Lurch(Vector2 dir, float frac, float speed, int flavor = 0)
        {
            warn = WarnTime; lurchDir = dir; Emit(Ev.Lurch, dir, null, dir.y != 0 ? 5 : flavor);
            // 主人公の上流にいる近い2人は必ず滑り、少しだけ狙ってくる。安全地帯に居座れないようにするため
            Actor n1 = null, n2 = null; float d1 = 99, d2 = 99;
            foreach (var a in actors)
            {
                if (a.kind != Kind.Walker || a.st != St.Walk || a.leave) continue;
                var d = player.p - a.p; float along = Vector2.Dot(d, dir), off = Mathf.Abs(d.x * dir.y - d.y * dir.x); if (along < 1.5f || off > 2f) continue;
                float k = off * 2 + along * .4f; if (k < d1) { d2 = d1; n2 = n1; d1 = k; n1 = a; } else if (k < d2) { d2 = k; n2 = a; }
            }
            foreach (var a in actors)
            {
                if (a == player || a.leave || a.enter) continue;
                if (a.kind == Kind.Orange) { if (a.st == St.Idle) { a.st = St.Fly; a.z = .01f; a.vz = 1; a.v = dir * R(1.6f, 3f); a.chain = null; a.owned = false; a.spin = -dir.x * 400; } continue; }
                bool ready = a.st == St.Walk || a.kind == Kind.Case && a.st == St.Idle; if (!ready || a.wind > 0) continue;
                bool aimed = a == n1 || a == n2; float p = a.kind == Kind.Pack ? (frac >= 1 ? 1 : 0) : a.kind == Kind.Case ? Mathf.Max(frac, .6f) : frac;
                if (!aimed && rng.NextDouble() >= p) { a.hold = 1.9f; continue; }
                Arm(a, dir, aimed ? 24 : 8, speed * R(.92f, 1.08f), WarnTime + (aimed ? .05f : R(0, finale ? .6f : .35f)));
            }
        }

        void Arm(Actor a, Vector2 dir, float cone, float speed, float t)
        {
            a.st = St.Tele; a.t = t; a.baseDir = a.aim = dir; a.cone = cone; a.speed = speed; a.age = 1; a.rot = 0;
            a.scored = a.owned = false; a.minGap = 99; a.chain = null; a.prey = null; a.hits = 0; a.hold = 0; a.hasGoal = a.lunge = false; a.amp = 0;
        }

        void Alight()
        {
            for (int n = 0; n < 6; n++)
            {
                Actor best = null; float bd = 99, dx = 0;
                foreach (var a in actors) if (a.st == St.Walk && !a.leave && (a.kind == Kind.Walker || a.kind == Kind.Student))
                        foreach (float x in DoorX) { float d = (a.p - new Vector2(x, doorSide * hy)).magnitude; if (d < bd) { bd = d; best = a; dx = x; } }
                if (best == null) return; best.leave = true; best.home = new Vector2(dx + R(-.3f, .3f), doorSide * 5f); best.speed = 3.6f; best.hold = 0;
            }
        }

        /// <summary>駆け込み乗車。ドアの正面に突っ込んでくる。</summary>
        void Rush(int round)
        {
            int skip = rng.Next(3);
            for (int i = 0; i < 3; i++)
            {
                if (i == skip || round == 0 && i != (skip + 1) % 3) continue;
                var a = Add(Kind.Student, new Vector2(DoorX[i] + R(-.25f, .25f), doorSide * 4.3f), .31f, 1.2f);
                Arm(a, new Vector2(0, -doorSide), 20, R(8f, 9f), .8f); a.enter = true; a.age = 0; Emit(Ev.Warn, a.p, a);
            }
        }

        // ---- 巨大リュック: 振り向くだけで周囲をなぎ払う ----
        void StepPack(Actor a, float dt)
        {
            a.swing = Mathf.Max(0, a.swing - dt); if (a.st != St.Walk) { a.wind = 0; return; }
            if (a.wind > 0) { a.wind -= dt; if (a.wind <= 0) Swing(a, SwingR); return; }
            a.think -= dt; if (a.think > 0 || warn > 0 || (a.p - player.p).magnitude > 4.2f) return;
            a.wind = WindTime; a.think = R(4f, 6f); Emit(Ev.WindUp, a.p, a);
        }

        void Swing(Actor a, float SwingR)
        {
            a.swing = .4f; a.owned = false; a.chain = null; var d = player.p - a.p; float gap = d.magnitude - SwingR - player.r; bool up = player.st != St.Fly && player.st != St.Down;
            if (up && gap < 0 && invuln <= 0) Hurt(a, d.normalized * 8f);
            else if (up && gap >= 0 && gap < NearGap && invuln <= .9f) Award(a, gap);
            Emit(Ev.Swing, a.p, a); var c = a.chain = NewChain(a);
            for (int i = 0, n = actors.Count; i < n; i++)
            {
                var o = actors[i]; if (o == a || o == player || o.kind == Kind.Orange || o.st == St.Fly || o.st == St.Down || o.enter) continue;
                var q = o.p - a.p; if (q.magnitude > SwingR + o.r * .5f) continue;
                o.chain = c; Launch(o, q.normalized * R(6f, 8.5f), 5f); Emit(Ev.Impact, (a.p + o.p) * .5f, o, c.n + 1, 0, 0, c); Victim(c, o);
            }
            a.owned = false;
        }

        void TrainWalk(Actor a, float dt)
        {
            a.hold -= dt; if (a.wind > 0 || a.hold > 0) { a.v = Vector2.zero; return; }
            if (!a.leave) { if (a.kind != Kind.Pack) a.think -= dt; if (a.think <= 0 && a.kind != Kind.Pack) { a.think = R(2.5f, 6f); a.home = FreeSpot(); a.speed = 1.2f; } }
            var d = a.home - a.p; a.v = Vector2.MoveTowards(a.v, d.magnitude < .15f ? Vector2.zero : d.normalized * a.speed, 10 * dt); a.p += a.v * dt;
        }

        void TrainWalls(Actor a)
        {
            if (a.enter) { if (Mathf.Abs(a.p.y) < hy - .1f) a.enter = false; return; }
            if (a.leave && a.st == St.Walk) { if (Mathf.Abs(a.p.y) > 4.4f) a.dead = true; return; }
            float lx = hx + .05f, ly = hy + .1f; var q = new Vector2(Mathf.Clamp(a.p.x, -lx, lx), Mathf.Clamp(a.p.y, -ly, ly)); if (q == a.p) return;
            bool bx = q.x != a.p.x, by = q.y != a.p.y; a.p = q; float sp = a.v.magnitude;
            if (a.Charging) { Emit(Ev.Wall, a.p, a); Launch(a, new Vector2(a.v.x * (bx ? -.4f : .4f), a.v.y * (by ? -.4f : .4f)), 4.5f); }
            else if (a.st == St.Fly) { if (bx) a.v.x *= -.5f; if (by) a.v.y *= -.5f; if (sp > 4) { a.squash = .7f; Emit(Ev.Wall, a.p, a); } }
        }
    }
}
