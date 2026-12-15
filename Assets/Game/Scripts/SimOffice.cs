using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ3「職場」。机の並ぶ部屋で、暴走椅子が壁や机に跳ね返りながら迫る。
    /// 上司は追ってきて書類を投げる。書類は机で防げる。終盤は上司が壁際に並び、一斉に押し付けてくる。
    /// </summary>
    public partial class Sim
    {
        public struct Box { public Vector2 c, h; }
        public readonly List<Box> boxes = new List<Box>();   // 机(通れない)
        public bool walled; public float wallX = 6.35f, wallY = 4.35f; // 壁に囲まれたステージと、その広さ
        const int ChairBounces = 4;
        float nextBoss; int volley;

        void InitOffice()
        {
            hx = 6.1f; hy = 4.2f; walled = true; player.p = new Vector2(0, -.2f);
            foreach (var c in new[] { new Vector2(-3.5f, 1.75f), new Vector2(2.7f, 2.0f), new Vector2(-2.7f, -2.0f), new Vector2(3.5f, -1.75f) })
                boxes.Add(new Box { c = c, h = new Vector2(1.15f, .42f) });
            for (int i = 0; i < 13; i++) Passenger(Kind.Walker, FreeSpot());
            for (int i = 0; i < 3; i++) Add(Kind.Bin, FreeSpot(), .28f, .4f);
            nextSpawn = 1.6f; nextBoss = 4.5f;
        }

        void OfficeDirector(float dt)
        {
            int bosses = 0, people = 0, chairs = 0; Actor spare = null;
            foreach (var a in actors)
            {
                if (a.kind == Kind.Boss && !a.leave && !a.enter) bosses++;
                if (a.kind == Kind.Chair) chairs++;
                if (a.kind == Kind.Walker && !a.leave) { people++; if (a.st == St.Walk) spare = a; }
                if (a.kind == Kind.ChairBody && a.st == St.Idle && a.age > 8) { a.dead = true; Emit(Ev.Poof, a.p, a); }
            }
            if (people > 16 && spare != null) Leave(spare);

            if (!finale && time >= FinaleAt) { finale = true; nextWave = time + 1.1f; nextSpawn = time + 3.2f; Emit(Ev.FinaleSign, Vector2.zero); }
            if (finale && time >= nextWave && time < Duration - 2.4f) { Volley(); nextWave = time + 2.7f; }
            if (time >= nextBoss && bosses < (time < 14 ? 1 : 2) && !finale)
            {
                var b = Add(Kind.Boss, new Vector2(player.p.x > 0 ? -6f : 6f, R(-.4f, .4f)), .34f, 1.5f); b.st = St.Walk; b.think = 1.1f; nextBoss = time + 4; Emit(Ev.Poof, b.p, b);
            }
            if (time >= nextSpawn && time < Duration - 2 && chairs < (time < 12 ? 1 : 2)) { SpawnChair(); nextSpawn = time + (finale ? 3.4f : Mathf.Lerp(3.3f, 1.9f, time / 26f)); }
        }

        void Leave(Actor a) { a.leave = true; a.speed = 2.6f; a.hold = 0; a.home = new Vector2(a.p.x > 0 ? 12 : -12, stage == 2 ? 0 : stage == 4 ? Mathf.Round(a.p.y / 3.05f) * 3.05f : stage == 6 ? -1.2f : a.p.y); }

        // ---- 暴走椅子 ----
        void SpawnChair()
        {
            Vector2 best = Vector2.zero; float bd = -1;
            foreach (var q in new[] { new Vector2(-5.6f, 3.7f), new Vector2(5.6f, 3.7f), new Vector2(-5.6f, -3.7f), new Vector2(5.6f, -3.7f), new Vector2(0, 3.8f), new Vector2(0, -3.8f), new Vector2(-5.8f, 0), new Vector2(5.8f, 0) })
            { var w = new Vector2(q.x * wallX / 6.35f, q.y * wallY / 4.35f); float d = Mathf.Min((w - player.p).magnitude, 6) + R(0, 3.5f); if (d > bd) { bd = d; best = w; } }
            var a = Add(Kind.Chair, best, .36f, 1.9f); a.st = St.Tele; a.t = 1.2f; a.speed = 7.6f; a.bounce = ChairBounces;
            // 壁で一度跳ね返って届く道筋を優先して探す。なければまっすぐ狙う
            int from = rng.Next(4); a.bank = 0;
            if (rng.NextDouble() < .7 && spawned > 0)
                for (int i = 0; i < 4; i++) { int m = 1 + (from + i) % 4; if (Reaches(a, ChairAim(a, m))) { a.bank = m; break; } }
            spawned++; a.aim = ChairAim(a, a.bank); Emit(Ev.Warn, a.p, a);
        }

        Vector2 ChairAim(Actor a, int bank)
        {
            var t = player.p; float X = wallX - a.r, Y = wallY - a.r; // 壁の向こうに映った主人公を狙えば、跳ね返って届く
            if (bank == 1) t.x = 2 * X - t.x; else if (bank == 2) t.x = -2 * X - t.x; else if (bank == 3) t.y = 2 * Y - t.y; else if (bank == 4) t.y = -2 * Y - t.y;
            return (t - a.p).normalized;
        }
        bool Reaches(Actor a, Vector2 dir)
        {
            Trace(a.p, dir, a.r, 15, 1, trace);
            for (int i = 1; i < trace.Count; i++) { var d = trace[i] - trace[i - 1]; float u = Mathf.Clamp01(Vector2.Dot(player.p - trace[i - 1], d) / Mathf.Max(d.sqrMagnitude, .001f)); if ((trace[i - 1] + d * u - player.p).magnitude < .5f) return i > 1; }
            return false;
        }
        readonly List<Vector2> trace = new List<Vector2>();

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

        // ---- 上司 ----
        void BossWalk(Actor a, float dt)
        {
            a.think -= dt; var d = player.p - a.p; float L = d.magnitude;
            if (a.leave) d = a.home - a.p; else if (L < 3.4f) d = Vector2.zero;
            a.v = Vector2.MoveTowards(a.v, d.normalized * (a.leave ? 3f : 2.1f), 9 * dt); a.p += a.v * dt;
            if (a.leave || a.think > 0 || L > 7.5f || player.st == St.Fly || player.st == St.Down) return;
            Trace(a.p, (player.p - a.p).normalized, .26f, L, 0, trace); if ((trace[trace.Count - 1] - player.p).magnitude > .6f) return; // 机の陰には投げない
            a.st = St.Tele; a.t = .9f; a.cone = 0; a.think = R(2.4f, 3.4f); a.owned = false; a.chain = null; Emit(Ev.Warn, a.p, a);
        }

        void Throw(Actor a)
        {
            var p = Add(Kind.Paper, a.p + a.aim * .4f, .26f, 1.2f); p.st = St.Dash; p.speed = 8.8f; p.aim = a.aim; p.v = p.aim * p.speed; p.link = a; p.enter = walled && (Mathf.Abs(p.p.x) > wallX - .3f || Mathf.Abs(p.p.y) > wallY - .3f);
            a.st = St.Walk; a.squash = -.4f; a.cone = 0; if (a.enter) { a.enter = false; Leave(a); a.home = new Vector2(a.p.x * 2, a.p.y * 2); }
            Emit(Ev.Throw, a.p, a);
        }

        /// <summary>押し付けラッシュ。壁際に並んだ上司が一斉に投げる。列の切れ目か、机の陰が安全。</summary>
        void Volley()
        {
            bool side = volley % 2 == 0; float s = rng.Next(2) * 2 - 1; int n = side ? 8 : 11, gap = rng.Next(1, n - 2);
            for (int i = 0; i < n; i++)
            {
                if (i == gap || i == gap + 1) continue; float q = Mathf.Lerp(-1, 1, i / (n - 1f));
                var a = Add(Kind.Boss, side ? new Vector2(s * 6.05f, q * 3.85f) : new Vector2(q * 5.7f, s * 4.0f), .3f, 1.5f);
                a.enter = true; a.st = St.Tele; a.t = 1.25f; a.cone = .01f; a.baseDir = a.aim = side ? new Vector2(-s, 0) : new Vector2(0, -s);
            }
            volley++; Emit(Ev.Wave, side ? new Vector2(s * 5, 0) : new Vector2(0, s * 4));
        }

        // ---- 部屋の中の歩き方(職場・食堂で共通) ----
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

        void OfficeWalls(Actor a)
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
