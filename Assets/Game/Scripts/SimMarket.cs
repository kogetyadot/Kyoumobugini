using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ5「スーパー」。店内放送で主人公が半額になり、客が追ってきて飛びつく。
    /// 飛びつきは避けられると勝手に転ぶ。通路を走るカートと缶の山が、巻き込む相手になる。
    /// </summary>
    public partial class Sim
    {
        public float mark;                       // 半額の残り時間
        float nextMark = 4.5f, lungeCd; int marks;
        static readonly float[] AisleY = { 3.05f, 0, -3.05f }, GapX = { -5.5f, 0, 5.5f };
        static readonly Vector2[] TowerAt = { new Vector2(.1f, 1.62f), new Vector2(-.1f, -1.62f), new Vector2(5.9f, 1.62f), new Vector2(-5.9f, -1.62f) };
        readonly float[] towerT = new float[4]; readonly Actor[] towers = new Actor[4];

        void InitMarket()
        {
            hx = 6.1f; hy = 4.2f; walled = true; player.p = new Vector2(0, -.1f);
            foreach (float x in new[] { -2.95f, 2.95f }) foreach (float y in new[] { 1.62f, -1.62f }) boxes.Add(new Box { c = new Vector2(x, y), h = new Vector2(1.75f, .34f) });
            for (int i = 0; i < 4; i++) towers[i] = Add(Kind.Tower, TowerAt[i], .42f, 1.5f);
            for (int i = 0; i < 14; i++) Passenger(Kind.Walker, FreeSpot());
            nextSpawn = 1.6f;
        }

        void MarketDirector(float dt)
        {
            Tidy(13, 17, dt); lungeCd -= dt;
            for (int i = 0; i < 4; i++) // 崩れた缶の山は、しばらくすると積み直される
            {
                if (!towers[i].dead) continue; towerT[i] += dt;
                if (towerT[i] > 7 && (player.p - TowerAt[i]).magnitude > 1.5f) { towerT[i] = 0; towers[i] = Add(Kind.Tower, TowerAt[i], .42f, 1.5f); Emit(Ev.Poof, TowerAt[i], towers[i]); }
            }
            if (!finale && time >= FinaleAt) { finale = true; nextMark = time + 1; nextSpawn = time + 2.4f; Emit(Ev.FinaleSign, Vector2.zero); }
            if (mark > 0) { mark -= dt; if (mark <= 0) { foreach (var a in actors) a.chase = false; Emit(Ev.Mark, player.p, player, 0); } }
            else if (time >= nextMark && time < Duration - 3) { marks++; mark = finale ? Left : 6.5f; nextMark = time + 11f; Hunt(finale ? 10 : 4 + marks); Emit(Ev.Mark, player.p, player, 1); }
            if (finale && mark > 0 && rng.NextDouble() < dt * 1.5f) Hunt(10);

            if (time >= nextSpawn && time < Duration - 1.5f)
            {
                spawned++; int near = 0; for (int i = 1; i < 3; i++) if (Mathf.Abs(player.p.y - AisleY[i]) < Mathf.Abs(player.p.y - AisleY[near])) near = i;
                int s = rng.Next(2) * 2 - 1; Trolley(AisleY[near], s);
                if (time > 15 && spawned % 2 == 0) Trolley(AisleY[(near + 1 + rng.Next(2)) % 3], -s);
                nextSpawn = time + Mathf.Lerp(2.9f, 1.8f, time / 28f);
            }
        }

        /// <summary>通路の中で主人公のいる高さへ走る。壁際に張り付いていても当たる。</summary>
        void Trolley(float y, int s)
        {
            var a = Add(Kind.Trolley, new Vector2(-s * 7.3f, y + Mathf.Clamp(player.p.y - y + R(-.3f, .3f), -.62f, .62f)), .42f, 2.8f);
            Arm(a, new Vector2(s, 0), .01f, R(6.8f, 7.8f), 1.05f); a.age = 0; a.goal = a.p + a.aim * 14.6f; Emit(Ev.Warn, a.p, a);
        }

        /// <summary>近い順に n 人が追いかけ始める。</summary>
        void Hunt(int n)
        {
            foreach (var a in actors) if (a.chase) n--;
            while (n-- > 0)
            {
                Actor best = null; float bd = 1e9f;
                foreach (var a in actors) if (a.kind == Kind.Walker && !a.chase && !a.leave && (a.p - player.p).sqrMagnitude < bd) { bd = (a.p - player.p).sqrMagnitude; best = a; }
                if (best == null) return; best.chase = true;
            }
        }

        void Chase(Actor a, float dt)
        {
            var to = player.p - a.p; float L = to.magnitude; bool up = player.st != St.Fly && player.st != St.Down;
            Trace(a.p, to / Mathf.Max(L, .01f), .2f, L, 0, trace); bool clear = (trace[trace.Count - 1] - player.p).magnitude < .4f;
            if (up && invuln < .5f && clear && L < 2.3f && L > .9f && lungeCd <= 0)
            {
                lungeCd = finale ? .32f : .5f; Arm(a, to / L, 75, 8.8f, .52f); a.lunge = true; Emit(Ev.Lunge, a.p, a); return;
            }
            var goal = player.p;
            if (!clear)
            {   // 棚の切れ目を回り込む
                float g = 0, bd = 99; foreach (float x in GapX) { float d = Mathf.Abs(a.p.x - x) + Mathf.Abs(player.p.x - x); if (d < bd) { bd = d; g = x; } }
                goal = Mathf.Abs(a.p.x - g) > .45f ? new Vector2(g, a.p.y) : new Vector2(g, player.p.y);
            }
            else if (L < 1.1f) goal = a.p; // 密着はせず、飛びつく間合いを取る
            var v = goal - a.p; a.v = Vector2.MoveTowards(a.v, v.magnitude < .1f ? Vector2.zero : v.normalized * (4.1f + a.seed % 7 * .12f), 22 * dt); a.p += a.v * dt;
        }

        // ---- 部屋もののステージで共通の後片付け ----
        /// <summary>人数を min〜max に保ち、転がった物を片付ける。</summary>
        void Tidy(int min, int max, float dt)
        {
            int people = 0; Actor spare = null;
            foreach (var a in actors)
            {
                if (a.kind == Kind.Walker && !a.leave) { people++; if (a.st == St.Walk && !a.chase) spare = a; }
                if (a.st == St.Idle && a.age > (a.kind == Kind.Orange ? 5 : 8) && (a.kind == Kind.ChairBody || a.kind == Kind.TrolleyBody || a.kind == Kind.BikeBody || a.kind == Kind.Umbrella || a.kind == Kind.Sign || stage == 4 && a.kind == Kind.Orange)) { a.dead = true; Emit(Ev.Poof, a.p, a); }
            }
            if (people > max && spare != null) Leave(spare);
            if (people < min && rng.NextDouble() < dt * 1.5f)
            {
                var a = Passenger(Kind.Walker, new Vector2((rng.Next(2) * 2 - 1) * (wallX + .7f), AisleY[rng.Next(3)] * .8f)); a.enter = true; a.home = FreeSpot(); a.speed = 1.6f; a.think = 5;
            }
        }
    }
}
