using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>min/max は原点基準の大きさ(ワールド単位)。</summary>
    public struct Spr { public Vector2 uv0, uv1, min, max; }

    /// <summary>全ての絵をコードで描いて1枚の画像にまとめる。1単位 = PPU ピクセル。</summary>
    public class Atlas
    {
        public const int Size = 2048, PPU = 112;
        const float OL = .045f; // 線の太さ
        public static readonly Color Ink = C("2b2440"), White = Color.white, Skin = C("ffd2ae");
        public Texture2D tex; public int Used; // 使った高さ(上限は Size)
        public readonly Dictionary<string, Spr> map = new Dictionary<string, Spr>();
        readonly Color[] px = new Color[Size * Size];
        int cx = 2, cy = 2, rowH, ox, oy, w, h;
        Vector2 mn;

        public static Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
        public Spr this[string n] => map[n];

        void S(string name, float x0, float y0, float x1, float y1, Action draw)
        {
            w = Mathf.CeilToInt((x1 - x0) * PPU); h = Mathf.CeilToInt((y1 - y0) * PPU);
            if (cx + w + 6 > Size) { cx = 2; cy += rowH + 6; rowH = 0; }
            if (cy + h + 2 > Size) throw new Exception("atlas full at " + name);
            ox = cx; oy = cy; mn = new Vector2(x0, y0);
            draw();
            map[name] = new Spr { uv0 = new Vector2(ox, oy) / Size, uv1 = new Vector2(ox + w, oy + h) / Size, min = mn, max = mn + new Vector2(w, h) / PPU };
            cx += w + 6; rowH = Mathf.Max(rowH, h);
        }

        // ---- 距離関数で塗る ----
        void Fill(Func<Vector2, float> sdf, Color col, float grow = 0)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    var p = mn + new Vector2(x + .5f, y + .5f) / PPU;
                    float a = Mathf.Clamp01(.5f - (sdf(p) - grow) * PPU) * col.a;
                    if (a <= 0) continue;
                    int i = (oy + y) * Size + ox + x; var b = px[i];
                    float oa = a + b.a * (1 - a);
                    var c = (col * a + b * (b.a * (1 - a))) / oa; c.a = oa; px[i] = c;
                }
        }
        static Func<Vector2, float> El(float x, float y, float rx, float ry) => p =>
        {
            float qx = (p.x - x) / rx, qy = (p.y - y) / ry, k = Mathf.Sqrt(qx * qx + qy * qy);
            float gx = qx / rx, gy = qy / ry, g = Mathf.Sqrt(gx * gx + gy * gy);
            return k < .0001f ? -Mathf.Min(rx, ry) : k * (k - 1) / Mathf.Max(g, .0001f);
        };
        static Func<Vector2, float> Bx(float x, float y, float hw, float hh, float r) => p =>
        {
            float dx = Mathf.Abs(p.x - x) - hw + r, dy = Mathf.Abs(p.y - y) - hh + r;
            float mx = Mathf.Max(dx, 0), my = Mathf.Max(dy, 0);
            return Mathf.Min(Mathf.Max(dx, dy), 0) + Mathf.Sqrt(mx * mx + my * my) - r;
        };
        static Func<Vector2, float> Ln(float x0, float y0, float x1, float y1, float r) => p =>
        {
            float bx = x1 - x0, by = y1 - y0, ax = p.x - x0, ay = p.y - y0;
            float t = Mathf.Clamp01((ax * bx + ay * by) / Mathf.Max(bx * bx + by * by, 1e-6f));
            ax -= bx * t; ay -= by * t; return Mathf.Sqrt(ax * ax + ay * ay) - r;
        };
        static Func<Vector2, float> Poly(params float[] v) => p =>
        {
            int n = v.Length / 2; float d = 1e9f; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ax = v[i * 2], ay = v[i * 2 + 1], bx = v[j * 2], by = v[j * 2 + 1];
                float ex = bx - ax, ey = by - ay, qx = p.x - ax, qy = p.y - ay;
                float t = Mathf.Clamp01((qx * ex + qy * ey) / (ex * ex + ey * ey));
                float dx = qx - ex * t, dy = qy - ey * t; d = Mathf.Min(d, dx * dx + dy * dy);
                if ((ay > p.y) != (by > p.y) && p.x < ex * (p.y - ay) / ey + ax) inside = !inside;
            }
            d = Mathf.Sqrt(d); return inside ? -d : d;
        };
        static Func<Vector2, float> U(params Func<Vector2, float>[] f) => p => { float m = 1e9f; foreach (var g in f) m = Mathf.Min(m, g(p)); return m; };
        static Func<Vector2, float> I(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), b(p));
        static Func<Vector2, float> Sub(Func<Vector2, float> a, Func<Vector2, float> b) => p => Mathf.Max(a(p), -b(p));
        static Func<Vector2, float> Arc(float x, float y, float r, float th, bool up) => p =>
        {
            float qx = p.x - x, qy = p.y - y; float d = Mathf.Abs(Mathf.Sqrt(qx * qx + qy * qy) - r) - th;
            return Mathf.Max(d, up ? -qy : qy);
        };
        void Out(Func<Vector2, float> s, Color c, float line = OL) { Fill(s, Ink, line); Fill(s, c); }

        static readonly Color Yellowish = C("ffd84a");
        static readonly Color Shade = new Color(.2f, .12f, .35f, .16f);

        public void Build()
        {
            Shapes(); People(); Things(); Used = cy + rowH;
            for (int i = 0; i < px.Length; i++) { var c = px[i]; c.r *= c.a; c.g *= c.a; c.b *= c.a; px[i] = c; } // 乗算済みアルファ
            tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "Atlas" };
            tex.SetPixels(px); tex.Apply(true, false);
        }

        void Shapes()
        {
            S("px", -.125f, -.125f, .125f, .125f, () => Fill(p => -1, White));
            S("dot", -.5f, -.5f, .5f, .5f, () => Fill(El(0, 0, .48f, .48f), White));
            S("soft", -.5f, -.5f, .5f, .5f, () =>
            {
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    { float a = Mathf.Clamp01(1 - new Vector2(x - w / 2f, y - h / 2f).magnitude / (w / 2f)); px[(oy + y) * Size + ox + x] = new Color(1, 1, 1, a * a * (3 - 2 * a)); }
            });
            S("ring", -1f, -1f, 1f, 1f, () => Fill(Sub(El(0, 0, .97f, .97f), El(0, 0, .85f, .85f)), White));
            S("rr", -.5f, -.5f, .5f, .5f, () => Fill(Bx(0, 0, .46f, .46f, .26f), White)); // 周囲の余白で、傾けてもフチがなめらかになる
            S("star", -.5f, -.5f, .5f, .5f, () => { var v = new float[20]; for (int i = 0; i < 10; i++) { float r = i % 2 == 0 ? .42f : .2f, a = Mathf.PI / 2 + i * Mathf.PI / 5; v[i * 2] = Mathf.Cos(a) * r; v[i * 2 + 1] = Mathf.Sin(a) * r; } Out(Poly(v), C("ffd84a")); });
            S("burst", -1f, -1f, 1f, 1f, () => { var v = new float[48]; for (int i = 0; i < 24; i++) { float r = i % 2 == 0 ? .95f - .13f * (i / 2 % 3) : .5f, a = i * Mathf.PI / 12; v[i * 2] = Mathf.Cos(a) * r; v[i * 2 + 1] = Mathf.Sin(a) * r; } Fill(Poly(v), White); });
            S("puff", -.5f, -.5f, .5f, .5f, () => Fill(U(El(-.16f, -.08f, .26f, .24f), El(.17f, -.1f, .24f, .22f), El(0, .14f, .27f, .25f)), White));
            S("sweat", -.14f, -.2f, .14f, .2f, () => Out(U(El(0, -.05f, .075f, .075f), Poly(-.07f, -.03f, .07f, -.03f, 0, .13f)), C("7fd8ff"), .03f));
            S("chev", -.3f, -.4f, .3f, .4f, () => Fill(Poly(-.22f, .36f, .02f, .36f, .26f, 0, .02f, -.36f, -.22f, -.36f, .02f, 0), White));
            S("slash", -1.5f, -.12f, 1.5f, .12f, () => Fill(Poly(-1.48f, 0, 0, .1f, 1.48f, 0, 0, -.1f), White));
            S("tail", -.2f, -.2f, .2f, .12f, () => Fill(Poly(-.14f, .1f, .14f, .1f, .03f, -.17f), White));
            S("pause", -.3f, -.3f, .3f, .3f, () => { Fill(Bx(-.1f, 0, .06f, .2f, .03f), White); Fill(Bx(.1f, 0, .06f, .2f, .03f), White); });
            var spk = Poly(-.34f, -.12f, -.18f, -.12f, .02f, -.3f, .02f, .3f, -.18f, .12f, -.34f, .12f);
            S("spkOn", -.5f, -.5f, .5f, .5f, () => { Fill(spk, White); foreach (float r in new[] { .18f, .32f }) Fill(I(Sub(El(.02f, 0, r + .03f, r + .03f), El(.02f, 0, r - .03f, r - .03f)), p => .8f * Mathf.Abs(p.y) - (p.x - .05f)), White); });
            S("spkOff", -.5f, -.5f, .5f, .5f, () => { Fill(spk, White); Fill(U(Ln(.14f, -.1f, .34f, .1f, .035f), Ln(.14f, .1f, .34f, -.1f, .035f)), White); });
        }

        // 白い所は、描くときに服や髪の色で染まる
        void People()
        {
            S("leg", -.16f, -.43f, .2f, .12f, () => { Fill(U(Ln(0, 0, 0, -.28f, .065f), El(.04f, -.32f, .1f, .065f)), Ink, .032f); Fill(Ln(0, 0, 0, -.25f, .062f), White); Fill(El(.04f, -.32f, .1f, .062f), C("4a3f63")); });
            S("arm", -.14f, -.43f, .14f, .13f, () => { Fill(U(Ln(0, 0, 0, -.28f, .07f), El(0, -.3f, .08f, .08f)), Ink, .032f); Fill(Ln(0, 0, 0, -.22f, .068f), White); Fill(El(0, -.3f, .075f, .075f), Skin); });
            var torso = Poly(-.2f, .5f, .2f, .5f, .27f, .0f, -.27f, .0f);
            S("body", -.4f, -.12f, .4f, .64f, () => { Fill(torso, Ink, .09f); Fill(torso, White, .045f); Fill(I(p => torso(p) - .045f, p => p.y - .1f), Shade); });
            var belly = El(0, .4f, .6f, .48f);
            S("bodyBig", -.72f, -.15f, .72f, .95f, () => { Out(belly, White); Fill(I(belly, p => p.y - .2f), Shade); Fill(Ln(0, -.05f, 0, .8f, .012f), new Color(.17f, .14f, .25f, .5f)); foreach (var y in new[] { .2f, .4f, .6f }) Fill(El(0, y, .035f, .035f), Ink); });
            S("tie", -.14f, -.42f, .14f, .1f, () => Out(U(Poly(-.05f, .03f, .05f, .03f, .03f, -.06f, -.03f, -.06f), Poly(-.03f, -.06f, .03f, -.06f, .07f, -.28f, 0, -.35f, -.07f, -.28f)), C("ff4d5e"), .02f));
            S("lapel", -.2f, -.3f, .2f, .06f, () => { Fill(Poly(-.14f, .04f, .14f, .04f, 0, -.22f), White); Fill(Poly(-.03f, .02f, .03f, .02f, .035f, -.15f, 0, -.2f, -.035f, -.15f), C("5b7fd9")); });
            var skull = U(El(0, 0, .43f, .4f), El(-.42f, -.04f, .09f, .1f), El(.42f, -.04f, .09f, .1f));
            S("head", -.58f, -.5f, .58f, .5f, () => { Out(skull, Skin); Fill(Sub(El(0, 0, .43f, .4f), El(0, .06f, .45f, .4f)), C("f2b591")); });

            var top = El(0, .03f, .47f, .43f);
            Func<Vector2, float> cap = I(top, p => .1f - p.y);
            S("hairShort", -.58f, -.1f, .58f, .58f, () => Out(U(cap, Poly(-.45f, .12f, -.2f, .12f, -.32f, 0), Poly(.45f, .12f, .25f, .12f, .4f, .01f)), White));
            S("hairSpiky", -.62f, -.02f, .62f, .74f, () => Out(U(cap, Poly(-.46f, .1f, -.5f, .42f, -.2f, .34f), Poly(-.28f, .3f, -.18f, .64f, .06f, .36f), Poly(-.02f, .36f, .22f, .62f, .3f, .28f), Poly(.2f, .3f, .52f, .4f, .46f, .1f)), White));
            S("hairPart", -.58f, -.12f, .58f, .58f, () => Out(U(I(top, Poly(-.6f, .05f, -.1f, .28f, .6f, .02f, .6f, .6f, -.6f, .6f)), Ln(-.43f, 0, -.44f, .12f, .04f)), White));
            S("hairBob", -.64f, -.46f, .64f, .6f, () => Out(Sub(U(El(0, .05f, .52f, .46f), Bx(0, -.14f, .5f, .24f, .12f)), U(El(0, -.16f, .33f, .27f), Bx(0, -.4f, .33f, .22f, .02f))), White));
            S("hairBald", -.58f, -.16f, .58f, .28f, () => Out(U(Ln(-.43f, -.04f, -.42f, .12f, .055f), Ln(.43f, -.04f, .42f, .12f, .055f)), White));
            S("shine", -.2f, -.1f, .2f, .1f, () => Fill(Ln(-.1f, -.02f, .08f, .03f, .035f), White));
            S("back", -.58f, -.44f, .58f, .56f, () => Out(U(top, Bx(0, -.12f, .42f, .2f, .14f)), White));
            S("bun", -.24f, -.24f, .24f, .24f, () => Out(El(0, 0, .17f, .17f), White));
            S("helmet", -.6f, 0f, .6f, .6f, () => { Out(I(El(0, .02f, .5f, .48f), p => .1f - p.y), White); foreach (var x in new[] { -.2f, 0, .2f }) Fill(Ln(x, .22f, x * .7f, .4f, .025f), Ink); });

            var eye = Ink; var two = new[] { -1, 1 }; var dim = new Color(.17f, .14f, .25f, .4f);
            Action<float> blush = y => { foreach (var s in two) Fill(El(s * .26f, y, .07f, .045f), new Color(1, .55f, .5f, .7f)); };
            S("fCalm", -.36f, -.28f, .36f, .24f, () => { blush(-.1f); foreach (var s in two) Fill(El(s * .14f, 0, .04f, .055f), eye); Fill(Ln(-.05f, -.14f, .05f, -.14f, .015f), eye); });
            S("fPhone", -.36f, -.28f, .36f, .24f, () => { foreach (var s in two) { Fill(Ln(s * .19f, -.02f, s * .09f, -.02f, .02f), eye); Fill(Ln(s * .2f, .05f, s * .08f, .05f, .01f), dim); } Fill(El(0, -.14f, .03f, .025f), eye); });
            S("fDash", -.36f, -.3f, .36f, .26f, () => { foreach (var s in two) { Fill(El(s * .14f, -.01f, .085f, .085f), White); Fill(El(s * .12f, -.02f, .04f, .04f), eye); Fill(Ln(s * .26f, .15f, s * .06f, .07f, .028f), eye); } Out(Bx(0, -.18f, .12f, .05f, .03f), White, .025f); foreach (var s in two) Fill(Ln(s * .04f, -.22f, s * .04f, -.14f, .008f), eye); });
            S("fPanic", -.4f, -.36f, .4f, .3f, () => { foreach (var s in two) { Out(El(s * .16f, .04f, .11f, .125f), White, .025f); Fill(El(s * .15f, .03f, .03f, .035f), eye); } Fill(El(0, -.19f, .1f, .12f), eye); Fill(El(0, -.23f, .06f, .05f), C("ff6b7a")); });
            S("fDizzy", -.36f, -.3f, .36f, .24f, () => { foreach (var s in two) { Fill(Ln(s * .15f - .07f, -.05f, s * .15f + .07f, .08f, .022f), eye); Fill(Ln(s * .15f - .07f, .08f, s * .15f + .07f, -.05f, .022f), eye); } Fill(El(0, -.17f, .07f, .05f), eye); Fill(El(0, -.185f, .045f, .028f), C("ff6b7a")); });
            S("fSmug", -.36f, -.28f, .36f, .24f, () => { blush(-.1f); foreach (var s in two) Fill(Arc(s * .15f, -.03f, .07f, .02f, true), eye); Fill(Arc(0, -.1f, .08f, .018f, false), eye); });
            S("fLead", -.36f, -.28f, .36f, .26f, () => { foreach (var s in two) { Fill(El(s * .14f, 0, .05f, .065f), eye); Fill(El(s * .14f + .015f, .025f, .016f, .02f), White); Fill(Ln(s * .22f, .1f, s * .1f, .14f, .018f), eye); } Fill(Ln(-.04f, -.15f, .05f, -.14f, .016f), eye); });
            S("stache", -.2f, -.08f, .2f, .08f, () => Fill(U(El(-.07f, 0, .09f, .04f), El(.07f, 0, .09f, .04f)), Ink));
        }

        void Things()
        {
            S("phone", -.13f, -.17f, .13f, .17f, () => { Out(Bx(0, 0, .07f, .11f, .02f), C("3d3658"), .025f); Fill(Bx(0, .01f, .052f, .08f, .01f), C("8ff0ff")); });
            var slice = U(Bx(0, -.03f, .11f, .1f, .03f), El(-.05f, .07f, .09f, .06f), El(.05f, .07f, .09f, .06f));
            S("toast", -.2f, -.18f, .2f, .2f, () => { Out(slice, C("d98c45"), .03f); Fill(slice, C("ffe0a3"), -.028f); Fill(Bx(0, .02f, .035f, .03f, .01f), C("ffd23e")); });
            S("bag", -.3f, -.26f, .3f, .24f, () => { Fill(Sub(Bx(0, .1f, .1f, .08f, .03f), Bx(0, .1f, .05f, .035f, .02f)), Ink); Out(Bx(0, -.05f, .2f, .13f, .03f), C("9a5a3c")); Fill(Bx(0, -.03f, .03f, .03f, .01f), C("ffd84a")); });
            S("pack", -.36f, -.34f, .36f, .34f, () => { Out(Bx(0, 0, .26f, .26f, .1f), White); Fill(Bx(0, -.09f, .17f, .1f, .04f), new Color(.17f, .14f, .25f, .25f)); });

            Color tan = C("f0a04b"), cream = C("fff0d6");
            S("dog", -.66f, 0f, .66f, .88f, () =>
            {
                Out(Sub(El(-.45f, .5f, .14f, .14f), El(-.43f, .5f, .05f, .05f)), tan);
                var b = El(-.08f, .3f, .38f, .2f); Out(b, tan); Fill(I(b, p => p.y - .22f), cream);
                Out(U(Poly(.1f, .62f, .14f, .8f, .27f, .68f), Poly(.36f, .7f, .5f, .8f, .5f, .6f)), tan);
                Out(El(.3f, .5f, .25f, .22f), tan); Fill(El(.39f, .42f, .15f, .11f), cream);
                Fill(El(.24f, .55f, .03f, .04f), Ink); Fill(El(.43f, .56f, .03f, .04f), Ink); Fill(El(.46f, .46f, .045f, .032f), Ink);
                Fill(El(.43f, .34f, .05f, .07f), C("ff6b7a")); Fill(Ln(.08f, .34f, .2f, .28f, .03f), C("ff4d5e"));
            });
            S("paw", -.12f, -.26f, .12f, .1f, () => Out(Ln(0, 0, 0, -.16f, .05f), cream, .032f));

            S("bike", -.9f, -.36f, .9f, .75f, () =>
            {
                foreach (var x in new[] { -.5f, .5f }) { Fill(Sub(El(x, 0, .29f, .29f), El(x, 0, .19f, .19f)), Ink); Fill(Sub(El(x, 0, .26f, .26f), El(x, 0, .225f, .225f)), C("8d86a8")); }
                var fr = U(Ln(-.5f, 0, -.2f, .38f, .03f), Ln(-.2f, .38f, .35f, .4f, .03f), Ln(-.5f, 0, -.02f, 0, .03f), Ln(-.02f, 0, -.2f, .42f, .03f), Ln(-.02f, 0, .35f, .4f, .03f), Ln(.5f, 0, .33f, .56f, .03f));
                Out(fr, White, .03f); Out(Bx(-.22f, .48f, .12f, .035f, .03f), C("4a3f63"), .03f); Fill(Ln(.33f, .57f, .22f, .62f, .04f), Ink);
                Out(Poly(.4f, .6f, .78f, .6f, .72f, .32f, .46f, .32f), C("e8d6b0")); Fill(U(Ln(.42f, .5f, .75f, .5f, .012f), Ln(.45f, .41f, .73f, .41f, .012f)), C("a98f60"));
            });

            S("cone", -.34f, -.14f, .34f, .72f, () => { Out(Bx(0, 0, .25f, .06f, .03f), C("e8552d")); var c = Poly(-.17f, .05f, .17f, .05f, .05f, .6f, -.05f, .6f); Out(c, C("ff7a3d")); Fill(I(c, Bx(0, .28f, .3f, .075f, 0)), White); });
            S("bin", -.46f, -.1f, .46f, .97f, () => { Out(Poly(-.25f, 0, .25f, 0, .3f, .68f, -.3f, .68f), C("4fb3a5")); foreach (var x in new[] { -.13f, 0, .13f }) Fill(Ln(x, .1f, x * 1.1f, .58f, .018f), C("2f7f78")); Out(U(Bx(0, .74f, .35f, .06f, .04f), Bx(0, .83f, .09f, .04f, .03f)), C("6fd1c1")); });
            Action wheels = () => { foreach (var x in new[] { -.5f, .5f }) { Out(El(x, -.02f, .16f, .16f), C("8a6a4a")); Fill(El(x, -.02f, .05f, .05f), Ink); } };
            S("cart", -.92f, -.25f, .92f, 1.05f, () =>
            {
                wheels();
                for (int r = 1; r >= 0; r--) for (int i = 0; i < 6 - r; i++) { float x = -.6f + r * .12f + i * .24f, y = .64f + r * .19f; Out(El(x, y, .13f, .13f), C("ff9a2e"), .035f); Fill(El(x - .04f, y + .045f, .03f, .025f), C("ffd08a")); }
                Out(Bx(0, .34f, .74f, .24f, .04f), C("c98a4b")); Fill(U(Ln(-.7f, .42f, .7f, .42f, .012f), Ln(-.7f, .26f, .7f, .26f, .012f)), C("8a5a30"));
                Out(Bx(0, .34f, .3f, .13f, .03f), C("fff3dc"), .03f); Fill(El(0, .33f, .075f, .075f), C("ff9a2e")); Fill(El(.02f, .41f, .04f, .02f), C("4fae5a"));
            });
            S("crate", -.92f, -.25f, .92f, .68f, () => { wheels(); Out(Bx(0, .34f, .74f, .24f, .04f), C("c98a4b")); Fill(Bx(0, .42f, .64f, .11f, .03f), C("6b4426")); });
            S("orange", -.22f, -.22f, .22f, .22f, () => { Out(El(0, 0, .15f, .15f), C("ff9a2e"), .035f); Fill(El(-.05f, .055f, .035f, .028f), C("ffd08a")); Fill(El(.02f, .13f, .05f, .022f), C("4fae5a")); });
            S("strap", -.22f, -.95f, .22f, .06f, () => { Out(Ln(0, 0, 0, -.5f, .035f), C("f3ead2"), .025f); Out(Sub(El(0, -.7f, .17f, .17f), El(0, -.7f, .1f, .1f)), White, .025f); });
            S("case", -.4f, -.12f, .4f, 1.12f, () => { Fill(Sub(Bx(0, .86f, .17f, .2f, .05f), Bx(0, .84f, .1f, .14f, .03f)), Ink); foreach (var x in new[] { -.19f, .19f }) Fill(El(x, -.02f, .07f, .07f), Ink); Out(Bx(0, .37f, .28f, .35f, .08f), C("8b7fd0")); foreach (var x in new[] { -.13f, 0, .13f }) Fill(Ln(x, .12f, x, .62f, .018f), C("6a5eb0")); Fill(Bx(.1f, .5f, .07f, .05f, .02f), Yellowish); });
            S("can", -.2f, -.24f, .2f, .24f, () => { Out(Bx(0, 0, .12f, .16f, .04f), C("e0566b"), .035f); Fill(Bx(0, 0, .12f, .05f, .01f), White); Fill(Bx(0, .13f, .09f, .018f, .01f), C("dfe4f0")); });
            // 職場
            S("ochair", -.5f, -.12f, .5f, 1.12f, () => { Out(U(Ln(-.3f, .0f, .3f, .0f, .035f), Ln(0, 0, 0, .3f, .045f)), C("7d86a6")); foreach (var x in new[] { -.32f, 0, .32f }) Fill(El(x, -.03f, .065f, .065f), Ink); Out(Bx(0, .78f, .3f, .28f, .12f), C("4f7fd0")); Fill(Bx(0, .8f, .2f, .17f, .08f), C("7aa5e8")); Out(Bx(0, .38f, .36f, .1f, .08f), C("4f7fd0")); });
            S("paper", -.42f, -.34f, .42f, .34f, () => { for (int i = 0; i < 3; i++) Out(Bx(-.04f + i * .04f, -.1f + i * .08f, .28f, .14f, .02f), i == 2 ? White : C("dfe4f0"), .03f); foreach (var y in new[] { .12f, .06f, 0f }) Fill(Ln(-.16f, y, .16f, y, .012f), C("8d86a8")); Fill(El(.22f, .13f, .05f, .05f), C("ff4d5e")); });
            S("sheet", -.2f, -.24f, .2f, .24f, () => { Out(Bx(0, 0, .13f, .17f, .015f), White, .03f); foreach (var y in new[] { .08f, .02f, -.04f }) Fill(Ln(-.07f, y, .07f, y, .01f), C("8d86a8")); });
            // 食堂
            Action<float> bowl = y => { Out(U(I(El(0, y + .06f, .27f, .28f), p => p.y - y - .06f), Bx(0, y - .2f, .1f, .04f, .02f)), C("e0566b")); Out(El(0, y + .07f, .28f, .1f), C("eda64e"), .03f); Fill(El(.09f, y + .08f, .07f, .035f), White); Fill(El(-.1f, y + .07f, .06f, .03f), C("62bd8c")); };
            S("bowl", -.36f, -.32f, .36f, .26f, () => bowl(0));
            S("tray", -.52f, -.16f, .52f, .62f, () => { Out(Bx(0, -.02f, .42f, .05f, .03f), C("a8743f")); bowl(.3f); });
            S("naruto", -.16f, -.16f, .16f, .16f, () => { Fill(El(0, 0, .14f, .14f), C("e88aa0")); Fill(El(0, 0, .115f, .115f), White); Fill(Sub(El(.01f, 0, .07f, .07f), El(.025f, .01f, .04f, .04f)), C("ff6b8a")); });
            S("pudding", -.5f, -.26f, .5f, .56f, () => { Out(El(0, -.1f, .42f, .11f), White); Out(Poly(-.3f, -.08f, .3f, -.08f, .2f, .32f, -.2f, .32f), C("ffd45e")); Fill(U(El(0, .31f, .21f, .07f), Poly(-.22f, .3f, .22f, .3f, .235f, .2f, .1f, .24f, .02f, .16f, -.1f, .24f, -.235f, .2f)), C("8a4a22")); Out(El(0, .42f, .06f, .06f), C("ff4d5e"), .03f); });
            S("chef", -.58f, -.3f, .58f, 1.2f, () => { Out(Bx(0, -.12f, .34f, .14f, .08f), White); Out(El(0, .28f, .4f, .37f), Skin); Out(U(Bx(0, .66f, .3f, .14f, .03f), El(-.2f, .86f, .2f, .18f), El(.2f, .86f, .2f, .18f), El(0, .94f, .22f, .18f)), White); Fill(Bx(0, .56f, .3f, .03f, .01f), C("cfd6e4")); foreach (var s in new[] { -1, 1 }) { Fill(El(s * .13f, .28f, .035f, .05f), Ink); Fill(El(s * .24f, .18f, .06f, .04f), new Color(1, .55f, .5f, .7f)); } Fill(Ln(-.06f, .13f, .06f, .13f, .018f), Ink); });
            // スーパー
            S("trolley", -.62f, -.12f, .62f, .95f, () => { foreach (var x in new[] { -.28f, .3f }) Fill(El(x, -.02f, .08f, .08f), Ink); Out(U(Ln(-.5f, .82f, -.32f, .74f, .04f), Ln(-.32f, .74f, -.22f, .12f, .035f), Ln(-.22f, .12f, .36f, .12f, .035f)), C("8f97b5")); for (int i = 0; i < 4; i++) Out(Bx(-.16f + i * .18f, .74f + i % 2 * .05f, .08f, .12f, .03f), new[] { C("e0566b"), C("f2b94b"), C("62bd8c"), C("8b7fd0") }[i], .03f); var k = Poly(-.36f, .7f, .52f, .7f, .42f, .28f, -.27f, .28f); Out(k, C("dfe6f2")); Fill(I(k, p => Mathf.Min(Mathf.Abs(Mathf.Repeat(p.x, .13f) - .065f), Mathf.Abs(Mathf.Repeat(p.y, .12f) - .06f)) - .012f), C("8f97b5")); });
            S("tower", -.66f, -.14f, .66f, 1.4f, () => { for (int r = 0; r < 4; r++) for (int i = 0; i < 4 - r; i++) { float x = (i - (3 - r) / 2f) * .29f, y = .13f + r * .3f; Out(Bx(x, y, .125f, .145f, .03f), (i + r) % 2 == 0 ? C("e0566b") : C("46a6a8"), .032f); Fill(Bx(x, y, .125f, .05f, .01f), White); } });
            // 帰宅
            S("umb", -.8f, -.1f, .8f, 1.05f, () => { Fill(U(Ln(0, 0, 0, .6f, .04f), Ln(0, 0, .08f, -.03f, .04f)), Ink); var d = I(El(0, .4f, .7f, .56f), p => .42f - p.y + .05f * Mathf.Abs(Mathf.Sin(p.x * 6.7f))); Out(d, White); foreach (var x in new[] { -.23f, .23f }) Fill(I(d, Ln(x, .42f, x * .35f, .94f, .014f)), Ink); Fill(Ln(0, .93f, 0, 1f, .025f), Ink); });
            S("sign", -.6f, -.66f, .6f, .6f, () => { Out(U(Ln(-.36f, -.5f, -.3f, -.2f, .04f), Ln(.36f, -.5f, .3f, -.2f, .04f)), C("8a6a4a")); Out(Bx(0, .06f, .46f, .42f, .06f), C("e0566b")); Fill(Bx(0, .06f, .39f, .35f, .04f), C("fff6e2")); Fill(Bx(0, .33f, .3f, .035f, .01f), C("f2b94b")); Fill(Bx(0, -.2f, .3f, .035f, .01f), C("f2b94b")); });
            S("headtie", -.6f, -.5f, .7f, .3f, () => { Out(I(El(0, 0, .48f, .44f), Bx(0, .16f, .6f, .06f, .01f)), C("4f7fd0"), .03f); Out(U(Poly(.4f, .18f, .62f, -.02f, .56f, -.3f, .4f, -.1f), El(.42f, .14f, .08f, .07f)), C("4f7fd0"), .03f); });
            // 自宅
            S("vac", -.5f, -.16f, .5f, 1.0f, () => { Out(Bx(0, .09f, .38f, .13f, .11f), C("f3f5fa")); Fill(Bx(0, .03f, .38f, .05f, .03f), C("5a6b8f")); Fill(El(.22f, .13f, .035f, .035f), C("62e08c")); var g = C("8e8a99"); Out(U(El(-.02f, .4f, .25f, .2f), Ln(-.24f, .34f, -.36f, .62f, .05f)), g); Out(U(El(.12f, .68f, .21f, .18f), Poly(-.06f, .74f, -.04f, .94f, .1f, .84f), Poly(.15f, .84f, .29f, .94f, .31f, .74f)), g); Fill(Ln(.02f, .69f, .09f, .69f, .016f), Ink); Fill(Ln(.17f, .69f, .24f, .69f, .016f), Ink); Fill(El(.13f, .62f, .025f, .018f), C("ff8fa0")); });
            S("cat", -.7f, 0f, .66f, .92f, () => { var o = C("f2a54b"); Out(U(Ln(-.4f, .42f, -.56f, .7f, .05f), El(-.06f, .34f, .37f, .18f)), o); Fill(El(-.04f, .25f, .24f, .08f), White); foreach (var x in new[] { -.22f, -.06f, .1f }) Fill(Ln(x, .5f, x + .02f, .4f, .022f), C("c9742b")); Out(U(El(.34f, .55f, .24f, .21f), Poly(.12f, .62f, .16f, .86f, .32f, .74f), Poly(.36f, .74f, .52f, .86f, .56f, .62f)), o); Fill(El(.4f, .48f, .13f, .09f), White); foreach (var x in new[] { .28f, .46f }) Fill(El(x, .58f, .03f, .045f), Ink); Fill(El(.39f, .51f, .025f, .02f), C("ff6b7a")); foreach (var y in new[] { .5f, .45f }) Fill(Ln(.52f, y, .62f, y + (y - .47f), .009f), Ink); });
            S("tree", -1.1f, -1f, 1.1f, 1f, () => { Fill(U(El(0, .35f, .55f, .5f), El(-.4f, -.1f, .5f, .48f), El(.4f, -.1f, .5f, .48f), El(0, -.35f, .5f, .45f)), C("3f9a76")); Fill(U(El(-.05f, .42f, .4f, .34f), El(-.42f, .02f, .34f, .3f), El(.35f, .02f, .34f, .3f)), C("62bd8c")); Fill(U(El(-.15f, .52f, .16f, .12f), El(-.5f, .1f, .12f, .09f)), C("9be0a8")); });
        }
    }
}
