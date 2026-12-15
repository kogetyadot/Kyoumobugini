using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    public enum Kind { Player, Walker, Student, Bike, Dog, Owner, Big, Crowd, Pack, Chair, Boss, Tray, Trolley, Drunk, Kid, Cat, Cone, Bin, Cart, Orange, BikeBody, Case, ChairBody, Paper, Bowl, Desk, Umbrella, Sign, Tower, Vac, TrolleyBody }
    public enum St { Idle, Walk, Tele, Dash, Stumble, Fly, Down }
    public enum Ev { Warn, Dash, NearMiss, Stumble, Impact, ChainEnd, PlayerHit, PlayerUp, Slip, Burst, FinaleSign, Wave, Land, End, Lurch, LurchGo, WindUp, Swing, Doors, Wall, Bounce, Throw, Papers, Poof, Queue, Pudding, Spill, Mark, Lunge, Gust, GustGo, Leap }

    /// <summary>ひと続きの玉突き事故。byPlayer なら得点になる。</summary>
    public class Chain
    {
        public int n, score;
        public float last;
        public bool byPlayer, closed;
        public Vector2 pos;
        public Kind starter;
    }

    public class Actor
    {
        public Kind kind; public St st;
        public Vector2 p, v, aim, home;
        public float z, vz, r, mass, speed, t, age, rot, spin, squash, phase, minGap = 99, flash, veer;
        public int skin, hits, face = 1, seed;
        public bool owned, scored, dead;
        // 満員電車用: cone=狙いの許容角 wind/swing=リュック hold=踏ん張り enter/leave=乗降中 seat=座席の客
        public float cone, wind, swing, hold, think; public Vector2 baseDir; public bool enter, leave, seat;
        // 職場・食堂用: bounce=残りの跳ね返り bank=狙う壁 line=行列の番号(1から) goal=走って止まる場所
        public int bounce, bank, line; public Vector2 goal; public bool hasGoal;
        // スーパー: chase=追跡中 lunge=飛びつき / 帰宅: amp・freq=軌道のうねり dist=進んだ距離 / blast=周囲への攻撃の半径
        public bool chase, lunge; public float amp, freq, dist, blast;
        public Chain chain;
        public Actor link, prey;
        public bool Human => kind < Kind.Cone && kind != Kind.Dog && kind != Kind.Cat;
        public bool Prop => kind >= Kind.Cone;
        public bool Charging => st == St.Dash || st == St.Stumble;
    }

    public struct Event { public Ev type; public Vector2 pos; public int n, pts, tier; public Actor a; public Chain chain; }

    public struct LogEntry { public float t; public Ev type; public Kind kind; public int n, tier; }

    /// <summary>
    /// ゲームのルール本体。描画・音・入力に依存しない。
    /// 核: 突進を引きつけてかわす → 相手がよろける → 近くの人や物へ突っ込み連鎖する。
    /// </summary>
    public partial class Sim
    {
        // ---- 調整用の値 ----
        public const float HX = 6f, HY = 5f;          // 主人公が動ける範囲
        public const float Duration = 45f, FinaleAt = 32f;
        public const float PlayerSpeed = 5.8f, PlayerAccel = 75f, PlayerR = 0.27f;
        public const float NearGap = 0.80f, TightGap = 0.48f, PaperGap = 0.22f; // ニアミス3段階
        public const float ComboTime = 3.4f;
        public const float FarX = 15.5f, FarY = 14.5f;

        public readonly List<Actor> actors = new List<Actor>(160);
        public readonly List<Event> events = new List<Event>(32);
        public readonly List<LogEntry> log = new List<LogEntry>();
        readonly List<Chain> chains = new List<Chain>();
        readonly System.Random rng;

        public Actor player;
        public float time, comboT, invuln;
        public int score, combo, maxCombo, nearMisses, papers, hits, maxChain, victims, nearPts, chainPts;
        public bool over, finale;
        float nextSpawn = 1.6f, nextWave;
        int spawned, wave;

        public int Mult => Mathf.Min(8, 1 + combo / 2);
        public float Left => Mathf.Max(0, Duration - time);

        public Sim(int seed, int stage = 0)
        {
            rng = new System.Random(seed);
            player = Add(Kind.Player, new Vector2(0, -0.6f), PlayerR, 1f);
            player.st = St.Walk; this.stage = stage;
            if (stage == 1) { InitTrain(); return; }
            if (stage == 2) { InitOffice(); return; }
            if (stage == 3) { InitLunch(); return; }
            if (stage == 4) { InitMarket(); return; }
            if (stage == 5) { InitStorm(); return; }
            if (stage == 6) { InitHome(); return; }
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

        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        Actor Add(Kind k, Vector2 p, float r, float mass)
        {
            var a = new Actor { kind = k, p = p, r = r, mass = mass, skin = rng.Next(1000), seed = rng.Next(1000), phase = R(0, 6.28f), home = p };
            actors.Add(a);
            return a;
        }

        void Emit(Ev t, Vector2 pos, Actor a = null, int n = 0, int pts = 0, int tier = 0, Chain c = null)
            => events.Add(new Event { type = t, pos = pos, a = a, n = n, pts = pts, tier = tier, chain = c });

        void Log(Ev t, Kind k, int n = 0, int tier = 0) => log.Add(new LogEntry { t = time, type = t, kind = k, n = n, tier = tier });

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

        void Director(float dt)
        {
            if (stage == 1) { TrainDirector(dt); return; }
            if (stage == 2) { OfficeDirector(dt); return; }
            if (stage == 3) { LunchDirector(dt); return; }
            if (stage == 4) { MarketDirector(dt); return; }
            if (stage == 5) { StormDirector(dt); return; }
            if (stage == 6) { HomeDirector(dt); return; }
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

        // ---- 1ステップ ----
        public void Step(float dt, Vector2 input)
        {
            if (over) return;
            time += dt;
            if (time >= Duration) { over = true; foreach (var c in chains) Close(c); Emit(Ev.End, player.p); return; }
            Director(dt);
            comboT -= dt; invuln -= dt;
            if (comboT <= 0 && combo > 0) combo = 0;

            StepPlayer(dt, input);
            for (int i = 0; i < actors.Count; i++) if (actors[i] != player) StepActor(actors[i], dt);
            if (puddles.Count > 0) StepPuddles(dt);
            if (stage == 5) StepWind(dt);
            Collide(); KeepIn();
            NearMissCheck();

            for (int i = chains.Count - 1; i >= 0; i--)
                if (time - chains[i].last > 1.1f) { Close(chains[i]); chains.RemoveAt(i); }
            actors.RemoveAll(a => a.dead);
        }

        void Close(Chain c)
        {
            if (c.closed) return; c.closed = true;
            if (!c.byPlayer || c.n < 3) return;
            Log(Ev.ChainEnd, c.starter, c.n);
            Emit(Ev.ChainEnd, c.pos, null, c.n, c.score, 0, c);
        }

        void StepPlayer(float dt, Vector2 input)
        {
            var a = player; a.age += dt; a.flash = Mathf.MoveTowards(a.flash, 0, dt * 5); a.squash = Mathf.MoveTowards(a.squash, 0, dt * 4);
            if (a.st == St.Fly) { Ballistic(a, dt); }
            else if (a.st == St.Down)
            {
                a.t -= dt;
                if (a.t <= 0) { a.st = St.Walk; a.rot = 0; a.v = Vector2.zero; invuln = 1.5f; a.squash = -.5f; Emit(Ev.PlayerUp, a.p, a); }
            }
            else
            {
                input = Vector2.ClampMagnitude(input, 1);
                a.v = Vector2.MoveTowards(a.v, input * PlayerSpeed, (puddles.Count > 0 && OnPuddle(a.p) ? 8 : PlayerAccel) * dt); // 汁の上では踏ん張れない
                a.p += a.v * dt;
                if (input.sqrMagnitude > .02f) { a.aim = input.normalized; if (Mathf.Abs(input.x) > .1f) a.face = input.x > 0 ? 1 : -1; }
                a.phase += a.v.magnitude * dt * 3.4f;
            }
            if (a.v.sqrMagnitude > 4 && a.st == St.Walk) lastMove = time;
            KeepIn();
        }
        float lastMove;
        /// <summary>主人公を動ける範囲に収める。人に押された後にも必ず呼ぶ。</summary>
        void KeepIn()
        {
            var a = player; a.p.x = Mathf.Clamp(a.p.x, -hx + .2f, hx - .2f); a.p.y = Mathf.Clamp(a.p.y, -hy + .1f, hy - .2f);
            if (walled && a.z < .75f) Solid(ref a.p, a.r * .85f, true, out _);
        }

        void Ballistic(Actor a, float dt)
        {
            a.p += a.v * dt; a.z += a.vz * dt; a.vz -= 24f * dt; a.rot += a.spin * dt;
            if (a.z <= 0)
            {
                a.z = 0;
                if (a.vz < -3.2f) { a.vz *= -.42f; a.v *= .72f; a.spin *= .6f; a.squash = .5f; if (!a.Prop || a.kind == Kind.Cart) Emit(Ev.Land, a.p, a); }
                else a.vz = 0;
                bool rolls = a.kind == Kind.Orange;
                a.v = Vector2.MoveTowards(a.v, Vector2.zero, (rolls ? 2.2f : 13f) * dt);
                if (a.v.magnitude < .5f && a.vz == 0)
                {
                    a.v = Vector2.zero; a.spin = 0;
                    if (a.Prop) { a.st = St.Idle; a.chain = null; if (a.kind != Kind.Orange) a.rot = Mathf.Round(a.rot / 90) * 90; }
                    else
                    {
                        a.st = St.Down; a.t = a == player ? .18f : R(1.1f, 2.0f);
                        a.rot = (a.rot % 360 + 360) % 360 < 180 ? 90 : -90;
                    }
                }
            }
        }

        void StepActor(Actor a, float dt)
        {
            a.age += dt; a.squash = Mathf.MoveTowards(a.squash, 0, dt * 4); a.flash = Mathf.MoveTowards(a.flash, 0, dt * 5);
            switch (a.st)
            {
                case St.Walk:
                    {
                        if (stage == 1) { TrainWalk(a, dt); break; }
                        if (stage >= 2 && stage != 5) { RoomWalk(a, dt); break; }
                        float w = a.kind == Kind.Walker ? Mathf.Sin(a.age * 1.1f + a.seed) * .35f : 0;
                        a.v = Vector2.MoveTowards(a.v, (a.aim + new Vector2(-a.aim.y, a.aim.x) * w).normalized * a.speed, 8 * dt);
                        a.p += a.v * dt;
                        // 主人公エリアの帯から外れないよう、ゆるく戻す
                        if (a.aim.x != 0) a.p.y = Mathf.Clamp(a.p.y, -HY, HY); else a.p.x = Mathf.Clamp(a.p.x, -HX, HX);
                        break;
                    }
                case St.Tele:
                    if (a.kind == Kind.Owner) { Leash(a, dt); break; }
                    a.t -= dt;
                    // 直前まで狙い続け、最後の0.24秒は向きを固定する(ここが避けどき)。飛びつく客は走る先を読むので、直前に向きを変えた人だけがかわせる
                    if (a.kind == Kind.Chair) { if (a.t > .24f) a.aim = ChairAim(a, a.bank); }
                    else if (a.t > .24f) { var to = (player.p + player.v * (a.lunge ? .24f + (player.p - a.p).magnitude / a.speed : .10f) - a.p).normalized; a.aim = a.cone > 0 ? Turn(a.baseDir, to, a.cone) : to; }
                    a.v = Vector2.zero;
                    if (a.t <= 0 && a.kind == Kind.Boss) { Throw(a); break; }
                    if (a.t <= 0) { a.st = St.Dash; a.v = a.aim * a.speed; a.squash = -.4f; a.dist = 0; if (a.lunge) { a.goal = a.p + a.aim * 3.2f; a.hasGoal = true; } Emit(Ev.Dash, a.p, a); if (a.link != null) { a.link.st = St.Dash; a.link.v = a.v; } }
                    break;
                case St.Dash:
                    if (a.kind == Kind.Owner) { Leash(a, dt); break; }
                    if (a.amp > 0) { a.dist += a.speed * dt; var q = Snake(a, a.dist); a.v = (q - a.p) / Mathf.Max(dt, 1e-5f); a.p = q; break; }
                    if (a.kind == Kind.Bike && !a.scored)
                    {
                        var to = player.p - a.p;
                        if (Vector2.Dot(to, a.aim) > 0) a.aim = Turn(a.aim, to, 42f * dt);
                    }
                    a.v = Vector2.MoveTowards(a.v, a.aim * a.speed, 30 * dt);
                    if (a.kind == Kind.Dog) a.p += new Vector2(-a.aim.y, a.aim.x) * (Mathf.Cos(a.age * 8f) * 2.6f * dt);
                    a.p += a.v * dt;
                    if (a.hasGoal && Vector2.Dot(a.goal - a.p, a.aim) < .2f && a.lunge) { a.hasGoal = false; a.scored = true; Launch(a, a.v * .5f, 3.5f); Emit(Ev.Slip, a.p, a); break; } // 飛びつきは空振りすると転ぶ
                    if (a.hasGoal && Vector2.Dot(a.goal - a.p, a.aim) < .2f) { a.hasGoal = false; a.st = St.Walk; a.v *= .3f; a.scored = true; a.cone = 0; a.think = R(.5f, 2f); a.home = a.p; }
                    break;
                case St.Stumble:
                    a.t -= dt; a.veer += dt;
                    if (a.prey == null || a.prey.dead || a.prey.st == St.Fly || a.prey.st == St.Down) a.prey = FindPrey(a);
                    if (a.prey != null) a.aim = Turn(a.aim, a.prey.p - a.p, 170f * dt);
                    a.v = a.aim * (a.speed * 1.12f);
                    a.p += a.v * dt;
                    if (a.t <= 0) { a.chain ??= NewChain(a); Launch(a, a.v * .8f, 5f); Emit(Ev.Slip, a.p, a); }
                    break;
                case St.Fly: Ballistic(a, dt); break;
                case St.Down:
                    a.t -= dt;
                    if (a.t <= 0)
                    {
                        a.rot = 0; a.chain = null; a.squash = -.4f; a.prey = null;
                        a.st = St.Walk; a.speed = a.kind == Kind.Walker ? R(1.2f, 1.9f) : 3.4f; a.owned = false; a.scored = true; a.leave = false; a.cone = 0; a.hasGoal = false; if (stage >= 1) { a.think = a.kind == Kind.Pack ? 2 : .4f; a.home = a.p; a.hold = 0; a.enter = false; a.amp = 0; if (a.kind == Kind.Boss && finale) Leave(a); }
                        a.aim = Mathf.Abs(a.p.x) / HX > Mathf.Abs(a.p.y) / HY ? new Vector2(a.p.x > 0 ? 1 : -1, 0) : new Vector2(0, a.p.y > 0 ? 1 : -1);
                    }
                    break;
            }
            if (a.Human || a.kind == Kind.Dog) { a.phase += a.v.magnitude * dt * 3.2f; if (a.st != St.Fly && Mathf.Abs(a.v.x) > .4f) a.face = a.v.x > 0 ? 1 : -1; else if (a.st == St.Tele) a.face = a.aim.x > 0 ? 1 : -1; }
            if (stage == 1) { TrainWalls(a); return; }
            if (a.kind == Kind.Bowl && a.z <= 0) { a.dead = true; Spill(a.p, a.owned || a.chain != null && a.chain.byPlayer); return; }
            if (walled) { OfficeWalls(a); return; }
            if (stage == 3) { LunchWalls(a); return; }
            if (Mathf.Abs(a.p.x) > FarX + 1.2f || Mathf.Abs(a.p.y) > FarY + 1.2f) a.dead = true;
        }

        void Leash(Actor o, float dt)
        {
            var d = o.link;
            if (d == null || d.dead || d.st == St.Fly || d.st == St.Down) { Launch(o, o.v * .8f, 5); return; }
            var to = d.p - o.p; float L = to.magnitude;
            if (L > 1.35f) o.v = Vector2.Lerp(o.v, to / L * Mathf.Max(d.v.magnitude, 1f) * (1 + (L - 1.35f) * .9f), 14 * dt);
            else o.v *= 1 - 2f * dt;
            o.p += o.v * dt;
        }

        static Vector2 Turn(Vector2 from, Vector2 to, float maxDeg)
        {
            float a = Mathf.Clamp(Vector2.SignedAngle(from, to), -maxDeg, maxDeg) * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(from.x * c - from.y * s, from.x * s + from.y * c).normalized;
        }

        /// <summary>よろけた人は前方の人や物に吸い寄せられる。狙った連鎖が成立しやすい。</summary>
        Actor FindPrey(Actor a)
        {
            Actor best = null; float bs = 1e9f;
            foreach (var o in actors)
            {
                if (o == a || o == player || o == a.link || o.kind == Kind.Orange || o.enter || o.st == St.Fly || o.st == St.Down) continue;
                var d = o.p - a.p; float L = d.magnitude;
                if (L < .5f || L > 7f) continue;
                if (Mathf.Abs(o.p.x) > HX + 1.5f || Mathf.Abs(o.p.y) > HY + 1f) continue;
                float ang = Vector2.Angle(a.aim, d); if (ang > 42) continue;
                float s = L + ang * .06f - (o.kind == Kind.Cart || o.kind == Kind.Tower ? 1.5f : 0);
                if (s < bs) { bs = s; best = o; }
            }
            return best;
        }

        Chain NewChain(Actor a)
        {
            var c = new Chain { byPlayer = a.owned, last = time, pos = a.p, starter = a.kind };
            chains.Add(c); return c;
        }

        void Launch(Actor a, Vector2 v, float up)
        {
            a.st = St.Fly; a.v = v; a.vz = up; a.z = Mathf.Max(a.z, .01f);
            a.spin = (v.x >= 0 ? -1 : 1) * R(380, 760) * (a.kind == Kind.Big ? .5f : 1);
            a.squash = .6f; a.flash = 1; a.wind = 0; a.lunge = false; a.hasGoal = false;
            if (a.kind == Kind.Bike)
            {   // 乗り手と自転車が分離する
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1;
                var b = Add(Kind.BikeBody, a.p, .4f, 1.5f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = v * .7f + new Vector2(-v.y, v.x) * .25f; b.vz = up * .8f; b.spin = -a.spin * .8f; b.z = .01f;
            }
            if (a.kind == Kind.Chair)
            {   // 椅子から投げ出される
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1; a.think = 0;
                var b = Add(Kind.ChairBody, a.p, .33f, .8f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = new Vector2(-v.y, v.x) * .5f - v * .2f; b.vz = up * .7f; b.spin = -a.spin * .7f; b.z = .01f;
            }
            if (a.kind == Kind.Tray)
            {   // どんぶりが飛ぶ。落ちた所に汁がこぼれる
                a.kind = Kind.Walker; a.think = 0;
                var b = Add(Kind.Bowl, a.p + v.normalized * .3f, .2f, .5f); b.chain = a.chain; b.owned = a.owned;
                b.st = St.Fly; b.v = v * .6f; b.vz = 6; b.z = .95f; b.spin = a.spin * .5f;
            }
            if (a.kind == Kind.Trolley)
            {
                a.kind = Kind.Walker; a.r = .3f; a.mass = 1; a.think = 0;
                var b = Add(Kind.TrolleyBody, a.p + v.normalized * .4f, .4f, 1.6f); b.chain = a.chain; b.owned = a.owned; b.st = St.Fly; b.v = v * .8f; b.vz = up * .6f; b.spin = -a.spin * .6f; b.z = .01f;
            }
            if (a.kind == Kind.Tower)
            {   // 缶の山が崩れる
                a.dead = true; Emit(Ev.Burst, a.p, a);
                for (int i = 0; i < 12; i++)
                {
                    float an = i / 12f * 6.283f + R(-.2f, .2f); var d = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); var o = Add(Kind.Orange, a.p + d * .45f, .14f, .06f);
                    o.st = St.Fly; o.v = d * R(3, 6) + v * .35f; o.vz = R(2, 6); o.z = .1f + i % 3 * .3f; o.spin = R(-500, 500); o.chain = a.chain; o.owned = a.owned;
                }
            }
            if (a.kind == Kind.Paper) { a.dead = true; Emit(Ev.Papers, a.p, a); }
            if (a.kind == Kind.Cart && a.hits++ == 0)
            {
                Emit(Ev.Burst, a.p, a);
                for (int i = 0; i < 13; i++)
                {
                    float an = i / 13f * 6.283f + R(-.2f, .2f);
                    var o = Add(Kind.Orange, a.p + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * .5f, .15f, .06f);
                    o.st = St.Fly; o.v = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * R(3, 6) + v * .35f; o.vz = R(2, 6); o.z = .1f; o.spin = R(-500, 500);
                    o.chain = a.chain; o.owned = a.owned;
                }
            }
        }

        static bool Hard(Actor a) => a.st == St.Dash || a.st == St.Stumble || (a.st == St.Fly && a.v.sqrMagnitude > 4f);

        void Collide()
        {
            int n = actors.Count;
            for (int i = 0; i < n; i++)
            {
                var a = actors[i]; if (a.dead) continue;
                for (int j = i + 1; j < n; j++)
                {
                    var b = actors[j]; if (b.dead) continue;
                    var d = b.p - a.p; float R2 = a.r + b.r;
                    if (d.sqrMagnitude > R2 * R2) continue;
                    if (Mathf.Abs(a.z - b.z) > .9f) continue;
                    if (a.link == b || b.link == a) continue;
                    float L = Mathf.Max(d.magnitude, .001f); var nrm = d / L;
                    if (a == player) { HitPlayer(b, nrm, R2 - L); continue; }
                    bool ha = Hard(a), hb = Hard(b);
                    float rel = (a.v - b.v).magnitude;
                    bool orange = a.kind == Kind.Orange || b.kind == Kind.Orange;
                    if (orange) { Slip(a, b); continue; }
                    if ((ha || hb) && rel > 2.2f)
                    {
                        bool aHits = ha && (!hb || a.v.sqrMagnitude * a.mass >= b.v.sqrMagnitude * b.mass);
                        if (aHits) Impact(a, b, nrm, rel); else Impact(b, a, -nrm, rel);
                    }
                    else if (a.st != St.Fly && b.st != St.Fly && a.st != St.Down && b.st != St.Down && a.st != St.Tele && b.st != St.Tele)
                    {
                        float push = (R2 - L) * .5f; if (a.leave && b.Prop || b.leave && a.Prop) continue; // 帰る人が物に引っかからないように
                        if (a.Prop) b.p += nrm * push * 2; else if (b.Prop) a.p -= nrm * push * 2;
                        else { a.p -= nrm * push; b.p += nrm * push; }
                    }
                }
            }
        }

        void Slip(Actor a, Actor b)
        {
            if (a.kind == Kind.Orange && b.kind == Kind.Orange) return;
            var o = a.kind == Kind.Orange ? a : b; var h = o == a ? b : a;
            if (h.Prop || h.kind == Kind.Big || h.kind == Kind.Bike || h.st == St.Fly || h.st == St.Down || h.st == St.Tele || o.z > .5f) return;
            if (o.v.sqrMagnitude < 1.2f && h.v.sqrMagnitude < 5f) return;
            if (h.chain != null && h.chain == o.chain) return;
            var c = o.chain ?? h.chain ?? NewChain(h);
            h.chain = c; o.chain = c;
            o.st = St.Fly; o.v = -h.v * .4f + new Vector2(R(-2, 2), R(-2, 2)); o.vz = 4;
            Launch(h, h.v * .9f, 5.5f);
            Emit(Ev.Slip, h.p, h);
            Victim(c, h);
        }

        void Impact(Actor h, Actor o, Vector2 n, float rel)
        {
            var c = h.chain;
            if (c != null && c == o.chain) return;
            if (o.st == St.Down && o.kind != Kind.Player) return;
            if (c == null) c = h.chain = NewChain(h);
            float power = Mathf.Clamp(h.mass / o.mass, .35f, 1.5f);
            var dir = (h.v.normalized * .75f + n * .7f).normalized;
            o.chain = c;
            float sp = Mathf.Clamp(rel * .95f * power, 3.2f, 11f);
            Launch(o, dir * sp, 3.5f + sp * .38f);
            if (h.st != St.Fly)
            {
                h.hits++;
                bool heavy = h.kind == Kind.Big || (h.kind == Kind.Bike && h.hits < 3) || (h.kind == Kind.Case && h.hits < 4) || ((h.kind == Kind.Chair || h.kind == Kind.Trolley || h.kind == Kind.Sign || h.kind == Kind.Vac) && h.hits < 3) || (h.kind == Kind.Crowd && h.st == St.Dash && h.hits < 3) || (o.Prop && o.mass < 1f);
                if (heavy && h.hits < 9) { h.v *= .9f; h.squash = .3f; }
                else Launch(h, h.v * .5f - n * 1.2f, 5f);
            }
            else h.v *= .72f;
            Emit(Ev.Impact, (h.p + o.p) * .5f, o, c.n + 1, 0, 0, c);
            Victim(c, o);
        }

        void Victim(Chain c, Actor o)
        {
            c.n++; c.last = time; c.pos = o.p;
            if (!c.byPlayer) return;
            victims++; maxChain = Mathf.Max(maxChain, c.n);
            int pts = (o.Prop ? 20 : o.kind == Kind.Boss ? 120 : 40) * Mathf.Min(c.n, 12) * Mult;
            score += pts; chainPts += pts; c.score += pts;
            if (combo > 0) comboT = Mathf.Max(comboT, 2.2f);
        }

        void Hurt(Actor by, Vector2 v)
        {
            by.scored = true; hits++; combo = 0; comboT = 0; Log(Ev.PlayerHit, by.kind);
            Launch(player, v, 8f); Emit(Ev.PlayerHit, player.p, by);
        }

        void HitPlayer(Actor b, Vector2 n, float depth)
        {
            if (player.st == St.Fly || player.st == St.Down)
                return; // 転んでいる間は追撃されない
            if (b.Charging && invuln <= 0 && !b.scored)
            {
                var v = b.v; Hurt(b, (v.normalized * .8f + -n * .5f).normalized * 7.5f);
                if (b.kind != Kind.Big && b.kind != Kind.Bike) { b.owned = false; b.chain = null; Launch(b, v * .25f + n * 2.5f, 5f); }
                return;
            }
            if (b.kind == Kind.Orange) { if (b.st == St.Idle) { b.st = St.Fly; b.v = n * 5f; b.vz = 2; b.z = .01f; b.owned = true; b.chain = null; } return; } // 蹴れる
            if (b.st == St.Walk || (b.st == St.Idle && !b.Prop)) { float k = Yield(b); b.p += n * depth * k; player.p -= n * depth * (1 - k); }
            else if (b.st == St.Idle) { player.p -= n * depth; }
        }

        // 人を押しのける割合。行列は押してもほとんど動かない
        float Yield(Actor b) => b.line > 0 ? .25f : stage >= 1 ? .88f : .6f;

        void NearMissCheck()
        {
            if (player.st == St.Fly || player.st == St.Down) return;
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (!a.Charging || a.scored || a.dead) continue;
                float gap = (a.p - player.p).magnitude - a.r - player.r;
                if (gap < a.minGap) { a.minGap = gap; continue; }
                if (gap < a.minGap + .05f || a.minGap > 1.6f) continue;
                a.scored = true;
                if (a.minGap > NearGap || invuln > .9f || time - lastMove > (a.lunge ? .6f : a.kind == Kind.Trolley ? 1.4f : 99)) continue; // 飛びつきは、動いてかわした時だけ得点になる
                Award(a, a.minGap);
            }
        }

        void Award(Actor a, float gap)
        {
            int tier = gap < PaperGap ? 2 : gap < TightGap ? 1 : 0;
            a.owned = true; if (a.chain != null) a.chain.byPlayer = true; if (a.link != null) a.link.owned = true;
            if (a.kind == Kind.Vac) a.t = time + 5; // 掃除機は続けて稼げない
            combo++; maxCombo = Mathf.Max(maxCombo, combo); comboT = ComboTime; nearMisses++; if (tier == 2) papers++;
            int pts = (tier == 2 ? 300 : tier == 1 ? 180 : 100) * Mult;
            score += pts; nearPts += pts;
            Log(Ev.NearMiss, a.kind, 0, tier);
            Emit(Ev.NearMiss, (a.p + player.p) * .5f, a, combo, pts, tier);
            if (tier >= 1 && a.kind != Kind.Owner && a.st == St.Dash)
            {
                if (a.amp > 0) a.aim = a.v.normalized; a.hasGoal = a.lunge = false;
                a.st = St.Stumble; a.t = a.kind == Kind.Big ? 1.8f : 1.15f; a.veer = 0;
                Emit(Ev.Stumble, a.p, a);
            }
        }
    }
}
