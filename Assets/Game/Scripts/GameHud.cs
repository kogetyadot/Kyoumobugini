using UnityEngine;

namespace Bujini
{
    /// <summary>画面に重ねる表示。タイトル、プレイ中、結果、一日のまとめ。</summary>
    public partial class Game
    {
        // ==== HUD(画面中央を原点とする座標) ====
        M2 hud; float k = 1;
        float X(float x) => hud.x + x * k; float Y(float y) => hud.y + y * k;
        void T(Batch b, string t, float x, float y, float s, Color c, float al = .5f, float rot = 0, Color? o = null, float wave = 0) => b.Text(t, X(x), Y(y), s * k, c, o ?? Ink, al, rot, wave, view.clock);

        void DrawPlay(Batch b)
        {
            float L = -half.x + .6f + SafeX(2), R = half.x - .6f - SafeX(3), top = half.y - SafeTop(), pop = 1 + hudPop * .16f;
            if (mode == Mode.Play && sim.Left < 5) b.Text(Mathf.CeilToInt(sim.Left) + "", 0, 0, 6f, new Color(1, 1, 1, .35f), A(Ink, .15f));
            // 得点
            T(b, "スコア", L, top - .62f, .5f, Paper, 0); T(b, Mathf.RoundToInt(shownScore).ToString("N0"), L, top - 1.45f, 1.15f * (1 + hudPop * .05f), Color.white, 0);
            // コンボ
            if (sim.combo > 0)
            {
                float cy = top - 2.65f, f = Mathf.Clamp01(sim.comboT / Sim.ComboTime); var col = sim.Mult >= 8 ? Cyan : sim.Mult >= 4 ? C("ff9a3d") : Yellow; float w = 3.4f;
                T(b, "×" + sim.Mult, L, cy, 1.05f * pop, col, 0, 0); T(b, sim.combo + "コンボ", L + b.Width("×" + sim.Mult) * 1.05f + .3f, cy + .1f, .5f, Color.white, 0);
                b.Round(X(L + w / 2), Y(cy - .72f), (w + .12f) * k, .32f * k, .16f, Ink); if (f > .03f) b.Round(X(L + w * f / 2), Y(cy - .72f), w * f * k, .2f * k, .1f, f < .3f ? Red : col);
            }
            // 残り時間
            float tx = Wide ? R - 1.15f : 1.0f + half.x * .12f, ty = Wide ? top - 2.5f : top - 1.2f; int left = Mathf.CeilToInt(sim.Left); bool hot = sim.finale;
            b.D("dot", X(tx), Y(ty), 2.15f * k, 2.15f * k, Ink); b.D("dot", X(tx), Y(ty), 1.95f * k, 1.95f * k, Paper);
            float frac = sim.Left / Sim.Duration; for (int i = 0; i < 30; i++) if (i < frac * 30) { float an = Mathf.PI / 2 + i / 30f * Mathf.PI * 2; b.D("dot", X(tx + Mathf.Cos(an) * .82f), Y(ty + Mathf.Sin(an) * .82f), .17f * k, .17f * k, hot ? Red : C("46a6a8")); }
            T(b, left + "", tx, ty, .95f * (left <= 5 ? pop : 1), hot ? Red : Ink, .5f, 0, Clear);

            if (banner > 0 && mode == Mode.Play)
            {
                float life = banner, inn = Mathf.Clamp01((1.9f - life) * 9), al = Mathf.Clamp01(life * 5), by = Mathf.Max(FieldY() + (Wide ? 6.15f : -7.0f) / zoom, -half.y + .9f), s1 = .82f, s2 = .5f;
                float fit = Mathf.Min(1, (half.x * 2 - .9f) / (b.Width(bannerText) * s1 + b.Width(bannerSub) * s2 + 1.15f)); s1 *= fit; s2 *= fit; float w1 = b.Width(bannerText) * s1, w2 = b.Width(bannerSub) * s2, w = w1 + w2 + 1.15f, l = -w / 2 + .4f, g = Mathf.Lerp(1.25f, 1, inn);
                b.Round(X(0), Y(by), (w + .2f) * k * g, 1.25f * k * g * al, .6f, A(bannerCol, al)); b.Round(X(0), Y(by), w * k * g, 1.05f * k * g * al, .5f, A(Ink, al));
                T(b, bannerText, l, by, s1, A(bannerCol, al), 0, 0, A(Ink, al)); T(b, bannerSub, l + w1 + .35f, by - .04f, s2, A(Color.white, al), 0, 0, A(Ink, al));
            }
            if (mode == Mode.Ready)
            {
                float t = modeT, s = t < .15f ? t / .15f : 1; b.Rect(X(0), Y(0 + FieldY()), half.x * 2.3f * k, 4.1f * k * s, A(Ink, .86f), -3);
                T(b, Info.name, 0, FieldY() + .95f, 1.5f * s, Yellow, .5f, -3); T(b, Info.hint, 0, FieldY() - .3f, Mathf.Min(.82f, (half.x * 2 - 1) / b.Width(Info.hint)) * s, Color.white, .5f, -3);
                T(b, Touch ? "画面をドラッグして移動" : "矢印キー・WASD・ドラッグで移動", 0, FieldY() - 1.25f, .52f * s, Cyan, .5f, -3);
            }
            if (mode == Mode.Finish) { float t = Mathf.Clamp01(modeT * 6); b.Rect(X(0), Y(FieldY()), half.x * 2.3f * k, 3.9f * k * t, A(Ink, .86f), -3); T(b, Info.doneBig, 0, FieldY() + .35f, 1.9f * Mathf.Lerp(1.8f, 1, t), Yellow, .5f, -3); T(b, Info.doneSub, 0, FieldY() - 1.25f, .55f, Color.white, .5f, -3); }
            if (held && mode == Mode.Play)
            {   // スティック
                var o = ToHud(origin); var n = ToHud(now); float r = StickR() / Screen.height * half.y * 2; b.D("ring", X(o.x), Y(o.y), r * k, r * k, new Color(1, 1, 1, .45f)); b.D("dot", X(n.x), Y(n.y), r * .9f * k, r * .9f * k, new Color(1, 1, 1, .55f));
            }
        }
        float FieldY() => -camPos.y / zoom;
        Vector2 ToHud(Vector2 px) => new Vector2((px.x / Screen.width * 2 - 1) * half.x, (px.y / Screen.height * 2 - 1) * half.y);

        void Button(Batch b, float x, float y, float w, float h, string label, string sub, Color c, int id, float size)
        {
            b.Round(X(x), Y(y - .1f), (w + .14f) * k, (h + .14f) * k, .5f, Ink); b.Round(X(x), Y(y), w * k, h * k, .45f, c);
            bool two = sub != ""; T(b, label, x, y + (two ? h * .14f : 0), Mathf.Min(size, (w - .5f) / b.Width(label)), Ink, .5f, 0, Clear); if (two) T(b, sub, x, y - h * .29f, Mathf.Min(size * .6f, .42f), A(Ink, .7f), .5f, 0, Clear);
            buttons.Add((new Rect(x - w / 2, y - h / 2, w, h), id));
        }

        void DrawTitle(Batch b)
        {
            // 横に余裕があれば一行で帯いっぱいに、縦長なら二段に組む
            bool row = half.x * 2 > 17; float s = row ? Mathf.Min(1, half.x * 2 / 23.8f) : Mathf.Min(1, half.x * 2 / 15f, half.y * 2 / 15.5f), sway = Mathf.Sin(view.clock * 1.3f) * 1.2f;
            float bh = (row ? 5.4f : 6.5f) * s, cy = row ? 2.55f : Mathf.Max(FieldY() + 2f, -half.y + 12.6f * s), tilt = Mathf.Tan(-4 * Mathf.Deg2Rad), edge = bh / 2 - .24f * s;
            b.Rect(X(0), Y(0), half.x * 2.2f * k, half.y * 2.2f * k, A(Ink, .30f)); b.Rect(X(.15f), Y(cy - .2f), half.x * 2.4f, bh + .3f * s, A(Ink, .9f), -4); b.Rect(X(0), Y(cy), half.x * 2.4f, bh, Yellow, -4);
            for (int i = -14; i <= 14; i++) { float x = i * 1.1f; b.Rect(X(x), Y(cy + tilt * x + edge), .6f, .42f * s, A(Color.white, .95f), -4); b.Rect(X(x), Y(cy + tilt * x - edge), .6f, .42f * s, A(Color.white, .95f), -4); }
            float[] px = row ? new[] { -9.7f, -7.55f, -5.4f, -1.95f, 2.15f, 6.15f, 9.9f } : new[] { -5.4f, -3.75f, -2.1f, -4.75f, -1.35f, 2.0f, 5.15f };
            for (int i = 0; i < 7; i++)
            {
                bool main = i > 2, hot = i == 4; float x = px[i] * s, y = cy + tilt * x + (row ? main ? 0 : -.35f : main ? -.85f : 1.75f) * s, sz = (main ? row ? 3.9f : 3.3f : row ? 2.2f : 1.6f) * s;
                T(b, (char)(Glyphs.Big + i) + "", x, y + (hot ? .08f : 0), sz * (hot ? 1.08f : 1), hot ? Red : Ink, .5f, hot ? -10 + sway * 3 : main ? i == 5 ? 3 : -4 : -4 + sway, Color.white);
            }
            float w = (row ? 5.45f : 6.2f) * s, h = (row ? 1.4f : 1.62f) * s, g = .3f * s, y0 = row ? cy - 5.25f * s : cy - 5.5f * s;
            T(b, Touch ? "行き先をタップ" : "行き先を選ぶ", 0, y0 + (row ? 1.15f : 1.35f) * s, .55f * s, Color.white);
            Color[] col = { Yellow, C("7fe0c8"), C("a9c8ff"), C("ffb48c"), C("b8e27a"), C("b9a8f0"), C("ffc2cf") }; int per = row ? 4 : 2;
            for (int i = 0; i < StageInfo.All.Length; i++) { var q = StageInfo.All[i]; Button(b, (i % per - (per - 1) / 2f) * (w + g), y0 - i / per * (h + g), w, h, (Touch ? "" : (i + 1) + " ") + q.name, q.Best > 0 ? "最高 " + q.Best.ToString("N0") : "未挑戦", col[i], i, .74f * s); }
            int last = StageInfo.All.Length; Button(b, (last % per - (per - 1) / 2f) * (w + g), y0 - last / per * (h + g), w, h, "一日のまとめ", "合計 " + StageInfo.Total.ToString("N0"), Paper, SummaryId, .66f * s);
            if (row) QualityButton(b, -half.y + .85f, 4.4f * s, 1.05f, .46f, -half.x + 2.7f * s + SafeX(2)); else QualityButton(b, y0 - 4 * (h + g) - .1f * s, 5.2f * s, 1.15f * s, .5f * s);
        }

        /// <summary>一日のまとめ。全ステージの記録と、その日の総合評価。</summary>
        void DrawSummary(Batch b)
        {
            var all = StageInfo.All; float w = Mathf.Min(half.x * 2 - .8f, 14.5f), h = Mathf.Min(half.y * 2 - 1f - SafeTop(), Wide ? 12.6f : 15.5f), inn = 1 - Mathf.Pow(1 - Mathf.Clamp01(modeT * 3), 3), oy = (inn - 1) * half.y * 2, sc = Mathf.Min(1, w / 13f), t = h / 2, l = -w / 2 + .75f, r = w / 2 - .75f;
            b.Rect(X(0), Y(0), half.x * 2.2f * k, half.y * 2.2f * k, A(Ink, .5f * inn)); b.Round(X(.14f), Y(oy - .18f), w * k, h * k, .5f, A(Ink, .8f), .5f); b.Round(X(0), Y(oy), w * k, h * k, .5f, Paper, .5f);
            T(b, "一日のまとめ", l, oy + t - .95f, .8f * sc, C("46a6a8"), 0, 0, Clear); int played = 0; float step = (h - 6.6f) / all.Length;
            for (int i = 0; i < all.Length; i++)
            {
                float y = oy + t - 2.0f - i * step; var q = all[i]; bool on = q.Played; if (on) played++; if (modeT < .3f + i * .12f) continue;
                T(b, q.name, l, y, .52f * sc, A(Ink, on ? 1 : .45f), 0, 0, Clear); T(b, on ? q.Best.ToString("N0") : "未挑戦", r - 3.6f * sc, y, .56f * sc, on ? Red : A(Ink, .45f), 1, 0, Clear); if (on) T(b, q.Rank(q.Best), r, y, .44f * sc, A(Ink, .8f), 1, 0, Clear);
                b.Rect(X(0), Y(y - step * .48f), (w - 1.3f) * k, .04f, A(C("46a6a8"), .35f));
            }
            float ty = oy - t + 3.3f; bool full = played == all.Length; int total = StageInfo.Total;
            if (modeT > 1.3f)
            {
                T(b, "合計", l, ty + .75f, .48f * sc, A(Ink, .7f), 0, 0, Clear); T(b, total.ToString("N0"), l, ty - .2f, 1.25f * sc, Red, 0, 0, Color.white);
                string say = full ? "明日も、たぶん無事だ。" : "残りの行き先も回ると、総合評価が出る。"; T(b, say, l, ty - 1.15f, .42f * sc, A(Ink, .75f), 0, 0, Clear);
                if (full) { string rk = StageInfo.DayRank(total); float q = Mathf.Lerp(2.2f, 1, Mathf.Clamp01((modeT - 1.5f) * 10)), sx = w / 2 - 2.2f * sc, rr = 1.4f * sc * q; b.D("dot", X(sx), Y(ty), rr * 2.04f * k, rr * 2.04f * k, A(Red, .12f)); b.D("ring", X(sx), Y(ty), rr * k, rr * k, Red); T(b, rk, sx, ty, Mathf.Min(1f, 2.1f / b.Width(rk)) * sc * q, Red, .5f, 14, Clear); }
            }
            if (modeT > .5f) { float y = oy - t + 1.0f, av = w - 1.5f, bw = av * .485f; Button(b, -av / 2 + bw / 2, y, bw, 1.3f, "タイトルへ", Touch ? "" : "スペース", C("e9dcc6"), TitleId, .54f * sc); Button(b, av / 2 - bw / 2, y, bw, 1.3f, "朝からもう一度", "", Yellow, 0, .58f * sc); }
        }

        void DrawResult(Batch b)
        {
            float w = Mathf.Min(half.x * 2 - .8f, 14.5f), h = Mathf.Min(half.y * 2 - 1.4f - SafeTop(), 12.4f), inn = 1 - Mathf.Pow(1 - Mathf.Clamp01(modeT * 3), 3), oy = (inn - 1) * half.y * 2, sc = Mathf.Min(1, w / 13f);
            b.Rect(X(0), Y(0), half.x * 2.2f * k, half.y * 2.2f * k, A(Ink, .5f * inn)); b.Round(X(.14f), Y(oy - .18f), w * k, h * k, .5f, A(Ink, .8f), -.6f); b.Round(X(0), Y(oy), w * k, h * k, .5f, Paper, -.6f);
            float t = h / 2, l = -w / 2 + .75f; var line = A(C("46a6a8"), .35f);
            T(b, "今日の日記", l, oy + t - .95f, .8f * sc, C("46a6a8"), 0, 0, Clear); T(b, Info.name + " " + Info.weather, w / 2 - .7f, oy + t - .95f, .42f * sc, A(Ink, .7f), 1, 0, Clear);
            for (int i = 0; i < diary.Count; i++) { float y = oy + t - 2.25f - i * 1.05f; b.Rect(X(0), Y(y - .42f), (w - 1.3f) * k, .04f, line); int chars = Mathf.Clamp((int)((modeT - .35f - i * .22f) * 60), 0, diary[i].Length); T(b, diary[i].Substring(0, chars), l, y, Mathf.Min(.56f, (w - 1.5f) / Mathf.Max(1, b.Width(diary[i]))), Ink, 0, 0, Clear); }
            float sy = oy + t - 7.2f; float cnt = Mathf.Clamp01((modeT - .5f) / .9f); T(b, "スコア", l, sy + .55f, .48f * sc, A(Ink, .7f), 0, 0, Clear); T(b, Mathf.RoundToInt(sim.score * (1 - Mathf.Pow(1 - cnt, 3))).ToString("N0"), l, sy - .45f, 1.5f * sc, Red, 0, 0, Color.white);
            T(b, $"最大{sim.maxCombo}コンボ   最大{sim.maxChain}連鎖   転倒{sim.victims}件", l, sy - 1.6f, .42f * sc, A(Ink, .8f), 0, 0, Clear); T(b, newBest ? "最高記録を更新!" : Info.Best > 0 ? "最高 " + Info.Best.ToString("N0") : "", l, sy - 2.25f, .46f * sc, newBest ? Red : A(Ink, .6f), 0, 0, Clear);
            if (modeT > 1.5f) { float q = Mathf.Lerp(2.4f, 1, Mathf.Clamp01((modeT - 1.5f) * 12)), sx = w / 2 - 2.35f * sc, yy = sy - .2f, r = 1.65f * sc * q; b.D("dot", X(sx), Y(yy), r * 2.04f * k, r * 2.04f * k, A(Red, .12f)); b.D("ring", X(sx), Y(yy), r * k, r * k, Red); T(b, rank, sx, yy, Mathf.Min(1.1f, 2.3f / b.Width(rank)) * sc * q, Red, .5f, 14, Clear); }
            T(b, "一日の合計 " + StageInfo.Total.ToString("N0"), w / 2 - .7f, sy - 2.25f, .42f * sc, A(Ink, .7f), 1, 0, Clear);
            if (modeT > 1.0f)
            {
                float y = oy - t + 1.05f, av = w - 1.5f, w1 = av * .255f, w2 = av * .275f, w3 = av * .43f, g = av * .02f, x0 = -av / 2, p = 1 + .02f * Mathf.Sin(view.clock * 6);
                Button(b, x0 + w1 / 2, y, w1, 1.35f, "タイトルへ", Touch ? "" : "T", C("e9dcc6"), TitleId, .5f * sc);
                Button(b, x0 + w1 + g + w2 / 2, y, w2, 1.35f, "もう一度", Touch ? "" : "R", C("e9dcc6"), (int)stage, .54f * sc);
                Button(b, x0 + w1 + w2 + g * 2 + w3 / 2, y, w3 * p, 1.35f * p, Next == SummaryId ? "一日のまとめへ" : "次は、" + StageInfo.All[Next].name, Touch ? "" : "スペース", Yellow, Next, .56f * sc);
            }
        }
    }
}
