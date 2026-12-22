using UnityEngine;

namespace Bujini
{
    /// <summary>
    /// ステージ1「朝の通勤」。交差点で突進をかわす。終盤は信号が変わり、人の波が押し寄せる。
    /// </summary>
    public partial class Sim
    {
        void InitCommute()
        {
            // 連鎖の素になる物を、主人公の初期位置を避けて置く
            Vector2[] spots = { new Vector2(-4.4f, 2.9f), new Vector2(4.1f, 3.1f), new Vector2(-3.9f, -3.2f), new Vector2(4.5f, -2.7f), new Vector2(0.3f, 3.7f), new Vector2(0.5f, -4.0f) };
            int cart = rng.Next(4);
            for (int i = 0; i < spots.Length; i++)
            {
                var s = spots[i] + new Vector2(R(-.5f, .5f), R(-.4f, .4f));
                if (i == cart) { Add(Kind.Cart, s, .62f, 2f); continue; }
                if (i == (cart + 2) % 4) { Add(Kind.Bin, s, .33f, .5f); Add(Kind.Bin, s + new Vector2(.72f, .05f), .33f, .5f); continue; }
                int c = 3;
                for (int k = 0; k < c; k++) Add(Kind.Cone, s + new Vector2((k - 1) * .62f, (k % 2) * .3f), .22f, .2f);
            }
            for (int i = 0; i < 26; i++) SpawnWalker(true);
        }

        void SpawnWalker(bool anywhere)
        {
            bool horiz = rng.NextDouble() < .62;
            float dir = rng.Next(2) == 0 ? -1 : 1;
            Vector2 p = horiz ? new Vector2(-dir * FarX, R(-HY + .3f, HY - .3f)) : new Vector2(R(-HX + .4f, HX - .4f), -dir * FarY);
            if (anywhere)
            {
                if (horiz) p.x = R(-FarX, FarX); else p.y = R(-FarY, FarY);
                if (p.magnitude < 2.2f) p += (p.sqrMagnitude < .01f ? Vector2.up : p.normalized) * 2.4f;
            }
            var a = Add(Kind.Walker, p, .3f, 1f);
            a.st = St.Walk; a.speed = R(1.0f, 1.9f);
            a.aim = horiz ? new Vector2(dir, 0) : new Vector2(0, dir);
        }

        // ---- 突進してくる人たち ----
        void SpawnCharger(Kind k)
        {
            int side = rng.Next(10); // 左右を多めに
            Vector2 p = side < 4 ? new Vector2(-7.3f, R(-HY + .6f, HY - .6f)) : side < 8 ? new Vector2(7.3f, R(-HY + .6f, HY - .6f))
                : side == 8 ? new Vector2(R(-HX + 1, HX - 1), 6.4f) : new Vector2(R(-HX + 1, HX - 1), -6.4f);
            Actor a;
            switch (k)
            {
                case Kind.Bike: a = Add(k, p, .42f, 2.6f); a.speed = 7.2f; a.t = .95f; break;
                case Kind.Big: a = Add(k, p, .62f, 5f); a.speed = 6.0f; a.t = 1.15f; break;
                case Kind.Dog:
                    a = Add(k, p, .27f, .6f); a.speed = 6.6f; a.t = .9f;
                    var o = Add(Kind.Owner, p + p.normalized * 1.3f, .3f, 1f);
                    o.st = St.Tele; o.t = 99; o.link = a; a.link = o;
                    break;
                default: a = Add(k, p, .31f, 1.2f); a.speed = R(8.6f, 9.8f); a.t = .9f; break;
            }
            a.st = St.Tele;
            a.aim = (player.p - p).normalized;
            Emit(Ev.Warn, p, a);
        }

        void SpawnWave()
        {
            int side = wave % 4 == 0 ? 0 : wave % 4 == 1 ? 1 : wave % 4 == 2 ? 2 : 0;
            bool horiz = side < 2;
            float dir = side == 0 ? 1 : -1;
            float half = horiz ? HY - .35f : HX - .35f;
            int count = horiz ? 9 : 11;
            int gap = rng.Next(0, count - 1), gap2 = (gap + 4 + rng.Next(2)) % (count - 1);
            for (int i = 0; i < count; i++)
            {
                if (i == gap || i == gap + 1 || i == gap2 || i == gap2 + 1) continue;
                float q = Mathf.Lerp(-half, half, i / (count - 1f)) + R(-.06f, .06f);
                float back = (horiz ? FarX : FarY) + R(0, .9f);
                var a = Add(Kind.Crowd, horiz ? new Vector2(-dir * back, q) : new Vector2(q, -dir * back), .31f, 1.1f);
                a.st = St.Dash; a.speed = 6.6f; a.aim = horiz ? new Vector2(dir, 0) : new Vector2(0, dir); a.v = a.aim * a.speed;
            }
            Emit(Ev.Wave, horiz ? new Vector2(-dir * HX, 0) : new Vector2(0, -dir * HY), null, side);
            wave++;
        }

        void CommuteDirector(float dt)
        {
            int walkers = 0;
            foreach (var a in actors) if (a.kind == Kind.Walker) walkers++;
            if (walkers < 28 && rng.NextDouble() < dt * 5) SpawnWalker(false);

            if (!finale && time >= FinaleAt) { finale = true; nextWave = time + 1.0f; nextSpawn = time + 3f; Emit(Ev.FinaleSign, Vector2.zero); }
            if (finale && time >= nextWave && time < Duration - 2.2f) { SpawnWave(); nextWave = time + 2.5f; }
            if (time >= nextSpawn && time < Duration - 1.2f)
            {
                spawned++;
                int roll = rng.Next(100);
                Kind k = Kind.Student;
                if (spawned == 3) k = Kind.Bike; else if (spawned == 6) k = Kind.Dog; else if (spawned == 9) k = Kind.Big;
                else if (spawned > 3 && roll < 28) k = Kind.Bike;
                else if (spawned > 6 && roll < 46) k = Kind.Dog;
                else if (spawned > 9 && roll < 60) k = Kind.Big;
                SpawnCharger(k);
                if (!finale && time > 19 && roll % 3 == 0) SpawnCharger(Kind.Student);
                nextSpawn = time + (finale ? 2.6f : Mathf.Lerp(2.1f, 1.05f, time / 26f)) * R(.85f, 1.15f);
            }
        }

        // ---- 犬の飼い主はリードに引かれて走る ----
        void Leash(Actor o, float dt)
        {
            var d = o.link;
            if (d == null || d.dead || d.st == St.Fly || d.st == St.Down) { Launch(o, o.v * .8f, 5); return; }
            var to = d.p - o.p; float L = to.magnitude;
            if (L > 1.35f) o.v = Vector2.Lerp(o.v, to / L * Mathf.Max(d.v.magnitude, 1f) * (1 + (L - 1.35f) * .9f), 14 * dt);
            else o.v *= 1 - 2f * dt;
            o.p += o.v * dt;
        }
    }
}
