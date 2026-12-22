using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>屋内のステージで共通のもの。壁と家具、部屋の中の歩き方、人の出入り。</summary>
    public partial class Sim
    {
        public struct Box { public Vector2 c, h; }
        public readonly List<Box> boxes = new List<Box>();   // 机(通れない)
        public bool walled; public float wallX = 6.35f, wallY = 4.35f; // 壁に囲まれたステージと、その広さ
        readonly List<Vector2> trace = new List<Vector2>();   // 道筋の計算に使う作業用

        // ---- 人の出入り ----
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
        void Leave(Actor a) { a.leave = true; a.speed = 2.6f; a.hold = 0; a.home = new Vector2(a.p.x > 0 ? 12 : -12, ExitY(a)); }
        /// <summary>帰る人が目指す出口の高さ。</summary>
        float ExitY(Actor a) => stage == Stage.Office ? 0 : stage == Stage.Market ? Mathf.Round(a.p.y / 3.05f) * 3.05f : stage == Stage.Home ? -1.2f : a.p.y;

        /// <summary>人数を min〜max に保ち、転がった物を片付ける。</summary>
        void Tidy(int min, int max, float dt)
        {
            int people = 0; Actor spare = null;
            foreach (var a in actors)
            {
                if (a.kind == Kind.Walker && !a.leave) { people++; if (a.st == St.Walk && !a.chase) spare = a; }
                if (a.st == St.Idle && a.age > (a.kind == Kind.Orange ? 5 : 8) && (a.kind == Kind.ChairBody || a.kind == Kind.TrolleyBody || a.kind == Kind.BikeBody || a.kind == Kind.Umbrella || a.kind == Kind.Sign || stage == Stage.Market && a.kind == Kind.Orange)) { a.dead = true; Emit(Ev.Poof, a.p, a); }
            }
            if (people > max && spare != null) Leave(spare);
            if (people < min && rng.NextDouble() < dt * 1.5f)
            {
                var a = Passenger(Kind.Walker, new Vector2((rng.Next(2) * 2 - 1) * (wallX + .7f), AisleY[rng.Next(3)] * .8f)); a.enter = true; a.home = FreeSpot(); a.speed = 1.6f; a.think = 5;
            }
        }

        // ---- 机と壁 ----
        /// <summary>跳ね返りながら進む道筋。予告の表示と、狙いの計算に使う。</summary>
        public void Trace(Vector2 p, Vector2 dir, float r, float len, int bounces, List<Vector2> path)
        {
            path.Clear(); path.Add(p); const float h = .08f;
            for (float d = 0; d < len; d += h)
            {
                p += dir * h; if (!Solid(ref p, r, true, out var n)) continue;
                path.Add(p); if (bounces-- <= 0) return; dir = Reflect(dir, n);
            }
            path.Add(p);
        }
        static Vector2 Reflect(Vector2 d, Vector2 n) { float k = Vector2.Dot(d, n); return k < 0 ? (d - 2 * k * n).normalized : d; }

        /// <summary>机と壁から押し出す。ぶつかった面の向きを n に返す。</summary>
        bool Solid(ref Vector2 p, float r, bool desks, out Vector2 n)
        {
            n = Vector2.zero;
            if (walled)
            {
                if (p.x > wallX - r) { p.x = wallX - r; n = Vector2.left; } else if (p.x < -wallX + r) { p.x = -wallX + r; n = Vector2.right; }
                if (p.y > wallY - r) { p.y = wallY - r; n = Vector2.down; } else if (p.y < -wallY + r) { p.y = -wallY + r; n = Vector2.up; }
            }
            if (desks) foreach (var b in boxes)
                {
                    var d = p - b.c; float ox = b.h.x + r - Mathf.Abs(d.x), oy = b.h.y + r - Mathf.Abs(d.y); if (ox <= 0 || oy <= 0) continue;
                    if (ox < oy) { n = new Vector2(d.x > 0 ? 1 : -1, 0); p.x += n.x * ox; } else { n = new Vector2(0, d.y > 0 ? 1 : -1); p.y += n.y * oy; }
                }
            return n != Vector2.zero;
        }
        public bool Blocked(Vector2 p, float r) { foreach (var b in boxes) if (Mathf.Abs(p.x - b.c.x) < b.h.x + r && Mathf.Abs(p.y - b.c.y) < b.h.y + r) return true; return false; }

        // ---- 歩き方 ----
        void RoomWalk(Actor a, float dt)
        {
            if (a.kind == Kind.Boss) { BossWalk(a, dt); return; }
            if (a.kind == Kind.Kid) { KidWalk(a, dt); return; }
            if (a.kind != Kind.Walker && !a.leave) Leave(a);
            if (a.chase && mark > 0 && !a.leave) { Chase(a, dt); return; }
            float sp = a.speed;
            if (a.leave) { } else if (a.line > 0) { a.home = Slot(a); sp = (a.home - a.p).magnitude > .8f ? 3.2f : 1.2f; }
            else { a.think -= dt; if (a.think <= 0) { a.think = R(2.5f, 6f); a.home = FreeSpot(); a.speed = R(1f, 1.6f); } }
            var d = a.home - a.p; if (a.leave && walled && Mathf.Abs(d.y) > .3f && Mathf.Abs(a.p.x) < wallX - .6f) d = new Vector2(Mathf.Sign(d.x) * .4f, Mathf.Sign(d.y)); // 出口の高さへ先に寄る
            a.v = Vector2.MoveTowards(a.v, d.magnitude < .12f ? Vector2.zero : d.normalized * sp, 10 * dt); a.p += a.v * dt;
        }

        void RoomWalls(Actor a)
        {
            if (a.kind == Kind.Trolley) { if (Mathf.Abs(a.p.x) > 9) a.dead = true; return; }
            if (a.enter) { if (a.kind != Kind.Boss && Mathf.Abs(a.p.x) < wallX - .45f && Mathf.Abs(a.p.y) < wallY - .45f) a.enter = false; else if (a.p.magnitude > 13) a.dead = true; return; }
            if (a.kind == Kind.Kid && a.wind > 0) return;
            if (a.leave && a.st == St.Walk) { if (Mathf.Abs(a.p.x) < wallX - .45f && Mathf.Abs(a.p.y) < wallY - .35f) Solid(ref a.p, a.r * .8f, true, out _); if (Mathf.Abs(a.p.x) > wallX + .55f || Mathf.Abs(a.p.y) > wallY + .65f) a.dead = true; return; }
            if (!Solid(ref a.p, a.st == St.Dash ? a.r : a.r * .8f, a.z < .75f, out var n)) return;
            if (a.Charging)
            {
                if ((a.kind == Kind.Chair || a.kind == Kind.Vac) && a.st == St.Dash && a.bounce-- > 0)
                {   // 跳ね返るたびに、もう一度すれ違える
                    a.aim = Reflect(a.aim, n); a.v = a.aim * a.speed; a.scored = false; a.minGap = 99; a.squash = .5f; if (a.kind == Kind.Vac) { a.scored = time < a.t; a.owned = false; a.hits = 0; a.chain = null; a.squash = .2f; return; } Emit(Ev.Bounce, a.p, a); return;
                }
                if (a.kind != Kind.Paper) Emit(Ev.Wall, a.p, a);
                Launch(a, Reflect(a.v, n) * a.v.magnitude * .4f, 4.5f);
            }
            else if (a.st == St.Fly) { float k = Vector2.Dot(a.v, n); if (k < 0) { if (k < -4) { a.squash = .7f; Emit(Ev.Wall, a.p, a); } a.v -= 1.5f * k * n; } }
        }
    }
}
