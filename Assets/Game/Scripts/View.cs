using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>街・人・演出の描画。</summary>
    public partial class View
    {
        static Color C(string h) => Atlas.C(h);
        static Color A(Color c, float a) { c.a *= a; return c; }
        static readonly Color Ink = Atlas.Ink, Red = C("ff4056"), Yellow = C("ffd84a");
        static readonly Color[] Shirts = { C("6fa8dc"), C("8fbf9f"), C("c9a3d9"), C("e0b27a"), C("9aa5b8"), C("7fc4c9"), C("d99aa5"), C("b7c48a") };
        static readonly Color[] Pants = { C("5a5580"), C("6b5a52"), C("48607a"), C("7a7468") };
        static readonly Color[] Hairs = { C("4a3540"), C("2f2a3d"), C("7a4a32"), C("a8743f"), C("8e8a99") };
        static readonly string[] Styles = { "hairShort", "hairPart", "hairBob", "hairSpiky", "hairBob", "hairShort", "hairBald" };

        public class Part { public string s; public Vector2 p, v; public float z, vz, age, life, size, grow, rot, spin; public Color c; public bool ground; }
        public class Pop { public string t; public Vector2 p; public float age, life, size, rot; public Color c, o; }
        class Bubble { public Actor a; public string t; public float age, life; }
        struct Ghost { public Vector2 p; public float age; public int face; public float phase; }

        public readonly List<Part> parts = new List<Part>(); public readonly List<Pop> pops = new List<Pop>();
        readonly List<Bubble> bubbles = new List<Bubble>(); readonly List<Ghost> ghosts = new List<Ghost>();
        readonly List<Actor> order = new List<Actor>();
        public float clock, smug; float halfX; bool rainy;

        public void Clear() { parts.Clear(); pops.Clear(); bubbles.Clear(); ghosts.Clear(); smug = 0; }

        // ==== 背景(最初に1回だけ作る) ====
        public void City(Batch b)
        {
            b.Begin();
            Color road = C("aaa4c6"), line = C("e9e5f4"), curb = C("d8c3a5"), walk = C("f4e0be");
            b.Rect(0, 0, 80, 80, road);
            // 斜め横断帯(うっすら)
            for (int s = -1; s <= 1; s += 2) for (int i = -7; i <= 7; i++) if (Mathf.Abs(i) > 0) b.Rect(i * .78f, i * .62f * s, .34f, 2.0f, A(line, .20f), s * 40);
            // 交差点を囲む横断歩道 = 動ける範囲の目印
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 12; i++) b.Rect(-5.5f + i, s * 5.95f, .52f, 1.15f, line);
                for (int i = 0; i < 10; i++) b.Rect(s * 7.0f, -4.5f + i, 1.15f, .52f, line);
                // 車道: 停止線、中央線、路面の文字
                b.Rect(s * 8.2f, s * 2.5f, .28f, 4.6f, line); b.Rect(-s * 3.1f, s * 7.0f, 5.8f, .28f, line);
                for (int i = 0; i < 12; i++) { b.Rect(s * (9.2f + i * 1.5f), 0, .9f, .13f, A(line, .8f)); b.Rect(0, s * (7.7f + i * 1.5f), .13f, .9f, A(line, .8f)); }
                string[] m = { "止", "ま", "れ" };
                for (int i = 0; i < 3; i++) b.Text(m[i], -s * 3.1f, s * 10.2f - (i - 1) * 1.6f, 1.7f, A(line, .85f), A(line, 0));
                b.Text("通学路", s * 11.6f, s * 2.5f, 1.4f, A(line, .85f), A(line, 0), .5f, s * 90);
            }
            // 四隅の街並み
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2)
                {
                    float x0 = 6.35f, y0 = 5.45f; // 歩道の角
                    b.Round(sx * (x0 + 15), sy * (y0 + 15), 30.3f, 30.3f, .9f, curb);
                    b.Round(sx * (x0 + 15.15f), sy * (y0 + 15.15f), 30.3f, 30.3f, .8f, walk);
                    for (int i = 0; i < 16; i++) { b.Rect(sx * (x0 + 1 + i * 1.2f), sy * (y0 + 10), .04f, 19.4f, A(curb, .6f)); b.Rect(sx * (x0 + 10), sy * (y0 + 1 + i * 1.2f), 19.4f, .04f, A(curb, .6f)); }
                }
            Building(b, -11.2f, 7.1f, 8.0f, C("ff8a66"), C("ffb08c"), "無事不動産"); Building(b, 11.2f, 7.1f, 8.0f, C("46a6a8"), C("7fd0c8"), "喫茶ギリギリ");
            for (int s = -1; s <= 1; s += 2)
            {   // 手前側は屋上だけ見える
                Color r = s < 0 ? C("f2b94b") : C("8b7fd0");
                b.Round(s * 11.3f, -11.2f, 8.0f, 8.4f, .4f, A(Ink, .25f)); b.Round(s * 11.3f, -10.9f, 8.0f, 8.0f, .4f, Ink); b.Round(s * 11.3f, -10.9f, 7.8f, 7.8f, .35f, r);
                b.Round(s * 11.3f, -10.9f, 7.0f, 7.0f, .3f, Color.Lerp(r, Color.white, .28f));
                for (int i = 0; i < 2; i++) { b.Round(s * 11.3f - 1.6f + i * 2.2f, -8.4f, 1.5f, 1.0f, .15f, Ink); b.Round(s * 11.3f - 1.6f + i * 2.2f, -8.36f, 1.36f, .86f, .12f, C("e9e5f4")); b.D("dot", s * 11.3f - 1.6f + i * 2.2f, -8.36f, .62f, .62f, C("8d86a8")); }
                Tree(b, s * 7.5f, -6.7f, .62f); Tree(b, s * 7.6f, 6.5f, .5f);
            }
            b.D("soft", -9, 8, 34, 26, new Color(1f, .86f, .45f, .30f)); // 朝日
            b.D("soft", 10, -9, 30, 22, new Color(.35f, .3f, .7f, .16f));
            b.End();
        }
        void Tree(Batch b, float x, float y, float s) { b.D("dot", x + .25f, y - .25f, 2.0f * s, 1.8f * s, A(Ink, .2f)); b.D("tree", x, y, s, s, Color.white); }
        void Building(Batch b, float x, float y, float w, Color c, Color l, string name)
        {
            b.Rect(x, y + 5, w + .14f, 10.14f, Ink); b.Rect(x, y + 5, w, 10, c); b.Rect(x, y + 7.2f, w, 5.6f, l);
            b.Rect(x, y + .55f, w - .5f, 1.1f, C("3d3658")); b.Rect(x - w * .2f, y + .5f, 2.2f, .85f, C("9fe3f0")); b.Rect(x + w * .22f, y + .5f, 2.2f, .85f, C("9fe3f0"));
            int n = 10; for (int i = 0; i < n; i++) { float px = x - w / 2 + (i + .5f) * w / n; Color q = i % 2 == 0 ? Color.white : C("ff5d6c"); b.D("dot", px, y + 1.0f, w / n * 1.04f, .5f, q); b.Rect(px, y + 1.3f, w / n, .6f, q); }
            b.Round(x, y + 2.15f, w - 1.2f, 1.0f, .2f, Ink); b.Round(x, y + 2.15f, w - 1.36f, .84f, .16f, C("fff6e2")); b.Text(name, x, y + 2.15f, .62f, Ink, A(Ink, 0));
        }

        // ==== 演出の追加 ====
        static float Rn(float a, float b) => Random.Range(a, b);
        public void PopText(string t, Vector2 p, float size, Color c, float life = .9f, float rot = 0) => pops.Add(new Pop { t = t, p = p, size = size, c = c, o = Ink, life = life, rot = rot });
        public void Say(Actor a, string t, float life = 1.1f, float delay = 0) { bubbles.RemoveAll(q => q.a == a); if (bubbles.Count < 6) bubbles.Add(new Bubble { a = a, t = t, life = life, age = -delay }); }
        public void Dust(Vector2 p, int n, float sp, Color c, float size = .4f) { for (int i = 0; i < n && parts.Count < 420; i++) { var d = Random.insideUnitCircle; parts.Add(new Part { s = "puff", p = p + d * .2f, v = d * sp, life = Rn(.3f, .6f), size = size * Rn(.6f, 1.2f), grow = .6f, rot = Rn(0, 360), spin = Rn(-90, 90), c = c }); } }
        public void Bits(string s, Vector2 p, float z, int n, float sp, Color c, float size) { for (int i = 0; i < n && parts.Count < 420; i++) { var d = Random.insideUnitCircle; parts.Add(new Part { s = s, p = p, v = d * sp, z = z, vz = Rn(3, 7), life = Rn(.5f, .9f), size = size * Rn(.7f, 1.2f), rot = Rn(0, 360), spin = Rn(-500, 500), c = c }); } }
        public void Ring(Vector2 p, float size, Color c, float life = .35f, bool ground = false) => parts.Add(new Part { s = "ring", p = p, life = life, size = size * .25f, grow = size, c = c, ground = ground });
        public void Flash(string s, Vector2 p, float size, Color c, float life, float rot = 0, float grow = 0) => parts.Add(new Part { s = s, p = p, life = life, size = size, rot = rot, c = c, grow = grow });
        public void AddGhost(Actor a) => ghosts.Add(new Ghost { p = a.p - a.v * .03f, face = a.face, phase = a.phase });

        public void Tick(float dt)
        {
            clock += dt; smug -= dt;
            for (int i = parts.Count - 1; i >= 0; i--) { var q = parts[i]; q.age += dt; if (q.age > q.life) { parts.RemoveAt(i); continue; } q.p += q.v * dt; q.v *= 1 - 3 * dt; if (q.vz != 0 || q.z > 0) { q.z += q.vz * dt; q.vz -= 20 * dt; if (q.z < 0) { q.z = 0; q.vz *= -.4f; } } q.rot += q.spin * dt; q.size += q.grow * dt / q.life; }
            for (int i = pops.Count - 1; i >= 0; i--) { pops[i].age += dt; if (pops[i].age > pops[i].life) pops.RemoveAt(i); }
            for (int i = bubbles.Count - 1; i >= 0; i--) { bubbles[i].age += dt; if (bubbles[i].age > bubbles[i].life || bubbles[i].a.dead) bubbles.RemoveAt(i); }
            for (int i = ghosts.Count - 1; i >= 0; i--) { var g = ghosts[i]; g.age += dt; ghosts[i] = g; if (g.age > .28f) ghosts.RemoveAt(i); }
        }

        // ==== 毎フレームの描画 ====
        public void World(Batch b, Sim s, Vector2 half, Vector2 cam)
        {
            halfX = half.x;
            rainy = s.stage == Stage.Storm; if (s.stage == Stage.Train) TrainUnder(b, s); else if (s.stage == Stage.Lunch) LunchUnder(b, s); else if (s.stage == Stage.Storm) StormUnder(b, s); else if (s.stage == Stage.Home) { Puddles(b, s); HomeUnder(b, s); }
            foreach (var q in parts) if (q.ground) DrawPart(b, q);
            // 突進の予告線
            foreach (var a in s.actors)
            {
                if (s.stage == Stage.Office || a.kind == Kind.Chair || a.kind == Kind.Vac) PathLane(b, s, a);
                else if (a.st != St.Tele || a.kind == Kind.Owner) continue;
                else if (a.amp > 0) SnakeLane(b, a);
                else if (a.lunge) { a.goal = a.p + a.aim * 3.2f; GoalLane(b, a); }
                else if (a.hasGoal || a.kind == Kind.Trolley) GoalLane(b, a);
                else Lane(b, a);
            }

            foreach (var a in s.actors)
            {
                float k = 1 / (1 + a.z * .6f), w = a.r * 2.5f * k; bool danger = a.Charging;
                if (a == s.player) { float pu = 1 + .06f * Mathf.Sin(clock * 6); b.D("ring", a.p.x, a.p.y, .62f * pu, .46f * pu, Yellow); b.D("dot", a.p.x, a.p.y, .95f * k, .62f * k, A(Ink, .35f)); }
                else if (danger) { b.D("dot", a.p.x, a.p.y, w * 1.5f, w * 1.05f, A(Red, .45f)); b.D("dot", a.p.x, a.p.y, w, w * .65f, A(C("8a1030"), .5f)); }
                else b.D("dot", a.p.x, a.p.y, w, w * .62f, A(Ink, .22f * k));
            }
            // 犬のリード
            foreach (var a in s.actors) if (a.kind == Kind.Dog && a.link != null && !a.link.dead && a.st != St.Fly && a.st != St.Down && a.link.st != St.Fly && a.link.st != St.Down && a.link.kind == Kind.Owner)
                { b.Line(a.p + new Vector2(0, .34f), a.link.p + new Vector2(a.link.face * .3f, .75f), .1f, Ink); b.Line(a.p + new Vector2(0, .34f), a.link.p + new Vector2(a.link.face * .3f, .75f), .05f, Red); }

            foreach (var g in ghosts) { b.sil = new Color(.55f, .95f, 1f, .5f * (1 - g.age / .28f)); b.silGrow = 0; Person(b, s.player, true, g.p, g.phase); b.sil = null; }

            order.Clear(); order.AddRange(s.actors); if (s.boxes.Count > 0) AddDesks(s); order.Sort((p, q) => q.p.y.CompareTo(p.p.y));
            foreach (var a in order)
            {
                if (a == s.player) continue; // 自機は最後に描く
                if (Mathf.Abs(a.p.x - cam.x) > half.x + 1.5f || Mathf.Abs(a.p.y + a.z * .5f - cam.y) > half.y + 2) continue;
                if (a.Charging && a.v.sqrMagnitude > 20) Speed(b, a);
                b.white = a.flash * .7f; DrawActor(b, a, s); b.white = 0;
            }
            if (s.stage == Stage.Train) TrainOver(b, s);
            foreach (var q in parts) if (!q.ground) DrawPart(b, q);
            // 人波の予告: 画面の外から来る列を、画面端の矢印で知らせる(矢印のない所が通り道)
            float ax = Mathf.Min(half.x - .45f, 6.6f);
            foreach (var a in s.actors)
            {
                if (a.kind != Kind.Crowd || a.st != St.Dash || a.scored) continue;
                bool hz = a.aim.x != 0; float lim = hz ? ax : 5.6f, away = hz ? -a.p.x * a.aim.x : -a.p.y * a.aim.y; if (away < lim + .4f) continue;
                var q = hz ? new Vector2(-a.aim.x * lim, a.p.y + .3f) : new Vector2(a.p.x, -a.aim.y * lim); q += a.aim * Mathf.PingPong(clock * 2.4f, .35f);
                float ang = Mathf.Atan2(a.aim.y, a.aim.x) * Mathf.Rad2Deg; b.D("chev", q.x, q.y, 1.5f, 1.3f, Ink, ang); b.D("chev", q.x, q.y, 1.15f, .95f, Red, ang);
            }
            if (s.stage == Stage.Storm) StormOver(b, s, half, cam);
            foreach (var q in bubbles) if (q.age >= 0) DrawBubble(b, q, half, cam);
            Hero(b, s);
            foreach (var q in pops)
            {
                float t = q.age / q.life, sc = q.age < .1f ? Mathf.Lerp(.3f, 1.25f, q.age / .1f) : Mathf.Lerp(1.25f, 1f, (q.age - .1f) / .08f), al = Mathf.Clamp01((1 - t) * 4);
                float w = b.Width(q.t) * q.size * .5f, x = Mathf.Clamp(q.p.x, cam.x - half.x + w + .2f, cam.x + half.x - w - .2f);
                b.Text(q.t, x, q.p.y + t * .7f, q.size * sc, A(q.c, al), A(q.o, al), .5f, q.rot);
            }
        }

        /// <summary>自機。人の裏でも見失わないよう、常に人や煙より手前に描く。黄色のフチと頭上の目印は自機だけが使う。</summary>
        void Hero(Batch b, Sim s)
        {
            var a = s.player; bool up = a.st != St.Fly && a.st != St.Down;
            // 開始直後と起き上がった時は、輪が縮んで居場所を知らせる
            float k = s.time < .9f ? s.time / .9f : up && s.invuln > .8f ? 1 - (s.invuln - .8f) / .7f : 1;
            if (k < 1) { float r = Mathf.Lerp(3.4f, .8f, 1 - (1 - k) * (1 - k)); b.D("ring", a.p.x, a.p.y + .6f, r * 1.04f, r * 1.04f, A(Ink, .7f * (1 - k * k))); b.D("ring", a.p.x, a.p.y + .6f, r, r, A(Yellow, 1 - k * k)); }
            b.white = a.flash * .7f; DrawActor(b, a, s); b.white = 0; PriceTag(b, s);
            if (bubbles.Exists(q => q.a == a && q.age >= 0)) return; // しゃべっている間はフキダシが目印になる
            float y = a.p.y + a.z + (a.st == St.Down ? 1.35f : 2.12f) + Mathf.Abs(Mathf.Sin(clock * 4.5f)) * .1f;
            b.D("chev", a.p.x, y, .86f, .86f, Ink, -90); b.D("chev", a.p.x, y, .6f, .6f, Yellow, -90);
        }

        void DrawPart(Batch b, Part q) { float t = q.age / q.life; b.D(q.s, q.p.x, q.p.y + q.z, q.size, q.size, A(q.c, Mathf.Clamp01((1 - t) * 2)), q.rot); }

        void Lane(Batch b, Actor a)
        {
            if (a.cone > 0)
            {   // 車内で滑ってくる人: 足元を赤くし、短い矢印で向きだけ示す
                float u = Mathf.Clamp01(1 - a.t / 1.1f), an = Mathf.Atan2(a.aim.y, a.aim.x) * Mathf.Rad2Deg, len = a.enter ? 7.5f : 2.6f; var mid = a.p + a.aim * len / 2; bool go = a.t <= .24f; Color rc = go && Mathf.Sin(clock * 60) > 0 ? Color.white : Red;
                b.D("dot", a.p.x, a.p.y, 1.1f, .8f, A(Red, .35f + .3f * u)); b.Rect(mid.x, mid.y, len, .62f, A(rc, .16f + .26f * u), an);
                for (float q = .7f + clock * 3 % .8f; q < len; q += .8f) { var p = a.p + a.aim * q; b.D("chev", p.x, p.y, .62f, .62f, A(Color.white, .8f * (1 - q / len)), an); }
                if (a.enter) { var e = new Vector2(a.p.x, Mathf.Clamp(a.p.y, -4.2f, 4.2f)); b.D("burst", e.x, e.y, .62f, .62f, Red, clock * 60); b.Text("!", e.x, e.y, .9f, Color.white, Ink); }
                return;
            }
            float full = a.kind == Kind.Big ? 1.15f : .9f, k = Mathf.Clamp01(1 - a.t / full); bool locked = a.t <= .24f;
            float ang = Mathf.Atan2(a.aim.y, a.aim.x) * Mathf.Rad2Deg, w = (a.r + .12f) * 2, L = 17;
            var m = a.p + a.aim * L / 2; Color c = locked ? Color.Lerp(Red, Color.white, Mathf.PingPong(clock * 14, 1)) : Red;
            b.Rect(m.x, m.y, L, w * Mathf.Lerp(.25f, 1f, k), A(c, locked ? .5f : .13f + .2f * k), ang);
            for (int i = 0; i < 15; i++) { float d = (i + (clock * 4f) % 1f) * 1.15f; var p = a.p + a.aim * d; b.D("chev", p.x, p.y, w * .8f, w * .8f, A(Color.white, (.2f + .45f * k) * (1 - d / L)), ang); }
            // 画面端の警告
            bool seen = halfX > 8; float ex = seen ? a.p.x : Mathf.Clamp(a.p.x, -6.1f, 6.1f), ey = seen ? a.p.y + 2.2f : Mathf.Clamp(a.p.y, -4.9f, 4.9f), pu = 1 + .18f * Mathf.Sin(clock * 22);
            b.D("burst", ex, ey, .72f * pu, .72f * pu, Ink, clock * 60); b.D("burst", ex, ey, .62f * pu, .62f * pu, Red, clock * 60); b.Text("!", ex, ey, .9f * pu, Color.white, Ink);
        }

        void Speed(Batch b, Actor a)
        {
            var d = a.v.normalized; var n = new Vector2(-d.y, d.x); float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            for (int i = 0; i < 3; i++) { float o = (i - 1) * .32f, L = .55f + .25f * Mathf.Sin(clock * 30 + i * 2 + a.seed); var p = a.p + new Vector2(0, .6f + o * .6f) - d * (.8f + L * .5f) + n * o; b.D("slash", p.x, p.y, L, .6f, A(Color.white, .65f), ang); }
        }

        void DrawBubble(Batch b, Bubble q, Vector2 half, Vector2 cam)
        {
            float t = q.age < .1f ? q.age / .1f : Mathf.Clamp01((q.life - q.age) * 8), sz = .42f, w = b.Width(q.t) * sz + .42f, h = .74f;
            float x = Mathf.Clamp(q.a.p.x, cam.x - half.x + w / 2 + .1f, cam.x + half.x - w / 2 - .1f), y = q.a.p.y + q.a.z + 2.05f + .06f * Mathf.Sin(q.age * 18) * Mathf.Clamp01(1 - q.age * 3);
            float tx = Mathf.Clamp(q.a.p.x, x - w / 2 + .3f, x + w / 2 - .3f);
            b.Round(x, y, (w + .12f) * t, (h + .12f) * t, .3f * t, Ink); b.D("tail", tx, y - h / 2 * t - .06f, 1.25f * t, 1.25f * t, Ink);
            b.Round(x, y, w * t, h * t, .27f * t, Color.white); b.D("tail", tx, y - h / 2 * t - .01f, t, t, Color.white);
            b.Text(q.t, x, y, sz * t, Ink, A(Ink, 0));
        }

        void DrawActor(Batch b, Actor a, Sim s)
        {
            switch (a.kind)
            {
                case Kind.Cone: Prop(b, a, "cone", .3f); return;
                case Kind.Bin: Prop(b, a, "bin", .42f); return;
                case Kind.Cart: Prop(b, a, a.hits > 0 ? "crate" : "cart", .4f); return;
                case Kind.BikeBody: Prop(b, a, "bike", .2f, .3f); return;
                case Kind.Case: Prop(b, a, "case", .4f); return;
                case Kind.Orange: if (s.stage == Stage.Train || s.stage == Stage.Market) { b.D("can", a.p.x, a.p.y + a.z + .13f, 1, 1, Color.white, 90 + a.rot - a.p.x * 200); return; } b.D("orange", a.p.x, a.p.y + a.z + .15f, 1, 1, Color.white, a.rot - a.p.x * 200); return;
                case Kind.Desk: Furniture(b, a, s.stage); return;
                case Kind.Tower: Prop(b, a, "tower", .6f); return;
                case Kind.TrolleyBody: Prop(b, a, "trolley", .4f); return;
                case Kind.Vac: b.D("vac", Root(a, a.p, .4f) * M2.TRS(0, 0, a.st == St.Fly ? 0 : Mathf.Sin(clock * 9) * 2, a.v.x < 0 ? -1 : 1, 1)); return;
                case Kind.Umbrella: b.D("umb", a.st == St.Idle ? M2.TRS(a.p.x, a.p.y + .3f, 100, .9f, .9f) : M2.T(a.p.x, a.p.y + .6f + a.z) * M2.TRS(0, 0, clock * 420 + a.seed, .95f, .95f) * M2.T(0, -.45f), Goods[a.seed % Goods.Length]); return;
                case Kind.Sign: SignBoard(b, a); return;
                case Kind.Cat: { float run = Mathf.Clamp01(a.v.magnitude / 4), bob = Mathf.Abs(Mathf.Sin(a.phase)) * .18f * run; var m = Root(a, a.p, .35f, bob) * M2.TRS(0, 0, 0, a.face * 1.1f, 1.1f); for (int i = 0; i < 4; i++) b.D("paw", m * M2.TRS(-.3f + i * .17f, .2f, Mathf.Sin(a.phase * 1.4f + i * 1.7f) * 50 * run, 1, 1)); b.D("cat", m); if (a.st == St.Down) Stars(b, a.p + new Vector2(0, .9f)); return; }
                case Kind.ChairBody: Prop(b, a, "ochair", .45f); return;
                case Kind.Paper: b.D("paper", a.p.x, a.p.y + .75f, 1.15f, 1.15f, Color.white, Mathf.Sin(clock * 30) * 14); return;
                case Kind.Bowl: Prop(b, a, "bowl", 0, .2f); return;
                case Kind.Dog: Dog(b, a); return;
                case Kind.Player:
                    if (s.invuln > 0 && a.st == St.Walk && Mathf.Sin(clock * 40) > .35f) b.white = .6f;
                    b.sil = Ink; b.silGrow = .15f; Person(b, a, true, a.p, a.phase); b.sil = Yellow; b.silGrow = .1f; Person(b, a, true, a.p, a.phase); b.sil = null; Person(b, a, true, a.p, a.phase); return;
                default: Person(b, a, false, a.p, a.phase); return;
            }
        }

        static M2 Root(Actor a, Vector2 p, float pivot, float lift = 0)
        {
            float appear = a.st == St.Tele ? Mathf.Clamp01(a.age * 7) : 1, q = a.squash * .45f;
            return M2.T(p.x, p.y + a.z + lift) * M2.TRS(0, pivot, a.st == St.Fly || a.st == St.Down || a.Prop ? a.rot : 0, (1 + q) * appear, (1 - q) * appear) * M2.T(0, -pivot);
        }
        void Prop(Batch b, Actor a, string s, float pivot, float lift = 0) => b.D(s, Root(a, a.p, pivot, lift));

        void Dog(Batch b, Actor a)
        {
            float run = Mathf.Clamp01(a.v.magnitude / 4), bob = Mathf.Abs(Mathf.Sin(a.phase)) * .14f * run; var m = Root(a, a.p, .35f, bob) * M2.TRS(0, 0, 0, a.face, 1);
            for (int i = 0; i < 4; i++) b.D("paw", m * M2.TRS(-.32f + i * .16f, .2f, Mathf.Sin(a.phase * 1.4f + i * 1.7f) * 50 * run, 1, 1));
            b.D("dog", m); if (a.st == St.Down) Stars(b, a.p + new Vector2(0, .9f));
        }
        void Stars(Batch b, Vector2 p) { for (int i = 0; i < 3; i++) { float t = clock * 5 + i * 2.1f; b.D("star", p.x + Mathf.Cos(t) * .42f, p.y + Mathf.Sin(t) * .14f, .42f, .42f, Color.white, t * 40); } }

        void Person(Batch b, Actor a, bool me, Vector2 pos, float phase)
        {
            bool big = a.kind == Kind.Big, bike = a.kind == Kind.Bike, fly = a.st == St.Fly, down = a.st == St.Down, tele = a.st == St.Tele, stum = a.st == St.Stumble;
            bool crowd = a.kind == Kind.Crowd, student = a.kind == Kind.Student, owner = a.kind == Kind.Owner, chair = a.kind == Kind.Chair, boss = a.kind == Kind.Boss, tray = a.kind == Kind.Tray, trol = a.kind == Kind.Trolley, drunk = a.kind == Kind.Drunk, kid = a.kind == Kind.Kid, leap = kid && a.wind > 0, umb = rainy && a.kind == Kind.Walker && a.skin % 4 != 0 && (a.st == St.Walk || a.st == St.Tele);
            bool pk = a.kind == Kind.Pack, slide = a.cone > 0 && !student && (tele || a.Charging), hold = a.hold > 0 && a.st == St.Walk; if (slide) stum = true;
            bool phone = !hold && !umb && !a.chase && a.kind == Kind.Walker && a.skin % 2 == 0 && a.st == St.Walk;
            Vector2 dir = a.v.sqrMagnitude > .3f && !fly ? a.v.normalized : a.seat && a.aim.y > 0 || a.line > 0 && a.st == St.Walk ? Vector2.up : tele ? a.aim : new Vector2(a.face * .5f, -.3f);
            float run = tele ? 1 : Mathf.Clamp01(a.v.magnitude / 3.2f); if (tele) phase = clock * 24; if (fly || down || chair) run = 0;
            float sw = Mathf.Sin(phase), bob = Mathf.Abs(Mathf.Cos(phase)) * .08f * run; bool back = dir.y > .62f && !fly && !down;

            if (a.swing > 0) { float an = a.swing / .4f * 12.6f; dir = new Vector2(Mathf.Cos(an), Mathf.Sin(an)); back = dir.y > .3f; }
            Color shirt = me ? Color.white : pk ? C("7a9a4e") : student ? C("3f57b5") : crowd ? (a.skin % 3 == 0 ? C("7a6fb0") : a.skin % 3 == 1 ? C("e07a5f") : C("5f8fbf")) : big ? C("ef8f3c") : bike ? C("35b07a") : boss ? C("4a4668") : drunk ? C("f1f1f6") : kid ? Goods[a.seed % Goods.Length] : Shirts[a.skin % Shirts.Length];
            Color pants = me ? C("46538f") : boss ? C("3a3654") : student ? C("2f3f86") : Pants[a.skin / 7 % Pants.Length];
            Color hair = me ? C("332b45") : student ? C("5a3524") : boss ? C("a9a6b5") : Hairs[a.skin / 3 % Hairs.Length];
            string style = me || boss ? "hairPart" : student ? "hairSpiky" : big ? "hairBald" : bike ? "helmet" : Styles[a.skin / 5 % Styles.Length]; if (bike) hair = Yellow;

            var m = Root(a, pos, .65f, bike ? .42f : chair ? .24f + Mathf.Abs(Mathf.Sin(clock * 25)) * .03f : 0); if (boss) m = m * M2.TRS(0, 0, 0, 1.08f, 1.08f); if (kid) m = m * M2.TRS(0, 0, leap ? Mathf.Sin(clock * 12) * 14 : 0, .74f, .74f); if (big) m = m * M2.TRS(0, 0, 0, 1.12f, 1.12f);
            float lean = (stum ? Mathf.Sin(clock * 30) * 16 - dir.x * 14 : -dir.x * 9 * run) * (fly || down ? 0 : 1); m = m * M2.TRS(0, 0, lean, 1, 1);
            if (bike) m = m * M2.T(-.12f * a.face, 0);

            if (chair) b.D("ochair", m * M2.T(0, -.2f));
            float hw = big ? .24f : .13f;
            for (int i = -1; i <= 1; i += 2)
            {
                float lift = Mathf.Max(0, i * sw) * .17f * run, rot = chair ? i * 30 + Mathf.Sin(clock * 20 + i) * 22 : fly ? i * 35 + Mathf.Sin(clock * 26 + i) * 35 : i * sw * 34 * run * Mathf.Abs(dir.x) * 1.2f;
                b.D("leg", m * M2.TRS(i * hw, .37f + lift - (a.seat ? .1f : 0), rot, a.face, a.seat ? .62f : 1), pants);
            }
            if (a.seat) m = m * M2.T(0, -.16f);
            float by = .34f + bob, armY = big ? .85f : .76f, armX = big ? .5f : .25f;
            void Arm(int i)
            {
                float r = boss && tele || chair && !tele ? i * (162 + Mathf.Sin(clock * 24) * 6) : leap || a.lunge ? i * (150 + Mathf.Sin(clock * 30) * 12) : trol ? a.face * 72 : umb && i == a.face ? i * 150 : tray ? i * 38 : hold && i == a.face ? i * 168 + Mathf.Sin(clock * 22) * 5 : fly || stum || owner && a.st == St.Dash ? i * (140 + 30 * Mathf.Sin(clock * 34 + i * 2)) : phone && i == a.face ? i * 75 : bike ? a.face * 62 : i * 12 - i * sw * 52 * run;
                var q = m * M2.TRS(i * armX, armY + bob, r, 1, 1); b.D("arm", q, shirt);
                if (phone && i == a.face) b.D("phone", q * M2.TRS(0, -.4f, -r, 1, 1));
                if ((me || crowd && a.skin % 2 == 0) && i == a.face) b.D("bag", q * M2.TRS(0, -.44f, -r * .7f, 1, 1));
            }
            if (student && !back) b.D("pack", m * M2.T(0, .62f + bob), C("ff7a59"));
            if (pk && !back) b.D("pack", m * M2.TRS(-dir.x * .55f, .82f + bob, Mathf.Sin(clock * 30) * (a.wind > 0 ? 7 : 0), 2.1f, 2.3f), C("e8743b"));
            Arm(-a.face);
            b.D(big ? "bodyBig" : "body", m * M2.T(0, by), shirt);
            if (!back) { if (me || boss || crowd && a.skin % 2 == 1) b.D("tie", m * M2.TRS(dir.x * .03f, by + .5f, fly ? 40 : -dir.x * 22 * run, 1, 1)); else if (crowd || student) b.D("lapel", m * M2.T(dir.x * .03f, by + .5f)); }
            else if (student) b.D("pack", m * M2.T(0, .64f + bob), C("ff7a59"));
            if (pk && back) b.D("pack", m * M2.TRS(-dir.x * .55f, .82f + bob, 0, 2.1f, 2.3f), C("e8743b"));
            Arm(a.face);
            if (tray && !back) b.D("tray", m * M2.TRS(dir.x * .2f, .62f + bob, Mathf.Sin(clock * 14) * 7, 1, 1));
            if (trol) b.D("trolley", m * M2.TRS(a.face * .72f, .02f, Mathf.Sin(clock * 30) * 2, a.face, 1));
            if (umb) b.D("umb", m * M2.TRS(a.face * .2f, .98f, Mathf.Sin(clock * 5 + a.seed) * 7, 1, 1), Goods[a.skin % Goods.Length]);
            if (boss && tele) b.D("paper", m * M2.TRS(0, 2.0f, Mathf.Sin(clock * 26) * 8, 1.15f, 1.15f));

            float hy = (big ? 1.32f : 1.2f) + bob * 1.3f; var h = m * M2.TRS(dir.x * .05f, hy, me && smug > 0 ? Mathf.Sin(clock * 20) * 5 : phone ? a.face * -7 : Mathf.Sin(phase) * 4 * run, big ? .92f : 1, big ? .92f : 1);
            if (back) { b.D("head", h); if (style == "hairBald") b.D(style, h, hair); else if (bike) b.D("helmet", h, hair); else b.D("back", h, hair); if (style == "hairSpiky") b.D(style, h, hair); }
            else
            {
                b.D("head", h); string f = fly || stum ? "fPanic" : down ? "fDizzy" : me ? (smug > 0 ? "fSmug" : "fLead") : phone ? "fPhone" : drunk || kid ? "fSmug" : a.chase ? "fDash" : a.Charging || tele ? (owner ? "fPanic" : "fDash") : "fCalm";
                b.D(f, h * M2.T(dir.x * .1f, -.03f + Mathf.Clamp(dir.y, -1, .5f) * .05f));
                if (big || boss) b.D("stache", h * M2.T(dir.x * .1f, -.11f));
                b.D(style, h, hair); if (!bike && style != "hairBald") b.D("shine", h * M2.TRS(-.14f, .32f, 12, 1, 1), new Color(1, 1, 1, .3f));
                if (drunk) b.D("headtie", h * M2.TRS(0, 0, 0, a.face, 1));
                if (student && !fly && !down) b.D("toast", h * M2.TRS(dir.x * .12f, -.24f, Mathf.Sin(clock * 22) * 10, 1.1f, 1.1f));
            }
            if (bike) b.D("bike", Root(a, pos, .65f, 0) * M2.TRS(0, .3f, -dir.y * a.face * -10, a.face, 1), Red);
            if (down && b.sil == null) Stars(b, pos + new Vector2(a.rot > 0 ? -.5f : .5f, 1.05f));
            if ((tele || stum || a.wind > 0) && b.sil == null) b.D("sweat", pos.x - a.face * .55f, pos.y + 1.5f + Mathf.PingPong(clock * 3, .25f), 1.1f, 1.1f, Color.white, a.face * 30);
        }
    }
}
