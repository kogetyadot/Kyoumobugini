using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>職場と食堂の絵。</summary>
    public partial class View
    {
        readonly List<Vector2> path = new List<Vector2>(); readonly List<Actor> desks = new List<Actor>();

        // ==== 職場 ====
        public void Office(Batch b)
        {
            b.Begin(); Color floor = C("b7c9d3"), wall = C("f1ead9"), trim = C("7d86a6"), wood = C("d9a566");
            b.Rect(0, 0, 80, 80, C("d8cfc0")); // 廊下
            for (int i = -14; i <= 14; i++) for (int j = -8; j <= 8; j++) if (((i + j) & 1) == 0) b.Rect(i * 1.6f, j * 1.6f, 1.6f, 1.6f, new Color(1, 1, 1, .16f));
            for (int s = -1; s <= 1; s += 2)
            {   // 両隣は会議室(暗くする)
                b.Round(s * 13.4f, .2f, 12.2f, 9.8f, .3f, Ink); b.Round(s * 13.4f, .2f, 11.9f, 9.5f, .25f, C("a9b4cc"));
                b.Round(s * 11.2f, .2f, 4.4f, 5.6f, .7f, Ink); b.Round(s * 11.2f, .3f, 4.2f, 5.3f, .6f, wood);
                for (int i = 0; i < 3; i++) { b.Round(s * 8.4f, 2.0f - i * 1.8f, .8f, .9f, .25f, Ink); b.Round(s * 8.4f, 2.0f - i * 1.8f, .66f, .76f, .2f, C("5a6fb0")); b.Rect(s * 10f, 2.0f - i * 1.8f, .6f, .8f, Color.white, s * 6); }
                b.Round(s * 13.4f, .2f, 12f, 9.6f, .3f, A(Ink, .38f));
            }
            // この部屋
            b.Round(0, .55f, 13.5f, 10.6f, .3f, Ink); b.Round(0, .55f, 13.2f, 10.3f, .25f, trim); b.Rect(0, 0, 12.7f, 8.7f, floor);
            for (int i = 0; i < 8; i++) for (int j = 0; j < 6; j++) if (((i + j) & 1) == 0) b.Rect(-5.56f + i * 1.5875f, -3.62f + j * 1.45f, 1.5875f, 1.45f, new Color(1, 1, 1, .13f));
            b.Rect(0, 0, 12.7f, 1.5f, new Color(1, .95f, .7f, .16f)); // 中央の通路
            // 奥の壁: 窓と標語
            b.Rect(0, 4.98f, 12.7f, 1.3f, wall); b.Rect(0, 4.36f, 12.7f, .09f, A(Ink, .6f));
            foreach (float x in new[] { -4.3f, 4.3f }) { b.Round(x, 5.02f, 3.5f, .98f, .1f, Ink); b.Round(x, 5.02f, 3.34f, .82f, .08f, C("a5e3f2")); for (int i = 0; i < 5; i++) b.Rect(x - 1.3f + i * .62f, 4.72f + (i * 7 % 3) * .07f, .44f, .3f + (i * 7 % 3) * .14f, C("7cb7cf")); b.Rect(x, 5.02f, .07f, .82f, Ink); }
            b.Round(0, 5.02f, 4.3f, .98f, .08f, Ink); b.Round(0, 5.02f, 4.16f, .84f, .06f, Color.white); b.Text("今月の目標", 0, 5.25f, .24f, A(Ink, .7f), Clear0); b.Text("無事故 0日目", 0, 4.9f, .46f, Red, Clear0);
            // 廊下側の壁と出入口
            foreach (int s in new[] { -1, 1 }) { b.Rect(s * 6.5f, 0, .34f, 1.9f, C("fff0b8")); b.Rect(s * 6.5f, 1.0f, .4f, .14f, Ink); b.Rect(s * 6.5f, -1.0f, .4f, .14f, Ink); Plant(b, s * 5.95f, 4.0f); }
            // 手前の廊下: 自販機とソファ
            for (int i = 0; i < 2; i++) { float x = -4.6f + i * 1.7f; b.Round(x, -6.6f, 1.5f, 2.3f, .15f, Ink); b.Round(x, -6.6f, 1.36f, 2.16f, .12f, i == 0 ? C("e0566b") : C("4f8fd0")); b.Round(x, -6.2f, 1.1f, 1.1f, .08f, C("e9f6ff")); for (int q = 0; q < 8; q++) b.Round(x - .39f + q % 4 * .26f, -5.95f - q / 4 * .48f, .16f, .34f, .06f, q % 3 == 0 ? C("ff9a2e") : q % 3 == 1 ? C("46a6a8") : C("8b7fd0")); b.Rect(x, -7.3f, 1f, .3f, Ink); }
            b.Round(2.6f, -6.7f, 4.4f, 1.3f, .35f, Ink); b.Round(2.6f, -6.7f, 4.24f, 1.14f, .3f, C("46a6a8")); b.Round(2.6f, -6.95f, 3.5f, .6f, .2f, C("7fd0c8")); Plant(b, 5.8f, -6.5f);
            for (int i = 0; i < 3; i++) { float x = -4.2f + i * 4.2f; b.Round(x, -11.2f, 2.8f, 3.4f, .15f, Ink); b.Rect(x, -11.3f, 2.5f, 3.1f, C("c3c9dc")); b.Rect(x, -11.3f, .06f, 3.1f, Ink); b.Round(x, -9.2f, 1.1f, .5f, .1f, Ink); b.Text(new[] { "上", "満員", "点検中" }[i], x, -9.2f, .32f, C("ff9a3d"), Clear0); }
            b.D("soft", -4, 5, 18, 12, new Color(1, .95f, .7f, .22f)); b.End();
        }
        void Plant(Batch b, float x, float y) { b.D("dot", x + .08f, y - .22f, .9f, .6f, A(Ink, .2f)); b.Round(x, y - .15f, .62f, .52f, .14f, Ink); b.Round(x, y - .15f, .48f, .38f, .1f, C("c9744f")); b.D("tree", x, y + .3f, .48f, .5f, Color.white); }

        /// <summary>机は人と前後関係を持つので、人と一緒に奥から順に描く。</summary>
        void AddDesks(Sim s)
        {
            while (desks.Count < s.boxes.Count) desks.Add(new Actor { kind = Kind.Desk, seed = desks.Count });
            for (int i = 0; i < s.boxes.Count; i++) { desks[i].p = s.boxes[i].c - new Vector2(0, s.boxes[i].h.y); order.Add(desks[i]); }
        }
        void Desk(Batch b, Actor a)
        {
            float x = a.p.x, y = a.p.y; b.Round(x + .1f, y + .34f, 2.5f, 1.0f, .12f, A(Ink, .2f));
            b.Round(x, y + .3f, 2.42f, .74f, .1f, Ink); b.Round(x, y + .3f, 2.28f, .6f, .08f, C("8e6a4c"));       // 前板
            b.Round(x, y + .72f, 2.5f, .78f, .14f, Ink); b.Round(x, y + .74f, 2.36f, .62f, .11f, C("e8bd84")); // 天板
            foreach (int k in new[] { -1, 1 })
            {
                float px = x + k * .62f; b.Rect(px, y + .86f, .12f, .2f, Ink); b.Round(px, y + 1.18f, .78f, .56f, .08f, Ink); b.Round(px, y + 1.18f, .66f, .44f, .05f, C("5a6b8f"));
                float bl = Mathf.Sin(clock * 3 + a.seed * 2 + k) * .03f; b.Rect(px - .08f, y + 1.25f, .34f + bl, .05f, C("a5e3f2")); b.Rect(px - .03f, y + 1.14f, .44f - bl, .05f, C("a5e3f2"));
                b.Round(px, y + .62f, .56f, .17f, .05f, Color.white);
            }
            for (int i = 0; i < 3; i++) b.Rect(x + (i - 1) * .03f, y + .68f + i * .07f, .36f, .09f, i % 2 == 0 ? Color.white : C("dfe4f0"));
        }

        /// <summary>壁や机で曲がる予告線。実際に通る道筋をそのまま見せる。</summary>
        void PathLane(Batch b, Sim s, Actor a)
        {
            bool tele = a.st == St.Tele, chair = a.kind == Kind.Chair || a.kind == Kind.Vac; if (!tele && !(chair && a.st == St.Dash)) return;
            float full = chair ? 1.2f : a.enter ? 1.25f : .9f, u = tele ? Mathf.Clamp01(1 - a.t / full) : 1, r = chair ? a.r : .26f; bool locked = tele && a.t <= .24f;
            s.Trace(a.p, a.aim, r, tele ? chair ? 17 : 15 : 6, chair ? tele ? 2 : 1 : 0, path); float w = r * 2 * Mathf.Lerp(.3f, 1, u), run = 0;
            Color c = locked && Mathf.Sin(clock * 60) > 0 ? Color.white : Red;
            for (int i = 1; i < path.Count; i++)
            {
                Vector2 d = path[i] - path[i - 1]; float L = d.magnitude; if (L < .05f) continue; d /= L; float an = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, f = tele ? i == 1 ? 1 : i == 2 ? .75f : .45f : i == 1 ? .4f : .28f; var m = (path[i] + path[i - 1]) / 2;
                b.Rect(m.x, m.y, L, w, A(c, (.18f + .3f * u) * f), an);
                for (float q = Mathf.Repeat(clock * 4.5f - run, 1f); q < L; q += 1f) { var p = path[i - 1] + d * q; b.D("chev", p.x, p.y, .6f, .6f, A(Color.white, .75f * f), an); }
                run += L; if (chair && i < path.Count - 1) { b.D("dot", path[i].x, path[i].y, .5f, .5f, A(Ink, f)); b.D("dot", path[i].x, path[i].y, .36f, .36f, A(Yellow, f)); }
            }
            if (tele) { b.D("dot", a.p.x, a.p.y, 1.1f, .8f, A(Red, .35f + .3f * u)); if (!a.enter) Alarm(b, a.p.x, a.p.y + 2.25f); }
        }
        void Alarm(Batch b, float x, float y) { float pu = 1 + .18f * Mathf.Sin(clock * 22); b.D("burst", x, y, .6f * pu, .6f * pu, Ink, clock * 60); b.D("burst", x, y, .5f * pu, .5f * pu, Red, clock * 60); b.Text("!", x, y, .75f * pu, Color.white, Ink); }

        // ==== 食堂 ====
        public void Lunch(Batch b)
        {
            b.Begin(); Color floor = C("f0dfc0"), tile = C("e3c99c"), steel = C("cfd6e4");
            b.Rect(0, 0, 80, 80, floor);
            for (int i = -14; i <= 14; i++) for (int j = -12; j <= 4; j++) if (((i + j) & 1) == 0) b.Rect(i * 1.5f, j * 1.5f - .4f, 1.5f, 1.5f, A(tile, .5f));
            // 行列の列: 床の線と番号。1列だけ空く
            for (int i = 0; i < 4; i++)
            {
                float x = Sim.LaneX[i]; b.Round(x, 2.35f, 1.5f, 4.1f, .2f, A(Color.white, .42f));
                foreach (int s in new[] { -1, 1 }) for (int q = 0; q < 6; q++) b.Rect(x + s * .75f, .65f + q * .7f, .07f, .4f, A(C("c9744f"), .8f));
            }
            // 厨房とカウンター
            b.Rect(0, 12.6f, 80, 15, C("9fb3c8")); for (int i = -14; i <= 14; i++) for (int j = 0; j < 7; j++) b.Round(i * 1.5f + (j & 1) * .75f, 6.2f + j * .95f, 1.42f, .87f, .06f, C("b4c6d8"));
            b.Rect(0, 4.95f, 80, 1.15f, Ink); b.Rect(0, 5.1f, 80, .74f, steel); b.Rect(0, 5.36f, 80, .1f, Color.white); b.Rect(0, 4.56f, 80, .3f, C("e0566b"));
            string[] menu = { "カレー", "ラーメン", "無事定食", "日替わり" }; Color[] mc = { C("f2b94b"), C("e0566b"), C("46a6a8"), C("8b7fd0") };
            for (int i = 0; i < 4; i++) { float x = Sim.LaneX[i]; b.Round(x, 6.0f, 2.5f, .92f, .12f, Ink); b.Round(x, 6.0f, 2.36f, .78f, .1f, mc[i]); b.Text(menu[i], x, 6.0f, .46f, Color.white, Ink); }
            foreach (float x in new[] { -3f, 0f, 3f }) { b.D("dot", x, 5.12f, .85f, .42f, Ink); b.D("dot", x, 5.14f, .73f, .32f, C("fff6e2")); b.D("dot", x, 5.15f, .5f, .2f, C("e8a04a")); }
            foreach (int s in new[] { -1, 1 }) { b.Round(s * 9.5f, 7.6f, 4.4f, 2.2f, .2f, Ink); b.Round(s * 9.5f, 7.6f, 4.2f, 2f, .16f, C("7d8aa3")); for (int i = 0; i < 3; i++) { b.D("dot", s * 9.5f - 1.3f + i * 1.3f, 7.9f, .9f, .9f, Ink); b.D("dot", s * 9.5f - 1.3f + i * 1.3f, 7.9f, .7f, .7f, i == 1 ? C("ff9a2e") : C("5a6b8f")); } }
            // 食べる席。走る人の通り道は空ける
            foreach (int s in new[] { -1, 1 }) for (int j = 0; j < 4; j++) Table(b, s * 10.6f, 2.4f - j * 3.0f, j + s);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) Table(b, -4.4f + i * 4.4f, -7.9f - j * 2.9f, i + j * 2);
            b.D("soft", 4, -2, 26, 18, new Color(1, .95f, .7f, .25f)); b.End();
        }
        void Table(Batch b, float x, float y, int n)
        {
            foreach (int q in new[] { -1, 1 }) foreach (int r in new[] { -1, 1 }) { b.D("dot", x + q * .75f, y + r * .95f, .72f, .62f, Ink); b.D("dot", x + q * .75f, y + r * .95f, .58f, .48f, C("e0566b")); }
            b.Round(x + .12f, y - .14f, 3.0f, 1.5f, .3f, A(Ink, .2f)); b.Round(x, y, 3.0f, 1.5f, .3f, Ink); b.Round(x, y, 2.84f, 1.34f, .25f, C("fff6e2"));
            if ((n & 1) == 0) { b.Round(x - .7f, y, .9f, .7f, .1f, C("c9744f")); b.D("dot", x - .7f, y, .55f, .55f, Ink); b.D("dot", x - .7f, y, .45f, .45f, C("e8a04a")); } else { b.D("dot", x + .6f, y, .62f, .62f, Ink); b.D("dot", x + .6f, y, .52f, .52f, Color.white); b.D("dot", x + .6f, y, .34f, .34f, C("8fbf6f")); }
        }

        void LunchUnder(Batch b, Sim s)
        {
            for (int i = 0; i < 3; i++) b.D("chef", M2.TRS(-3 + i * 3, 5.72f + .04f * Mathf.Abs(Mathf.Sin(clock * 5 + i)), Mathf.Sin(clock * 2 + i * 2) * 4, 1, 1));
            Puddles(b, s);
            if (s.puddingT > 0)
            {
                float k = Mathf.Clamp01(1 - (s.puddingT - 1.3f) / Sim.PuddingTele), pu = 1 + .06f * Mathf.Sin(clock * 16); var p = s.pudding;
                b.D("dot", p.x, p.y, 2.9f, 2.1f, A(Red, .16f + .14f * k)); b.D("ring", p.x, p.y, 1.5f * pu, 1.08f * pu, Red); b.D("ring", p.x, p.y, Mathf.Lerp(3.2f, 1.5f, k), Mathf.Lerp(2.3f, 1.08f, k), A(Red, .7f)); b.D("pudding", p.x, p.y - .1f, 1.25f, 1.25f, Color.white, Mathf.Sin(clock * 12) * 5);
            }
        }
        void Puddles(Batch b, Sim s)
        {
            foreach (var q in s.puddles)
            {
                float k = Mathf.Clamp01(q.age * 6) * Mathf.Clamp01(q.t * 1.5f), w = q.r * 2 * k, h = w / 1.4f; float x = q.p.x, y = q.p.y;
                Color rim = q.owned ? Yellow : C("b5692c"), soup = C("eda64e");
                foreach (var o in Blob) { b.D("dot", x + o.x * w, y + o.y * h, w * o.z + .16f, h * o.z + .16f, A(Ink, .55f)); }
                foreach (var o in Blob) b.D("dot", x + o.x * w, y + o.y * h, w * o.z + .08f, h * o.z + .08f, rim);
                foreach (var o in Blob) b.D("dot", x + o.x * w, y + o.y * h, w * o.z, h * o.z, soup);
                b.D("dot", x - .22f * w, y + .16f * h, w * .26f, h * .14f, new Color(1, 1, 1, .6f)); b.D("naruto", x + .14f * w, y - .08f * h, k, k * .8f, Color.white, q.p.x * 90);
                for (int i = 0; i < 3; i++) b.Line(new Vector2(x - .28f * w + i * .1f, y - .2f * h + i * .05f), new Vector2(x - .02f * w + i * .1f, y - .28f * h + i * .05f), .05f, C("fff0b0"));
            }
        }
        static readonly Vector3[] Blob = { new Vector3(0, 0, .8f), new Vector3(-.3f, .08f, .45f), new Vector3(.28f, -.12f, .5f), new Vector3(.2f, .26f, .34f) };

        /// <summary>目的地が決まっている人の予告線(列の移動・プリン)。</summary>
        void GoalLane(Batch b, Actor a)
        {
            var d = a.goal - a.p; float L = d.magnitude; if (L < .1f) return; d /= L; float an = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, u = Mathf.Clamp01(1 - a.t / 1.3f); Color c = a.t <= .24f && Mathf.Sin(clock * 60) > 0 ? Color.white : Red;
            b.D("dot", a.p.x, a.p.y, 1.1f, .8f, A(Red, .35f + .3f * u)); var m = (a.goal + a.p) / 2; b.Rect(m.x, m.y, L, .56f, A(c, .14f + .22f * u), an);
            for (float q = clock * 4 % .9f; q < L; q += .9f) { var p = a.p + d * q; b.D("chev", p.x, p.y, .55f, .55f, A(Color.white, .7f), an); }
        }
    }
}
