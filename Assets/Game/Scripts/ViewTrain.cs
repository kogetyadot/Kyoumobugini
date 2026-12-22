using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>満員電車の絵。車窓の外は流れ、車内の床・座席・ドア・つり革が揺れに反応する。</summary>
    public partial class View
    {
        readonly List<Actor> seatTop = new List<Actor>(), seatLow = new List<Actor>();
        static readonly float[] SeatX = { -2f, 2f };
        static readonly string[] Ads = { "転職するなら、今日。", "その椅子、空きません。" };

        public void Car(Batch b)
        {
            if (seatTop.Count == 0)
                foreach (float x in SeatX) for (int i = 0; i < 3; i++)
                    {
                        seatTop.Add(new Actor { kind = Kind.Walker, st = St.Walk, seat = true, p = new Vector2(x + (i - 1) * .86f, 3.42f), skin = 11 + seatTop.Count * 37, face = i == 1 ? 1 : -1, seed = i });
                        seatLow.Add(new Actor { kind = Kind.Walker, st = St.Walk, seat = true, p = new Vector2(x + (i - 1) * .86f, -4.85f), skin = 5 + seatLow.Count * 53, aim = Vector2.up, face = 1, seed = i });
                    }
            b.Begin();
            Color wall = C("f3ead2"), floor = C("c3c9dc"), steel = C("8f97b5"), green = C("2f9c84"), seat = C("e0566b"), seatD = C("b43c55");
            for (int car = -1; car <= 1; car++)
            {   // 中央が遊ぶ車両、左右は隣の車両(暗くする)
                float ox = car * 14.1f, w = 13.5f;
                b.Round(ox, .1f, w + .3f, 11.2f, .7f, Ink); b.Round(ox, .1f, w, 10.9f, .6f, green); b.Rect(ox, 5.0f, w - .5f, .16f, C("fff6e2")); b.Rect(ox, -4.98f, w - .5f, .16f, C("fff6e2"));
                b.Rect(ox, .1f, w - .5f, 9.8f, floor);
                for (int i = 0; i < 7; i++) b.Rect(ox - 5.4f + i * 1.8f, 0, .9f, 6.6f, new Color(1, 1, 1, .10f));
                b.Rect(ox, 0, w - .5f, .9f, new Color(1, 1, 1, .10f));
                // 奥の壁・窓・座席
                b.Rect(ox, 4.15f, w - .5f, 1.6f, wall); b.Rect(ox, 3.36f, w - .5f, .08f, A(Ink, .5f));
                foreach (float x in SeatX)
                {
                    b.Round(ox + x, 4.42f, 2.5f, .86f, .18f, Ink); b.Round(ox + x, 4.42f, 2.34f, .7f, .12f, C("a5e3f2"));
                    b.Round(ox + x, 3.72f, 2.74f, .86f, .2f, Ink); b.Round(ox + x, 3.72f, 2.6f, .72f, .16f, seatD); b.Round(ox + x, 3.5f, 2.6f, .34f, .14f, seat);
                }
                foreach (float x in new[] { -5.75f, 5.75f }) { b.Round(ox + x, 4.1f, 1.2f, 1.2f, .12f, Ink); b.Round(ox + x, 4.1f, 1.08f, 1.08f, .1f, C("fff6e2")); b.Text(x < 0 ? "急停車" : "寝過ごし", ox + x, 4.32f, .25f, C("ff4056"), Clear0); b.Text("注意", ox + x, 3.9f, .38f, Ink, Clear0); }
                // ドア前の床
                foreach (float x in DoorXs) foreach (int s in new[] { 1, -1 }) { b.Rect(ox + x, s * 3.05f, 1.5f, .5f, A(C("ffd84a"), .55f)); for (int i = 0; i < 4; i++) b.Rect(ox + x - .55f + i * .37f, s * 3.05f, .12f, .5f, A(Color.white, .5f)); }
                if (car != 0) b.Rect(ox, .1f, w, 10.9f, A(Ink, .42f));
            }
            foreach (int s in new[] { -1, 1 }) { b.Rect(s * 7.05f, 0, .7f, 3.4f, Ink); b.Rect(s * 7.05f, 0, .7f, 3.1f, C("5a5580")); b.Rect(s * 6.52f, 0, .16f, 9.7f, Ink); b.Rect(s * 6.52f, 0, .09f, 9.6f, steel); }
            b.End();
        }
        static readonly Color Clear0 = new Color(0, 0, 0, 0); static readonly float[] DoorXs = Sim.DoorX;

        static float Wrap(float x, float span) => Mathf.Repeat(x + span / 2, span) - span / 2;

        /// <summary>車両の外。速度に合わせて流れる。</summary>
        public void Outside(Batch b, Sim s)
        {
            b.Begin(); b.Rect(0, 0, 80, 80, C("a9cf9b")); float X = s.trainX;
            foreach (int k in new[] { 1, -1 })
            {
                b.Rect(0, k * 7.3f, 80, 3.1f, C("bdb2a6")); // 隣の線路
                for (int i = 0; i < 26; i++) b.Rect(Wrap(i * 1.3f - X, 33.8f), k * 7.4f, .42f, 2.3f, C("8a7768"));
                foreach (float o in new[] { -.7f, .7f }) { b.Rect(0, k * 7.4f + o, 80, .2f, Ink); b.Rect(0, k * 7.4f + o + .03f, 80, .1f, C("e6e9f2")); }
                for (int i = 0; i < 9; i++)
                {   // 沿線の家と木
                    float x = Wrap(i * 4.4f + (k > 0 ? 0 : 2) - X * .92f, 39.6f), y = k * 11.2f; Color r = i % 3 == 0 ? C("ff8a66") : i % 3 == 1 ? C("5fb0d0") : C("f2b94b");
                    b.Round(x + .2f, y - .2f, 2.7f, 2.4f, .2f, A(Ink, .25f)); b.Round(x, y, 2.7f, 2.4f, .2f, Ink); b.Round(x, y, 2.54f, 2.24f, .16f, r); b.Rect(x, y, 2.5f, .1f, A(Ink, .3f)); b.Rect(x, y - .55f, 2.5f, 1.05f, A(Ink, .12f));
                    b.D("tree", x + 2.15f, y + k * .3f, .6f, .6f, Color.white); b.D("tree", x + 1.1f, y + k * 3f, .9f, .9f, Color.white);
                }
            }
            // 駅のホーム: 速度が落ちるほど近づく
            float near = s.doors || s.doorOpen > 0 ? 0 : s.time < 15 ? Mathf.Max(0, (14.4f - s.time) * 16f * Mathf.Max(.12f, s.trainV)) : -(s.trainX - platX) ; if (s.doors) platX = s.trainX;
            bool show = s.stage == Stage.Train && s.time > 10.5f && s.time < 24 && (s.time < 15 || platX > 0);
            if (show && Mathf.Abs(near) < 45)
            {
                float y = s.doorSide * 8.1f; b.Rect(near, y, 44, 5f, Ink); b.Rect(near, y, 43.8f, 4.8f, C("e9dcc6")); b.Rect(near, s.doorSide * 6.5f, 43.8f, .42f, Yellow);
                for (int i = -2; i <= 2; i++) { float x = near + i * 8f + 2; b.Round(x, y + .5f, 4.4f, 1.3f, .15f, Ink); b.Round(x, y + .5f, 4.2f, 1.1f, .12f, Color.white); b.Rect(x, y + .12f, 4.2f, .2f, C("2f9c84")); b.Text("無事ヶ丘", x, y + .62f, .62f, Ink, Clear0); }
            }
            b.End();
        }
        float platX;

        public void TrainUnder(Batch b, Sim s)
        {
            // 窓の外の流れる影
            foreach (float x in SeatX) for (int i = 0; i < 3; i++) { float q = Wrap(i * .9f - s.trainX * .8f, 2.7f); float w = Mathf.Min(.4f, 1.1f - Mathf.Abs(q)); if (w > 0) b.Rect(x + q, 4.34f, w, .5f, A(C("62bd8c"), .65f)); }
            for (int i = 0; i < 2; i++) { float sw = -s.sway.x * 14; var m = M2.TRS(SeatX[i], 5.02f, sw, 1, 1); b.D("px", m * M2.TRS(0, -.24f, 0, 2.3f * 4, .46f * 4), Ink); b.D("px", m * M2.TRS(0, -.24f, 0, 2.2f * 4, .38f * 4), Yellow); b.Text(Ads[i], SeatX[i] + sw * .004f, 4.78f, .2f, Ink, Clear0, .5f, sw); }
            // ドア
            foreach (float x in DoorXs)
            {
                float o = s.doorSide > 0 ? s.doorOpen : 0, lo = s.doorSide < 0 ? s.doorOpen : 0;
                b.Rect(x, 4.2f, 1.66f, 1.8f, Ink); if (o > 0) b.Rect(x, 4.2f, 1.5f, 1.7f, C("fff0b8"));
                foreach (int k in new[] { -1, 1 }) { float w = .74f * (1 - o * .86f), cx = x + k * (.75f - w / 2); b.Rect(cx, 4.2f, w, 1.7f, C("dfe4f0")); b.Rect(cx, 4.5f, w * .62f, .8f, C("a5e3f2")); b.Rect(x + k * .02f * (1 - o), 4.2f, .03f, 1.7f, A(Ink, 1 - o)); }
                b.Rect(x, -4.72f, 1.66f, .66f, Ink); if (lo > 0) b.Rect(x, -4.72f, 1.5f, .56f, C("fff0b8")); foreach (int k in new[] { -1, 1 }) { float w = .74f * (1 - lo * .86f); b.Rect(x + k * (.75f - w / 2), -4.72f, w, .5f, C("dfe4f0")); }
            }
            foreach (var a in seatTop) Person(b, a, false, a.p, 0);
            // 揺れの予告: 床に流れる大きな矢印
            if (s.warn > 0)
            {
                var d = s.lurchDir; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, k = 1 - s.warn / Sim.WarnTime; Color c = A(s.finale ? Red : C("ff9a3d"), .22f + .3f * k);
                for (int i = 0; i < 6; i++) for (int j = -1; j <= 1; j++)
                    {
                        float u = Wrap(i * 2.1f + clock * 5f, 12.6f) * (d.x + d.y), v = j * 2.1f; var p = d.x != 0 ? new Vector2(u, v) : new Vector2(-6.3f + (i + .5f) * 2.1f, Wrap(v + clock * 4f * d.y, 6.3f));
                        if (Mathf.Abs(p.y) < 3.1f && Mathf.Abs(p.x) < 6.1f) b.D("chev", p.x, p.y, 2.1f, 2.1f, c, ang);
                    }
            }
            // リュックの振り回し範囲
            foreach (var a in s.actors)
            {
                if (a.wind > 0) { float k = 1 - a.wind / Sim.WindTime, R = Sim.SwingR; b.D("dot", a.p.x, a.p.y, R * 2.08f, R * 2.08f, A(Red, .16f + .12f * k)); b.D("dot", a.p.x, a.p.y, R * 2.08f * k, R * 2.08f * k, A(Red, .28f)); b.D("ring", a.p.x, a.p.y, R * 1.03f, R * 1.03f, k > .75f && Mathf.Sin(clock * 50) > 0 ? Color.white : Red); }
                if (a.swing > 0) { float k = a.swing / .4f; b.D("ring", a.p.x, a.p.y, Sim.SwingR * 1.05f, Sim.SwingR * 1.05f, A(Color.white, k)); }
            }
        }

        public void TrainOver(Batch b, Sim s)
        {
            foreach (var a in seatLow) Person(b, a, false, a.p, 0);
            foreach (float x in SeatX) { b.Round(x, -4.42f, 2.84f, .9f, .22f, Ink); b.Round(x, -4.42f, 2.7f, .76f, .18f, C("b43c55")); b.Round(x, -4.15f, 2.7f, .2f, .1f, C("e0566b")); }
            // つり革: 揺れの向きに傾く
            for (int r = 0; r < 2; r++) for (int i = 0; i < 9; i++)
                {
                    float x = -5.6f + i * 1.4f, y = r == 0 ? 3.3f : -1.0f, sw = s.sway.x * 38 + s.sway.y * 14 + Mathf.Sin(clock * 5 + i) * 4 * s.trainV; float al = (s.player.p - new Vector2(x, y - 1.2f)).sqrMagnitude < 2.2f ? .25f : .8f;
                    b.D("strap", M2.TRS(x, y, sw, .9f, .9f), A(Color.white, al));
                }
        }
    }
}
