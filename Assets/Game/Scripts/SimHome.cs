using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ7「自宅」。親戚の集まった狭い居間。子どもは周りを回ってから頭上へ飛びつき、着地点の円が危ない。
    /// ロボット掃除機は跳ね返り続け、猫が横切る。終盤は、今日会った人が全員やって来る。
    /// </summary>
    public partial class Sim
    {
        public const float LeapTime = .95f, LeapR = 1.2f;
        float nextCat = 6f; int stars;

        void InitHome()
        {
            hx = 5.05f; hy = 3.6f; wallX = 5.3f; wallY = 3.85f; walled = true; player.p = new Vector2(0, -1.2f);
            boxes.Add(new Box { c = new Vector2(-2.2f, .7f), h = new Vector2(.95f, .5f) });   // こたつ
            boxes.Add(new Box { c = new Vector2(2.8f, 2.1f), h = new Vector2(1.2f, .4f) });   // ソファ
            for (int i = 0; i < 9; i++) Passenger(Kind.Walker, FreeSpot());
            for (int i = 0; i < 4; i++) Add(Kind.Orange, FreeSpot(), .15f, .06f);
            var v = Add(Kind.Vac, new Vector2(3.5f, -2.4f), .34f, 2f); v.age = 1; Vacuum(v);
            Kid(new Vector2(-4, -2.5f), 2.2f); nextSpawn = 99;
        }

        void Kid(Vector2 p, float wait) { var a = Add(Kind.Kid, p, .26f, .8f); a.st = St.Walk; a.think = wait; a.blast = LeapR; Emit(Ev.Poof, p, a); }
        void Vacuum(Actor v) { v.st = St.Dash; v.speed = 3.7f; v.bounce = 999; v.hits = 0; v.rot = 0; v.scored = v.owned = false; v.minGap = 99; v.chain = null; v.think = 0; float s = rng.Next(2) * 2 - 1; v.aim = new Vector2(v.p.x > 0 ? -1 : 1, s * R(.5f, .9f)).normalized; v.v = v.aim * v.speed; }

        void HomeDirector(float dt)
        {
            Tidy(8, 11, dt); int kids = 0;
            for (int i = 0, n = actors.Count; i < n; i++)
            {
                var a = actors[i]; if (a.kind == Kind.Kid) kids++;
                if (a.kind == Kind.Vac && a.st == St.Idle) { a.think += dt; if (a.think > 2.5f) { Vacuum(a); Emit(Ev.Poof, a.p, a); } }
            }
            if (kids < (time < 9 ? 1 : time < 20 ? 2 : 3)) Kid(new Vector2(player.p.x > 0 ? -4.4f : 4.4f, -2.8f), 1.2f);
            if (!finale && time >= FinaleAt) { finale = true; nextSpawn = time + 1.2f; nextCat = time + 4; Emit(Ev.FinaleSign, Vector2.zero); }
            if (time >= nextCat && time < Duration - 1.5f)
            {
                var a = Add(Kind.Cat, Door(), .26f, .7f); a.st = St.Tele; a.t = .85f; a.speed = 8.4f; a.enter = true; a.aim = (player.p - a.p).normalized; Emit(Ev.Warn, a.p, a);
                nextCat = time + (finale ? 3.6f : Mathf.Lerp(3.8f, 2.4f, time / 28f));
            }
            if (finale && time >= nextSpawn && time < Duration - 1.6f) { Star(stars++); nextSpawn = time + 1.05f; }
        }

        Vector2 Door() { int k = rng.Next(5); float y = Mathf.Clamp(player.p.y + R(-1.6f, 1.6f), -hy + .4f, hy - .5f); return k < 2 ? new Vector2(-wallX - .9f, y) : k < 4 ? new Vector2(wallX + .9f, y) : new Vector2(R(-3.5f, 3.5f), -wallY - 1f); }

        /// <summary>今日会った人が順番にやって来る。</summary>
        void Star(int i)
        {
            Kind[] cast = { Kind.Student, Kind.Boss, Kind.Tray, Kind.Bike, Kind.Drunk, Kind.Big, Kind.Student, Kind.Chair, Kind.Boss, Kind.Crowd };
            var k = cast[i % cast.Length]; if (k == Kind.Drunk) { Drunk(wallX + .9f); actors[actors.Count - 1].enter = true; return; }
            if (k == Kind.Chair) { SpawnChair(); return; }
            var p = Door(); var a = Add(k, p, k == Kind.Big ? .6f : k == Kind.Bike ? .42f : .31f, k == Kind.Big ? 5 : k == Kind.Bike ? 2.6f : 1.2f);
            a.st = St.Tele; a.enter = true; a.t = k == Kind.Big ? 1.1f : .95f; a.speed = k == Kind.Big ? 5.6f : k == Kind.Bike ? 6.6f : k == Kind.Student ? 8.6f : 7.2f; a.aim = (player.p - p).normalized; Emit(Ev.Warn, p, a);
        }

        void KidWalk(Actor a, float dt)
        {
            if (a.wind > 0)
            {   // 空中。着地点は飛んだ時点で決まっている
                a.wind -= dt; float u = Mathf.Clamp01(1 - a.wind / LeapTime); a.p = Vector2.Lerp(a.home, a.goal, u); a.z = Mathf.Sin(u * Mathf.PI) * 1.9f; a.v = (a.goal - a.home) / LeapTime;
                if (a.wind <= 0) { a.wind = a.z = 0; a.v = Vector2.zero; a.think = R(1.5f, 2.6f) * (finale ? 1.3f : 1); a.squash = .6f; Swing(a, LeapR); }
                return;
            }
            a.think -= dt; var d = a.p - player.p; float L = Mathf.Max(d.magnitude, .1f); bool up = player.st != St.Fly && player.st != St.Down;
            if (a.think <= 0 && up && L < 4.2f && invuln < .6f)
            {
                a.home = a.p; var g = player.p + player.v * .2f; a.goal = new Vector2(Mathf.Clamp(g.x, -hx + .3f, hx - .3f), Mathf.Clamp(g.y, -hy + .3f, hy - .3f)); a.wind = LeapTime; Emit(Ev.Leap, a.p, a); return;
            }
            float s = a.seed % 2 == 0 ? 1 : -1; var q = player.p + (d / L * .75f + new Vector2(-d.y, d.x) / L * s * .65f).normalized * 2.3f; // 周りをぐるぐる回る
            a.v = Vector2.MoveTowards(a.v, (q - a.p).normalized * 3.5f, 18 * dt); a.p += a.v * dt;
        }
    }
}
