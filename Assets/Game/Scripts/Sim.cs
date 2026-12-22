using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>ステージの並び順。StageInfo.All と同じ順。</summary>
    public enum Stage { Commute, Train, Office, Lunch, Market, Storm, Home }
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
        public readonly Stage stage;
        public float hx = HX, hy = HY;              // このステージで動ける範囲

        public int Mult => Mathf.Min(8, 1 + combo / 2);
        public float Left => Mathf.Max(0, Duration - time);
        bool Indoors => stage == Stage.Office || stage == Stage.Lunch || stage == Stage.Market || stage == Stage.Home;

        public Sim(int seed, Stage stage = Stage.Commute)
        {
            rng = new System.Random(seed);
            player = Add(Kind.Player, new Vector2(0, -0.6f), PlayerR, 1f);
            player.st = St.Walk; this.stage = stage;
            switch (stage)
            {
                case Stage.Commute: InitCommute(); break;
                case Stage.Train: InitTrain(); break;
                case Stage.Office: InitOffice(); break;
                case Stage.Lunch: InitLunch(); break;
                case Stage.Market: InitMarket(); break;
                case Stage.Storm: InitStorm(); break;
                case Stage.Home: InitHome(); break;
            }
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

        void Director(float dt)
        {
            switch (stage)
            {
                case Stage.Commute: CommuteDirector(dt); break;
                case Stage.Train: TrainDirector(dt); break;
                case Stage.Office: OfficeDirector(dt); break;
                case Stage.Lunch: LunchDirector(dt); break;
                case Stage.Market: MarketDirector(dt); break;
                case Stage.Storm: StormDirector(dt); break;
                case Stage.Home: HomeDirector(dt); break;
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
            if (stage == Stage.Storm) StepWind(dt);
            Collide(); KeepIn();
            NearMissCheck();

            for (int i = chains.Count - 1; i >= 0; i--)
                if (time - chains[i].last > 1.1f) { Close(chains[i]); chains.RemoveAt(i); }
            actors.RemoveAll(a => a.dead);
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
                        if (stage == Stage.Train) { TrainWalk(a, dt); break; }
                        if (Indoors) { RoomWalk(a, dt); break; }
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
                        a.st = St.Walk; a.speed = a.kind == Kind.Walker ? R(1.2f, 1.9f) : 3.4f; a.owned = false; a.scored = true; a.leave = false; a.cone = 0; a.hasGoal = false; if (stage != Stage.Commute) { a.think = a.kind == Kind.Pack ? 2 : .4f; a.home = a.p; a.hold = 0; a.enter = false; a.amp = 0; if (a.kind == Kind.Boss && finale) Leave(a); }
                        a.aim = Mathf.Abs(a.p.x) / HX > Mathf.Abs(a.p.y) / HY ? new Vector2(a.p.x > 0 ? 1 : -1, 0) : new Vector2(0, a.p.y > 0 ? 1 : -1);
                    }
                    break;
            }
            if (a.Human || a.kind == Kind.Dog) { a.phase += a.v.magnitude * dt * 3.2f; if (a.st != St.Fly && Mathf.Abs(a.v.x) > .4f) a.face = a.v.x > 0 ? 1 : -1; else if (a.st == St.Tele) a.face = a.aim.x > 0 ? 1 : -1; }
            if (stage == Stage.Train) { TrainWalls(a); return; }
            if (a.kind == Kind.Bowl && a.z <= 0) { a.dead = true; Spill(a.p, a.owned || a.chain != null && a.chain.byPlayer); return; }
            if (walled) { RoomWalls(a); return; }
            if (stage == Stage.Lunch) { LunchWalls(a); return; }
            if (Mathf.Abs(a.p.x) > FarX + 1.2f || Mathf.Abs(a.p.y) > FarY + 1.2f) a.dead = true;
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

    }
}
