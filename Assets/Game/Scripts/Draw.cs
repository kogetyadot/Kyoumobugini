using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bujini
{
    /// <summary>2Dの変換。親子関係は * でつなぐ。</summary>
    public struct M2
    {
        public float a, b, c, d, x, y;
        public static M2 T(float x, float y) => new M2 { a = 1, d = 1, x = x, y = y };
        public static M2 TRS(float x, float y, float deg, float sx, float sy)
        {
            float r = deg * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r);
            return new M2 { a = cs * sx, b = sn * sx, c = -sn * sy, d = cs * sy, x = x, y = y };
        }
        public static M2 operator *(M2 m, M2 n) => new M2
        {
            a = m.a * n.a + m.c * n.b, b = m.b * n.a + m.d * n.b, c = m.a * n.c + m.c * n.d, d = m.b * n.c + m.d * n.d,
            x = m.a * n.x + m.c * n.y + m.x, y = m.b * n.x + m.d * n.y + m.y
        };
        public Vector3 P(float px, float py) => new Vector3(a * px + c * py + x, b * px + d * py + y, 0);
    }

    /// <summary>絵と文字を1つのメッシュに積む。描いた順に重なる。</summary>
    public class Batch
    {
        readonly List<Vector3> vs = new List<Vector3>(16384), uv = new List<Vector3>(16384);
        readonly List<Color32> cs = new List<Color32>(16384);
        readonly List<Vector4> c2 = new List<Vector4>(16384);
        readonly List<int> ix = new List<int>(24576);
        readonly Mesh mesh; readonly Atlas at; readonly Glyphs gl;
        public float white;                 // 被弾などの白い点滅
        public Color? sil; public float silGrow; // 指定すると部品を単色で太らせて描く(主人公のフチ)
        public int Quads => vs.Count / 4;

        public Batch(Atlas a, Glyphs g, Material m, string name, int order)
        {
            at = a; gl = g; mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; mesh.MarkDynamic();
            var go = new GameObject(name); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.sortingOrder = order;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public void Begin() { vs.Clear(); uv.Clear(); cs.Clear(); c2.Clear(); ix.Clear(); }
        public void End()
        {
            mesh.Clear(); mesh.SetVertices(vs); mesh.SetUVs(0, uv); mesh.SetColors(cs); mesh.SetUVs(1, c2);
            mesh.SetTriangles(ix, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
        }
        void Quad(in Spr s, in M2 m, Color col, Vector4 mix, float mode)
        {
            int i = vs.Count;
            vs.Add(m.P(s.min.x, s.min.y)); vs.Add(m.P(s.max.x, s.min.y)); vs.Add(m.P(s.max.x, s.max.y)); vs.Add(m.P(s.min.x, s.max.y));
            uv.Add(new Vector3(s.uv0.x, s.uv0.y, mode)); uv.Add(new Vector3(s.uv1.x, s.uv0.y, mode));
            uv.Add(new Vector3(s.uv1.x, s.uv1.y, mode)); uv.Add(new Vector3(s.uv0.x, s.uv1.y, mode));
            Color32 c = col; for (int k = 0; k < 4; k++) { cs.Add(c); c2.Add(mix); }
            ix.Add(i); ix.Add(i + 2); ix.Add(i + 1); ix.Add(i); ix.Add(i + 3); ix.Add(i + 2);
        }
        public void D(string n, in M2 m, Color col)
        {
            var s = at[n];
            if (sil is Color k)
            {
                if (silGrow <= 0) { Quad(s, m, k, new Vector4(k.r, k.g, k.b, 1), 0); return; }
                for (int j = 0; j < 8; j++) { var q = m; float an = j * Mathf.PI / 4; q.x += Mathf.Cos(an) * silGrow; q.y += Mathf.Sin(an) * silGrow; Quad(s, q, k, new Vector4(k.r, k.g, k.b, 1), 0); }
                return;
            }
            Quad(s, m, col, white > 0 ? new Vector4(1, 1, 1, white) : Vector4.zero, 0);
        }
        public void D(string n, in M2 m) => D(n, m, Color.white);
        public void D(string n, float x, float y, float sx, float sy, Color c, float rot = 0) => D(n, M2.TRS(x, y, rot, sx, sy), c);
        public void Rect(float x, float y, float w, float h, Color c, float rot = 0) { if (rot != 0 && h > 2) Round(x, y, w, h, .15f, c, rot); else D("px", M2.TRS(x, y, rot, w * 4, h * 4), c); } // 傾いた大きな帯はフチをなめらかに
        public void Line(Vector2 a, Vector2 b, float w, Color c) { var d = b - a; Rect((a.x + b.x) / 2, (a.y + b.y) / 2, d.magnitude, w, c, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }

        /// <summary>角の大きさを保って伸ばす角丸の板。</summary>
        public void Round(float x, float y, float w, float h, float r, Color c, float rot = 0)
        {
            r = Mathf.Min(r, Mathf.Min(w, h) / 2);
            var s = at["rr"]; float f = .3f, e = r * (.04f / .26f); var m = M2.TRS(x, y, rot, 1, 1); // e: 元絵の余白の分だけ外へ広げる
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
                {
                    float X(int k) => k == 0 ? -w / 2 - e : k == 1 ? -w / 2 + r : k == 2 ? w / 2 - r : w / 2 + e;
                    float Y(int k) => k == 0 ? -h / 2 - e : k == 1 ? -h / 2 + r : k == 2 ? h / 2 - r : h / 2 + e;
                    float T(int k) => k == 0 ? .004f : k == 1 ? f : k == 2 ? 1 - f : .996f;
                    Quad(new Spr
                    {
                        min = new Vector2(X(i), Y(j)), max = new Vector2(X(i + 1), Y(j + 1)),
                        uv0 = new Vector2(Mathf.Lerp(s.uv0.x, s.uv1.x, i == 1 ? .5f : T(i)), Mathf.Lerp(s.uv0.y, s.uv1.y, j == 1 ? .5f : T(j))), // 中央は1点を伸ばす(縮小画像のにじみ防止)
                        uv1 = new Vector2(Mathf.Lerp(s.uv0.x, s.uv1.x, i == 1 ? .5f : T(i + 1)), Mathf.Lerp(s.uv0.y, s.uv1.y, j == 1 ? .5f : T(j + 1)))
                    }, m, c, Vector4.zero, 0);
                }
        }

        public float Width(string t) { float w = 0; foreach (char ch in t) w += gl.Get(ch).adv; return w; }

        /// <summary>align 0:左 .5:中央 1:右。y は文字の中心。</summary>
        public void Text(string t, float x, float y, float size, Color fill, Color stroke, float align = .5f, float rot = 0, float wave = 0, float waveT = 0)
        {
            var m = M2.TRS(x, y, rot, size, size); float cx = -Width(t) * align; int i = 0;
            var mix = new Vector4(stroke.r, stroke.g, stroke.b, stroke.a);
            foreach (char ch in t)
            {
                var g = gl.Get(ch);
                if (ch != ' ' && ch != '　') Quad(g.s, m * M2.T(cx + g.adv / 2, wave == 0 ? 0 : Mathf.Sin(waveT * 7 + i * .6f) * wave), fill, mix, 1);
                cx += g.adv; i++;
            }
        }
    }

    /// <summary>
    /// 文字の絵を必要な分だけ作る。ブラウザでは端末の日本語フォントをcanvasで描くため、フォントを同梱しない。
    /// Rチャンネル=文字、Gチャンネル=フチ。
    /// </summary>
    public class Glyphs
    {
        public struct G { public Spr s; public float adv; }
        const int Size = 3072, Cell = 144; const float Em = 99;
        public readonly Texture2D tex;
        readonly Dictionary<char, G> map = new Dictionary<char, G>();
        readonly byte[] buf = new byte[Cell * Cell * 4 * 9], full = new byte[Size * Size * 2]; public int Count => next;
        int next; bool dirty;
        // タイトルの文字は通常の3倍の大きさで別に作る。私用領域の文字番号 Big+順番 で呼び出す
        public const string Title = "今日も無事に。"; public const char Big = (char)0xE000; const int X3 = 3, Rows = Size / Cell - X3; // 下から Rows 行が通常の文字
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float BujiniGlyph(int code, int cell, float em, byte[] dst);
#else
        Font font;
#endif
        public Glyphs() { tex = new Texture2D(Size, Size, TextureFormat.RG16, true, true) { filterMode = FilterMode.Trilinear, name = "Glyphs" }; dirty = true; Get('?'); }
        public void Warm(string s) { foreach (char c in s) Get(c); Flush(); }
        public void Flush() { if (!dirty) return; tex.SetPixelData(full, 0); tex.Apply(true); dirty = false; }
        public G Get(char c)
        {
            if (map.TryGetValue(c, out var g)) return g;
            int per = Size / Cell, x = next % per * Cell, y = next / per * Cell;
            bool big = c >= Big && c < Big + Title.Length; int cell = big ? Cell * X3 : Cell;
            if (big) { x = (c - Big) * cell; y = Rows * Cell; } else if (y + Cell > Rows * Cell) return map['?']; else next++;
            float adv = Raster(big ? Title[c - Big] : c, cell, big ? Em * X3 : Em);
            for (int j = 0; j < cell; j++) for (int i = 0; i < cell; i++) { int f = ((y + j) * Size + x + i) * 2, q = (j * cell + i) * 4; full[f] = buf[q]; full[f + 1] = buf[q + 1]; }
            float e = (Cell / 2 - 1) / Em;
            g = new G { adv = adv, s = new Spr { uv0 = new Vector2(x + 1, y + 1) / Size, uv1 = new Vector2(x + cell - 1, y + cell - 1) / Size, min = new Vector2(-e, -e), max = new Vector2(e, e) } };
            map[c] = g; dirty = true; return g;
        }
        float Raster(char c, int Cell, float Em)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return BujiniGlyph(c, Cell, Em, buf);
#else
            // エディタ用: OSのフォントで代用し、太らせてフチを作る
            font ??= Font.CreateDynamicFontFromOSFont(new[] { "BIZ UDPGothic", "Yu Gothic UI", "Meiryo" }, 64);
            System.Array.Clear(buf, 0, buf.Length);
            font.RequestCharactersInTexture(c.ToString(), (int)Em, FontStyle.Bold);
            if (!font.GetCharacterInfo(c, out var ci, (int)Em, FontStyle.Bold)) return .5f;
            int w = ci.glyphWidth, h = ci.glyphHeight;
            if (w <= 0 || h <= 0) return Mathf.Max(ci.advance / Em, .25f);
            var src = font.material.mainTexture;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            RenderTexture.active = rt; GL.Clear(false, true, Color.clear);
            Graphics.Blit(src, rt, font.material); RenderTexture.active = rt;
            var rd = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            rd.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0); rd.Apply();
            RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
            var a = new float[Cell * Cell]; int x0 = Cell / 2 - ci.advance / 2 + ci.minX, y0 = Cell / 2 - (int)(Em * .37f) + ci.minY;
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
                {
                    float u = (i + .5f) / w, v = (j + .5f) / h; int X = x0 + i, Y = y0 + j;
                    if (X < 0 || Y < 0 || X >= Cell || Y >= Cell) continue;
                    var q = Vector2.Lerp(Vector2.Lerp(ci.uvBottomLeft, ci.uvBottomRight, u), Vector2.Lerp(ci.uvTopLeft, ci.uvTopRight, u), v);
                    a[Y * Cell + X] = rd.GetPixelBilinear(q.x, q.y).a;
                }
            Object.DestroyImmediate(rd);
            for (int y = 0; y < Cell; y++) for (int x = 0; x < Cell; x++)
                {
                    float f = 0, o = 0;
                    for (int j = -9; j <= 9; j++) for (int i = -9; i <= 9; i++)
                        {
                            int X = x + i, Y = y + j; if (X < 0 || Y < 0 || X >= Cell || Y >= Cell) continue;
                            float v = a[Y * Cell + X]; if (v <= 0) continue;
                            float d = Mathf.Sqrt(i * i + j * j); f = Mathf.Max(f, v * Mathf.Clamp01(2.5f - d)); o = Mathf.Max(o, v * Mathf.Clamp01(9.5f - d));
                        }
                    int k = (y * Cell + x) * 4; buf[k] = (byte)(f * 255); buf[k + 1] = (byte)(o * 255); buf[k + 3] = 255;
                }
            return Mathf.Max(ci.advance / Em, .25f);
#endif
        }
    }
}
