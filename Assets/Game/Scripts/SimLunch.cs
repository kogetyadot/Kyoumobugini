using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ4「昼休み」。食堂の行列が動く壁になり、こぼれた汁で床が滑る。
    /// かわして作った水たまりは自分の罠になり、走ってくる人を転ばせると得点になる。
    /// 終盤は、主人公の足元に現れる最後のプリンへ全員が殺到する。
    /// </summary>
    public partial class Sim
    {
        public class Puddle { public Vector2 p; public float r, t, cool, age; public bool owned; public int n; }
        public readonly List<Puddle> puddles = new List<Puddle>();
        public static readonly float[] LaneX = { -4.5f, -1.5f, 1.5f, 4.5f };
        public const float PuddingTele = 1.3f;
        public Vector2 pudding; public float puddingT = -1;  // 残り時間。0未満なら出ていない
        readonly int[] lane = { 0, 1, 3 };                    // 3本の行列がいる列。1列だけ空いている
        int shifts;
        static readonly float[] ShiftAt = { 6.5f, 12f, 17f, 21.5f, 26f, 29.5f };

        void InitLunch()
        {
            hx = 6f; hy = 4.2f; player.p = new Vector2(0, -1.6f);
            for (int q = 0; q < 3; q++) for (int i = 0; i < 4; i++) { var a = Passenger(Kind.Walker, Vector2.zero); a.line = 1 + q * 5 + i; a.p = a.home = Slot(a); a.aim = Vector2.up; }
            for (int i = 0; i < 5; i++) { var a = Passenger(Kind.Walker, Vector2.zero); a.p = a.home = new Vector2(R(-5.5f, 5.5f), R(-3.9f, -2.2f)); }
            puddles.Add(new Puddle { p = new Vector2(2.6f, -1.4f), r = .8f, t = 12 });
            nextSpawn = 1.5f;
        }

        Vector2 Slot(Actor a) => new Vector2(LaneX[lane[(a.line - 1) / 5]], 3.85f - (a.line - 1) % 5 * .74f);

        void LunchDirector(float dt)
        {
            int people = 0; Actor spare = null; foreach (var a in actors) if (a.kind == Kind.Walker && a.line == 0 && !a.leave) { people++; if (a.st == St.Walk) spare = a; }
            if (people > 8 && spare != null) Leave(spare);
            if (puddingT >= 0) puddingT -= dt;

            if (shifts < ShiftAt.Length && time >= ShiftAt[shifts]) { shifts++; Shift(); }
            if (!finale && time >= FinaleAt) { finale = true; nextWave = time + 1.1f; nextSpawn = time + 2.6f; Emit(Ev.FinaleSign, Vector2.zero); }
            if (finale && time >= nextWave && time < Duration - 2.6f) { Pudding(); nextWave = time + 3.1f; }
            if (time >= nextSpawn && time < Duration - 1.4f)
            {
                spawned++; Runner(spawned % 4 == 0 ? Kind.Student : Kind.Tray);
                if (!finale && time > 15 && spawned % 3 == 0) Runner(Kind.Student); // 後半は二人同時に来る
                nextSpawn = time + (finale ? 2.2f : Mathf.Lerp(1.9f, .95f, time / 24f)) * R(.85f, 1.15f);
            }
        }

        void Runner(Kind k)
        {
            int side = rng.Next(10); float y = Mathf.Clamp(player.p.y + R(-2.2f, 1.2f), -3.7f, 1.2f); // 行列に遮られず届く高さから来る
            Vector2 p = side < 4 ? new Vector2(-7.3f, y) : side < 8 ? new Vector2(7.3f, y) : new Vector2(R(-5, 5), -5.7f);
            var a = Add(k, p, .31f, 1.2f); a.st = St.Tele; a.t = k == Kind.Tray ? 1f : .9f; a.speed = k == Kind.Tray ? R(6.6f, 7.6f) : R(8.4f, 9.4f);
            a.aim = (player.p - p).normalized; Emit(Ev.Warn, p, a);
        }

        /// <summary>空いている列へ、隣の行列がまるごと横へ走る。</summary>
        void Shift()
        {
            int free = 6 - lane[0] - lane[1] - lane[2], q = -1;
            for (int k = 0, o = rng.Next(3); k < 3; k++) if (Mathf.Abs(lane[(o + k) % 3] - free) == 1) { q = (o + k) % 3; break; }
            if (q < 0) return; float dir = Mathf.Sign(free - lane[q]); lane[q] = free;
            foreach (var a in actors)
            {
                if (a.line == 0 || (a.line - 1) / 5 != q || a.st != St.Walk) continue;
                Arm(a, new Vector2(dir, 0), .01f, 6f, 1.15f); a.goal = new Vector2(LaneX[free], a.p.y); a.hasGoal = true;
            }
            Emit(Ev.Queue, new Vector2(LaneX[free], 2.2f), null, dir > 0 ? 1 : 0);
        }

        void Pudding()
        {
            pudding = player.p; puddingT = PuddingTele + 1.3f; float gap = R(0, 360); int n = 0;
            for (int i = 0; i < 9; i++)
            {   // 外からも来る。1方向だけは必ず空ける
                float an = gap + 45 + i * 33.75f; var d = new Vector2(Mathf.Cos(an * Mathf.Deg2Rad), Mathf.Sin(an * Mathf.Deg2Rad)); var p = pudding + d * R(5.4f, 6.6f);
                if (p.y > 3.9f || Mathf.Abs(p.x) > 8.5f) continue; Rusher(Add(Kind.Student, p, .31f, 1.1f));
            }
            foreach (var a in actors)
            {
                if (a.st != St.Walk || a.kind != Kind.Walker || a.leave || n >= 10) continue; var d = a.p - pudding;
                if (d.magnitude < 1.7f || Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, gap)) < 30) continue;
                n++; Rusher(a);
            }
            Emit(Ev.Pudding, pudding);
        }
        void Rusher(Actor a)
        {
            var d = pudding - a.p; Arm(a, d.normalized, .01f, R(6.4f, 7.4f), PuddingTele + R(0, .3f)); a.goal = pudding + d.normalized * 2.6f; a.hasGoal = true; // 勢い余って通り過ぎる
        }

        void Spill(Vector2 p, bool owned)
        {
            if (Mathf.Abs(p.x) > 7 || Mathf.Abs(p.y) > 5) return; p.y = Mathf.Min(p.y, 3.6f);
            if (puddles.Count >= 6) puddles.RemoveAt(0);
            puddles.Add(new Puddle { p = p, r = .85f, t = 8, owned = owned }); Emit(Ev.Spill, p, null, owned ? 1 : 0);
        }

        void StepPuddles(float dt)
        {
            for (int k = puddles.Count - 1; k >= 0; k--)
            {
                var q = puddles[k]; q.t -= dt; q.age += dt; q.cool -= dt; if (q.t <= 0) { puddles.RemoveAt(k); continue; }
                if (q.cool > 0) continue;
                for (int i = 0, n = actors.Count; i < n; i++)
                {
                    var a = actors[i]; if (a == player || !a.Charging || a.Prop || a.dead) continue;
                    var d = a.p - q.p; d.y *= 1.4f; if (d.magnitude > q.r * .85f) continue;
                    a.owned |= q.owned; a.scored = true; var c = a.chain ??= NewChain(a); if (q.owned) { c.byPlayer = true; comboT = combo > 0 ? ComboTime : 0; } // 罠が決まるとコンボも延びる
                    Launch(a, a.v * .85f, 5.5f); Emit(Ev.Slip, a.p, a); Victim(c, a); q.cool = .12f; if (++q.n >= 4) q.t = Mathf.Min(q.t, .5f); break;
                }
            }
        }
        public bool OnPuddle(Vector2 p) { foreach (var q in puddles) { var d = p - q.p; d.y *= 1.4f; if (d.magnitude < q.r * .9f) return true; } return false; }

        void LunchWalls(Actor a)
        {
            if (Mathf.Abs(a.p.x) > 10 || a.p.y < -8.5f) { if (a.line > 0) { a.p = new Vector2(a.p.x > 0 ? 9.5f : -9.5f, Mathf.Max(a.p.y, -8)); a.v = Vector2.zero; } else a.dead = true; return; }
            if (a.p.y <= hy + .1f) return; a.p.y = hy + .1f; // 奥はカウンター
            if (a.Charging && a.aim.y > .2f) { Emit(Ev.Wall, a.p, a); Launch(a, new Vector2(a.v.x * .4f, -a.v.y * .4f), 4.5f); }
            else if (a.st == St.Fly && a.v.y > 0) a.v.y *= -.5f;
        }
    }
}
