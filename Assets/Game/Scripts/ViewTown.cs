using UnityEngine;

namespace Bujini
{
    /// <summary>スーパー・帰宅・自宅の絵。</summary>
    public partial class View
    {
        static readonly Color[] Goods = { C("e0566b"), C("f2b94b"), C("46a6a8"), C("8b7fd0"), C("62bd8c"), C("ff9a3d"), C("6fa8dc") };

        // ==== スーパー ====
        public void Market(Batch b)
        {
            b.Begin(); Color floor = C("e6eef0"), wall = C("cfe3dc");
            b.Rect(0, 0, 80, 80, C("b9c6cc"));
            for (int i = -14; i <= 14; i++) for (int j = -9; j <= 9; j++) if (((i + j) & 1) == 0) b.Rect(i * 1.4f, j * 1.4f, 1.4f, 1.4f, new Color(1, 1, 1, .2f));
            b.Rect(0, .2f, 80, 9.9f, Ink); b.Rect(0, 0, 80, 8.7f, floor); for (int i = -14; i <= 14; i++) for (int j = -3; j <= 2; j++) if (((i + j) & 1) == 0) b.Rect(i * 1.45f, j * 1.45f + .72f, 1.45f, 1.45f, new Color(.55f, .75f, .78f, .13f));
            foreach (float y in new[] { 3.05f, 0, -3.05f }) for (int i = -9; i <= 9; i++) b.D("chev", i * 1.9f + .9f, y, .55f, .55f, new Color(.4f, .6f, .65f, .16f), y == 0 ? 180 : 0);
            // 奥: 冷蔵ケースと看板
            b.Rect(0, 4.98f, 80, 1.24f, wall); b.Rect(0, 4.36f, 80, .09f, A(Ink, .6f));
            string[] sec = { "野菜", "鮮魚", "精肉", "惣菜" };
            for (int i = 0; i < 8; i++)
            {
                float x = -10.5f + i * 3f; b.Round(x, 4.72f, 2.8f, .72f, .1f, Ink); b.Round(x, 4.72f, 2.66f, .58f, .08f, C("dff6ff"));
                for (int q = 0; q < 8; q++) b.D("dot", x - 1.1f + q * .31f, 4.62f, .3f, .28f, Goods[(i * 3 + q / 2) % Goods.Length]);
                if (i % 2 == 1) { b.Round(x, 5.55f, 1.7f, .6f, .1f, Ink); b.Round(x, 5.55f, 1.58f, .48f, .08f, C("3f9a76")); b.Text(sec[i / 2], x, 5.55f, .36f, Color.white, Clear0); }
            }
            // 手前: レジ
            for (int i = 0; i < 5; i++)
            {
                float x = -7.2f + i * 3.6f, y = -7.2f; b.Round(x + .1f, y - .12f, 1.5f, 3.2f, .2f, A(Ink, .2f)); b.Round(x, y, 1.5f, 3.2f, .2f, Ink); b.Round(x, y, 1.36f, 3.06f, .16f, C("f4e0be")); b.Rect(x - .2f, y, .7f, 2.7f, C("5a5580")); for (int q = 0; q < 3; q++) b.Round(x - .2f, y - .8f + q * .8f, .4f, .4f, .08f, Goods[(i + q * 2) % Goods.Length]);
                b.Round(x + .45f, y + .9f, .6f, .5f, .08f, Ink); b.Round(x, y + 2.0f, .8f, .8f, .4f, Ink); b.Round(x, y + 2.0f, .68f, .68f, .34f, i == 2 ? C("ff4056") : C("62bd8c")); b.Text(i + 1 + "", x, y + 2.0f, .46f, Color.white, Clear0);
            }
            b.Rect(0, -11.5f, 26, 2f, C("a9b4b8")); b.Text("無事マート", 0, -11.5f, 1.2f, A(Color.white, .9f), A(Ink, .35f)); b.End();
        }
        void Shelf(Batch b, Actor a)
        {
            float x = a.p.x, y = a.p.y, w = 3.5f; b.Round(x + .12f, y + .25f, w, .9f, .1f, A(Ink, .2f));
            b.Round(x, y + .58f, w + .14f, 1.34f, .1f, Ink); b.Round(x, y + .58f, w, 1.2f, .07f, C("8fa3b5")); b.Rect(x, y + 1.03f, w - .1f, .22f, C("b9c8d6"));
            for (int r = 0; r < 2; r++)
            {
                b.Rect(x, y + .1f + r * .44f, w - .1f, .07f, C("5a6b8f"));
                for (int i = 0; i < 11; i++) { int k = (i / 2 + r * 3 + a.seed * 2) % Goods.Length; b.Round(x - w / 2 + .25f + i * .3f, y + .28f + r * .44f, .25f, .3f, .05f, Ink); b.Round(x - w / 2 + .25f + i * .3f, y + .28f + r * .44f, .2f, .25f, .04f, Goods[k]); }
            }
            b.Round(x, y + 1.06f, 1.2f, .36f, .08f, Ink); b.Round(x, y + 1.06f, 1.1f, .27f, .06f, Yellow); b.Text(new[] { "特売", "菓子", "缶詰", "日用品" }[a.seed % 4], x, y + 1.06f, .24f, Ink, Clear0);
        }
        /// <summary>追われている間、主人公に貼られる札。</summary>
        void PriceTag(Batch b, Sim s)
        {
            if (s.mark <= 0) return; var p = s.player.p + new Vector2(.62f, 1.75f + s.player.z); float pu = s.mark < 1.5f && Mathf.Sin(clock * 30) > 0 ? .85f : 1 + .05f * Mathf.Sin(clock * 12);
            b.D("burst", p.x, p.y, .72f * pu, .6f * pu, Ink, 8); b.D("burst", p.x, p.y, .64f * pu, .52f * pu, Red, 8); b.Text("半額", p.x, p.y, .4f * pu, Yellow, Ink, .5f, 10);
        }

        // ==== 帰宅(暴風の夜道) ====
        public void Street(Batch b)
        {
            b.Begin(); Color road = C("4a4a72"), line = C("8c8db8"), walk = C("5f5f8a");
            b.Rect(0, 0, 80, 80, road); b.Rect(0, 12.5f, 80, 14, Ink); b.Rect(0, 12.6f, 80, 14, walk); b.Rect(0, -12.5f, 80, 14, Ink); b.Rect(0, -12.6f, 80, 14, walk);
            for (int i = -14; i <= 14; i++) { b.Rect(i * 1.5f, 10, .05f, 9, A(Ink, .25f)); b.Rect(i * 1.5f, -10, .05f, 9, A(Ink, .25f)); }
            for (int i = -9; i <= 9; i++) b.Rect(i * 2.2f, 0, 1.2f, .16f, A(line, .55f)); foreach (int s in new[] { -1, 1 }) b.Rect(0, s * 4.95f, 80, .14f, A(line, .7f));
            b.Text("無事に", -3.6f, -2.5f, 1.3f, A(line, .28f), Clear0); b.Text("帰ろう", 3.6f, 2.4f, 1.3f, A(line, .28f), Clear0);
            // 水たまり
            foreach (var q in new[] { new Vector3(-4.6f, 1.2f, 1.2f), new Vector3(3.4f, -3.4f, 1.5f), new Vector3(-1.2f, -3.9f, .9f), new Vector3(5.2f, 3.6f, 1f) }) { b.D("dot", q.x, q.y, q.z * 1.6f, q.z * .8f, A(C("8fb4e8"), .35f)); b.D("dot", q.x + .12f, q.y + .05f, q.z * 1.1f, q.z * .45f, A(C("bcd6ff"), .25f)); }
            // 店の明かり
            string[] shop = { "居酒屋 ぶじ", "コンビニ", "ラーメン", "質屋" }; Color[] sc = { C("e0566b"), C("46a6a8"), C("f2b94b"), C("8b7fd0") };
            for (int i = 0; i < 4; i++)
            {
                float x = -9.9f + i * 6.6f, y = 7.9f; b.Rect(x, y + 3, 6.1f, 8.2f, Ink); b.Rect(x, y + 3, 5.9f, 8f, C("3a3a5e")); b.Rect(x, y - .25f, 5.2f, 1.3f, C("ffe9a8")); b.Rect(x, y - .25f, .1f, 1.3f, Ink);
                b.Round(x, y + .95f, 5.5f, .95f, .12f, Ink); b.Round(x, y + .95f, 5.34f, .8f, .1f, Color.Lerp(sc[i], C("3a3a5e"), .45f)); b.Text(shop[i], x, y + .95f, .46f, A(C("fff3c0"), .6f), Clear0); b.D("soft", x, y - 1.6f, 7, 4, A(C("ffdf8a"), .4f));
                for (int q = 0; q < 3; q++) b.Round(x - 1.7f + q * 1.7f, y + 2.9f, 1f, 1.1f, .08f, (i + q) % 3 == 0 ? C("ffe9a8") : C("5a5a86"));
            }
            foreach (int s in new[] { -1, 1 }) { b.D("soft", s * 4.6f, -5.2f, 9, 6, A(C("ffdf8a"), .45f)); b.Rect(s * 4.6f, -6.4f, .16f, 2.6f, Ink); b.D("dot", s * 4.6f, -5.1f, .75f, .75f, Ink); b.D("dot", s * 4.6f, -5.1f, .58f, .58f, C("fff3c0")); Tree(b, s * 7.4f, -7.6f, .7f); Tree(b, s * 2.2f, -8.6f, .6f); }
            // 手前: 川沿いの道
            b.Rect(0, -16.6f, 80, 8, Ink); b.Rect(0, -16.7f, 80, 8, C("3f5a8c")); for (int i = 0; i < 22; i++) b.Rect(-20 + i * 5.3f % 40, -13.2f - i % 4 * .75f, 1.1f + i % 3 * .5f, .08f, A(C("bcd6ff"), .3f)); for (int i = -16; i <= 16; i++) { b.Rect(i * 1.3f, -12.2f, .12f, .9f, Ink); } b.Rect(0, -11.85f, 80, .14f, Ink); b.Rect(0, -12.3f, 80, .1f, Ink);
            foreach (var q in new[] { new Vector3(-4.2f, -8.4f, 1.1f), new Vector3(4.6f, -10.1f, 1.3f), new Vector3(.3f, -10.6f, .8f) }) b.D("dot", q.x, q.y, q.z * 1.6f, q.z * .7f, A(C("8fb4e8"), .3f));
            b.End();
        }
        void StormUnder(Batch b, Sim s)
        {
            if (s.gustWarn <= 0 && s.gustT <= 0) return; // 風向き: 路面に流れる矢印
            var d = s.gustDir; var n = new Vector2(-d.y, d.x); bool go = s.gustT > 0; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, al = go ? .3f : .24f + .2f * Mathf.PingPong(clock * 5, 1); Color c = A(go ? C("bcd6ff") : C("ff9a3d"), al);
            for (int i = 0; i < 6; i++) for (int j = -2; j <= 2; j++) { float span = d.x != 0 ? Mathf.Max(14.4f, halfX * 2 + 2) : 14.4f, n2 = d.x != 0 ? 1 : Mathf.Max(1, halfX / 6.2f); var p = d * Wrap(i * span / 6 + clock * (go ? 11 : 4), span) + n * ((j * 2.1f + (i & 1) * .9f) * n2); b.D("chev", p.x, p.y, 1.8f, 1.8f, c, ang); }
        }
        void StormOver(Batch b, Sim s, Vector2 half, Vector2 cam)
        {
            b.D("soft", s.player.p.x, s.player.p.y + .5f, 6.5f, 5.5f, new Color(1, .95f, .75f, .10f));
            var f = new Vector2(s.wind.x * 1.7f, -1 + s.wind.y * .8f); if (f.sqrMagnitude < .2f) f = new Vector2(.3f, -1); f.Normalize(); float ang = Mathf.Atan2(f.y, f.x) * Mathf.Rad2Deg, sp = 15 + 12 * s.wind.magnitude, W = half.x * 2 + 4, H = half.y * 2 + 4;
            for (int i = 0; i < 70; i++)
            {
                float u = i * 7.31f % W, v = i * 4.73f % H, k = .6f + i % 5 * .12f; var p = cam + new Vector2(Wrap(u + f.x * clock * sp * k, W), Wrap(v + f.y * clock * sp * k, H)); b.D("slash", p.x, p.y, .38f * k + .16f * s.wind.magnitude, .28f, new Color(.75f, .85f, 1f, .38f), ang);
            }
        }
        /// <summary>うねる予告線。実際の軌道と同じ式で描く。</summary>
        void SnakeLane(Batch b, Actor a)
        {
            float full = a.kind == Kind.Drunk ? 1.05f : .9f, u = Mathf.Clamp01(1 - a.t / full), w = (a.r + .08f) * 2 * Mathf.Lerp(.35f, 1, u), L = a.kind == Kind.Drunk ? 14 : 15; Color c = a.t <= .24f && Mathf.Sin(clock * 60) > 0 ? Color.white : Red; var q = a.p; const float st = .55f;
            for (float d = st; d < L; d += st) { var p = Sim.Snake(a, d); var v = p - q; float an = Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg; b.Rect((p.x + q.x) / 2, (p.y + q.y) / 2, v.magnitude + .02f, w, A(c, (.2f + .28f * u) * (1 - .5f * d / L)), an); q = p; }
            for (float d = clock * 4.5f % 1.1f; d < L; d += 1.1f) { var p = Sim.Snake(a, d); var v = Sim.Snake(a, d + .1f) - p; b.D("chev", p.x, p.y, .58f, .58f, A(Color.white, .75f * (1 - .6f * d / L)), Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg); }
            float hx = Mathf.Min(halfX - .6f, 7.4f); Alarm(b, Mathf.Clamp(a.p.x, -hx, hx), a.kind == Kind.Drunk ? a.p.y + 2.2f : Mathf.Clamp(a.p.y, -5.6f, 5.6f));
        }

        // ==== 自宅 ====
        public void Home(Batch b)
        {
            b.Begin(); Color mat = C("c9cf92"), edge = C("5f7a52"), wood = C("c98f5a"), wall = C("f4e6cc");
            b.Rect(0, 0, 80, 80, C("3f4a6b")); for (int i = 0; i < 26; i++) b.D("dot", -19 + i * 7.7f % 38, 7 + i * 3.1f % 9, .12f, .12f, new Color(1, 1, .85f, .7f));
            // 隣の家(PCの横幅で見える)
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * 11.8f; b.Round(x, 1.2f, 5.4f, 9.4f, .3f, Ink); b.Round(x, 1.2f, 5.1f, 9.1f, .25f, s < 0 ? C("5a5a86") : C("6a5578")); b.Rect(x, 3.9f, 5.1f, 3.4f, s < 0 ? C("46466e") : C("564364")); for (int i = 0; i < 4; i++) b.Rect(x, 2.5f + i * .85f, 5.1f, .07f, A(Ink, .5f));
                for (int i = 0; i < 2; i++) { b.Round(x - 1.2f + i * 2.4f, .4f, 1.5f, 1.5f, .1f, Ink); b.Round(x - 1.2f + i * 2.4f, .4f, 1.34f, 1.34f, .08f, (i == 0) == (s > 0) ? C("ffe9a8") : C("44446a")); b.Rect(x - 1.2f + i * 2.4f, .4f, .07f, 1.34f, Ink); }
                b.Round(x, -2.3f, 1.3f, 2.1f, .1f, Ink); b.Round(x, -2.35f, 1.14f, 1.95f, .08f, C("8a5f45")); b.D("soft", x, -2.2f, 6, 4, A(C("ffdf8a"), .3f));
            }
            // 家の外形と縁側、庭
            b.Rect(0, -13.2f, 80, 16, C("4f6b58")); for (int i = 0; i < 12; i++) b.D("dot", -13 + i * 2.4f, -8.6f - i % 3 * 1.5f, 1.2f, .6f, A(C("6b8a70"), .7f)); // 物干し
            foreach (float x in new[] { -4.2f, 4.2f }) { b.Line(new Vector2(x, -10.6f), new Vector2(x, -8.1f), .16f, Ink); b.D("dot", x, -10.6f, .7f, .35f, A(Ink, .35f)); } b.Line(new Vector2(-4.6f, -8.2f), new Vector2(4.6f, -8.2f), .1f, Ink);
            for (int i = 0; i < 5; i++) { float x = -3 + i * 1.5f; b.Round(x, -8.85f, 1.05f, 1.2f, .12f, Ink); b.Round(x, -8.85f, .92f, 1.07f, .1f, i == 2 ? Color.white : Goods[i + 1]); if (i == 2) b.Text("無事", x, -8.85f, .36f, Red, Clear0); else b.Rect(x, -8.6f, .92f, .14f, A(Color.white, .5f)); }
            foreach (int s in new[] { -1, 1 }) { Tree(b, s * 8.2f, -7f, .9f); Tree(b, s * 6.1f, -11.8f, .7f); Tree(b, s * 14.6f, -6.4f, 1f); }
            b.Round(0, .35f, 13.2f, 11.0f, .3f, Ink); b.Round(0, .35f, 12.9f, 10.7f, .25f, C("8a5f45")); b.Rect(0, -4.55f, 12f, .85f, wood); for (int i = 0; i < 9; i++) b.Rect(-5.2f + i * 1.3f, -4.55f, .05f, .85f, A(Ink, .35f));
            b.Rect(0, 0, 10.75f, 7.85f, Ink); b.Rect(0, 0, 10.6f, 7.7f, mat);
            // 畳
            for (int i = 0; i < 3; i++) for (int j = 0; j < 4; j++) { float x = -3.53f + i * 3.53f, y = -2.89f + j * 1.925f; b.Rect(x, y, 3.5f, 1.9f, (i + j) % 2 == 0 ? C("d3d89e") : mat); for (int q = 0; q < 6; q++) b.Rect(x, y - .78f + q * .31f, 3.4f, .03f, A(edge, .14f)); b.Rect(x, y - .93f, 3.5f, .09f, A(edge, .75f)); b.Rect(x, y + .93f, 3.5f, .09f, A(edge, .75f)); }
            // 奥の壁: 障子、時計、テレビ
            b.Rect(0, 4.62f, 10.75f, 1.5f, wall); b.Rect(0, 3.9f, 10.75f, .1f, A(Ink, .6f));
            foreach (float x in new[] { -3.7f, 3.9f }) { b.Rect(x, 4.62f, 2.5f, 1.3f, Ink); b.Rect(x, 4.62f, 2.38f, 1.18f, C("fffaf0")); for (int i = 1; i < 4; i++) b.Rect(x - 1.19f + i * .595f, 4.62f, .05f, 1.18f, wood); b.Rect(x, 4.62f, 2.38f, .05f, wood); }
            b.D("dot", -1.5f, 4.75f, .9f, .9f, Ink); b.D("dot", -1.5f, 4.75f, .76f, .76f, Color.white); b.Line(new Vector2(-1.5f, 4.75f), new Vector2(-1.5f, 5.02f), .06f, Ink); b.Line(new Vector2(-1.5f, 4.75f), new Vector2(-1.32f, 4.65f), .06f, Red);
            b.Round(.9f, 4.55f, 2.1f, 1.25f, .1f, Ink); b.Round(.9f, 4.6f, 1.9f, 1.02f, .06f, C("7cc7e8")); b.Text("本日は無事", .9f, 4.6f, .3f, Color.white, Ink);
            foreach (int s in new[] { -1, 1 }) { b.Rect(s * 5.42f, -.6f, .22f, 3.4f, C("fff0b8")); } // 左右の襖は開いている
            // 布団(ゴール)
            b.Round(3.75f, -2.6f, 2.1f, 1.5f, .25f, A(Ink, .25f)); b.Round(3.7f, -2.5f, 2.1f, 1.5f, .25f, Ink); b.Round(3.7f, -2.5f, 1.96f, 1.36f, .2f, Color.white); b.Round(3.45f, -2.5f, 1.4f, 1.36f, .2f, C("6fa8dc")); b.Round(4.35f, -2.5f, .5f, .8f, .15f, C("dfe9ff"));
            b.D("soft", 0, 0, 15, 11, new Color(1, .86f, .5f, .22f)); b.End();
        }
        void Kotatsu(Batch b, Actor a)
        {
            float x = a.p.x, y = a.p.y; b.Round(x, y + .5f, 2.5f, 1.5f, .4f, Ink); b.Round(x, y + .5f, 2.36f, 1.36f, .35f, C("d9566b")); for (int i = 0; i < 4; i++) b.Rect(x - .8f + i * .53f, y + .12f, .12f, .5f, A(Color.white, .35f));
            b.Round(x, y + .74f, 1.76f, .92f, .12f, Ink); b.Round(x, y + .76f, 1.62f, .78f, .1f, C("c98f5a")); for (int i = 0; i < 3; i++) b.D("orange", x - .2f + i * .22f, y + .78f + (i == 1 ? .14f : 0), .8f, .8f, Color.white);
        }
        void Sofa(Batch b, Actor a)
        {
            float x = a.p.x, y = a.p.y; b.Round(x, y + .62f, 2.7f, 1.2f, .25f, Ink); b.Round(x, y + .62f, 2.56f, 1.06f, .2f, C("3f8f86")); b.Round(x, y + .34f, 2.1f, .5f, .15f, C("5fb8a8")); foreach (int s in new[] { -1, 1 }) { b.Round(x + s * 1.18f, y + .42f, .4f, .8f, .15f, Ink); b.Round(x + s * 1.18f, y + .42f, .28f, .68f, .12f, C("4fa398")); }
            b.Round(x + .55f, y + .6f, .5f, .42f, .1f, Yellow);
        }
        void HomeUnder(Batch b, Sim s)
        {
            foreach (var a in s.actors)
            {
                if (a.kind == Kind.Kid && a.wind > 0)
                {
                    float k = 1 - a.wind / Sim.LeapTime, R = Sim.LeapR; var g = a.goal; bool hot = k > .7f && Mathf.Sin(clock * 50) > 0;
                    b.D("dot", g.x, g.y, R * 2.06f, R * 2.06f, A(Red, .18f + .14f * k)); b.D("dot", g.x, g.y, R * 2.06f * k, R * 2.06f * k, A(Red, .3f)); b.D("ring", g.x, g.y, R * 1.03f, R * 1.03f, hot ? Color.white : Red); b.D("dot", a.p.x, a.p.y, .6f, .4f, A(Ink, .4f));
                }
                if (a.swing > 0) { float k = a.swing / .4f; b.D("ring", a.p.x, a.p.y, Sim.LeapR * (1.15f - .1f * k), Sim.LeapR * (1.15f - .1f * k), A(Color.white, k)); }
            }
        }

        void Furniture(Batch b, Actor a, int stage) { if (stage == 2) Desk(b, a); else if (stage == 4) Shelf(b, a); else if (a.seed == 0) Kotatsu(b, a); else Sofa(b, a); }
        void SignBoard(Batch b, Actor a)
        {
            var m = M2.T(a.p.x, a.p.y + .55f + a.z) * M2.TRS(0, 0, a.st == St.Idle ? 78 : a.rot + Mathf.Sin(clock * 16 + a.seed) * 13, 1, 1); b.D("sign", m); if (b.sil == null) b.Text(a.seed % 2 == 0 ? "営業中" : "大売出し", m.x, m.y, .25f, Ink, Clear0, .5f, a.st == St.Idle ? 78 : a.rot + Mathf.Sin(clock * 16 + a.seed) * 13);
        }
    }
}
