using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bujini
{
    /// <summary>効果音・声・BGMを起動時に合成する。音声ファイルは使わない。</summary>
    public class Sfx
    {
        const int SR = 22050;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> last = new Dictionary<string, float>();
        readonly AudioSource[] pool = new AudioSource[18]; int next;
        readonly AudioSource[] music = new AudioSource[3]; readonly float[] vol = new float[3];
        readonly System.Random rng = new System.Random(7);
        public bool muted;
        public float pitch = 1, duck; readonly AudioClip[,] tunes = new AudioClip[7, 3]; readonly AudioSource amb; int tune = -1;

        public Sfx(GameObject host)
        {
            for (int i = 0; i < pool.Length; i++) { pool[i] = host.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
            Effects();
            for (int i = 0; i < 3; i++) { music[i] = host.AddComponent<AudioSource>(); music[i].loop = true; music[i].volume = 0; }
            amb = host.AddComponent<AudioSource>(); amb.loop = true; amb.volume = 0; amb.clip = clips["rail"];
            SetMuted(PlayerPrefs.GetInt("mute", 0) == 1);
        }
        public void StartMusic(int t) { if (!amb.isPlaying) amb.Play(); if (tune == t) return; tune = t; for (int i = 0; i < 3; i++) { if (tunes[t, i] == null) tunes[t, i] = Music(i, t); music[i].Stop(); music[i].clip = tunes[t, i]; } foreach (var m in music) m.Play(); }
        /// <summary>電車の走行音。速いほど大きく高い。</summary>
        public void Rail(float v, float dt) { amb.volume = Mathf.MoveTowards(amb.volume, v * .4f, dt); amb.pitch = .7f + .35f * v; }
        public void SetMuted(bool m) { muted = m; AudioListener.volume = m ? 0 : 1; PlayerPrefs.SetInt("mute", m ? 1 : 0); PlayerPrefs.Save(); }

        /// <summary>a:伴奏 b:メロディ c:大混乱のドラム</summary>
        public void Mix(float a, float b, float c, float dt)
        {
            float[] t = { a, b, c }; duck = Mathf.MoveTowards(duck, 0, dt * 1.6f);
            for (int i = 0; i < 3; i++) { vol[i] = Mathf.MoveTowards(vol[i], t[i], dt * 1.2f); music[i].volume = vol[i] * .42f * (1 - duck); music[i].pitch = pitch; }
        }
        public void Play(string n, float v = 1, float p = 1, float gap = .03f)
        {
            float now = Time.unscaledTime; if (last.TryGetValue(n, out var l) && now - l < gap) return; last[n] = now;
            var s = pool[next++ % pool.Length]; s.clip = clips[n]; s.volume = v; s.pitch = p; s.Play();
        }

        // ---- 合成の部品 ----
        float N() => (float)rng.NextDouble() * 2 - 1;
        static float Sin(float ph) => Mathf.Sin(ph * 6.2831853f);
        static float Env(float t, float a, float d) => t < a ? t / a : Mathf.Exp(-(t - a) / d);
        void Make(string n, float len, Func<float, float> f, float gain = .8f)
        {
            var d = new float[(int)(len * SR)]; float m = .0001f;
            for (int i = 0; i < d.Length; i++) { d[i] = f(i / (float)SR); m = Mathf.Max(m, Mathf.Abs(d[i])); }
            for (int i = 0; i < d.Length; i++) d[i] *= gain / m * Mathf.Clamp01((d.Length - i) / 200f);
            clips[n] = Clip(n, d);
        }
        static AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, SR, false); c.SetData(d, 0); return c; }

        /// <summary>のこぎり波を母音の共鳴に通した、まぬけな悲鳴。</summary>
        void Voice(string n, float len, Func<float, float> f0, Func<float, Vector3> formant, float gain = .7f)
        {
            float ph = 0; var y1 = new float[3]; var y2 = new float[3]; float[] amp = { 1f, .6f, .25f };
            Make(n, len, t =>
            {
                float f = f0(t / len) * (1 + .03f * Sin(t * 7f)); ph += f / SR; ph -= Mathf.Floor(ph);
                float src = (ph < .35f ? ph / .35f : 1 - (ph - .35f) / .65f) - .5f + N() * .03f, o = 0; var F = formant(t / len);
                for (int k = 0; k < 3; k++)
                {
                    float r = Mathf.Exp(-Mathf.PI * (90 + 50 * k) / SR), w = 6.2831853f * F[k] / SR;
                    float y = src * (1 - r) + 2 * r * Mathf.Cos(w) * y1[k] - r * r * y2[k]; y2[k] = y1[k]; y1[k] = y; o += y * amp[k];
                }
                return o * Mathf.Clamp01(t * 30) * Mathf.Clamp01((len - t) * 9);
            }, gain);
        }

        void Effects()
        {
            Vector3 a = new Vector3(820, 1250, 2600), u = new Vector3(360, 1200, 2300), o = new Vector3(520, 900, 2500), e = new Vector3(520, 1900, 2600), i = new Vector3(320, 2300, 3000);
            Voice("cry0", .62f, x => Mathf.Lerp(330, 190, x) + 160 * Mathf.Sin(x * 3.1f), x => Vector3.Lerp(u, a, x * 4));
            Voice("cry1", .5f, x => Mathf.Lerp(560, 340, x * x), x => Vector3.Lerp(i, a, x * 5 - .3f));
            Voice("cry2", .7f, x => Mathf.Lerp(210, 105, x) + 60 * Mathf.Sin(x * 3.1f), x => Vector3.Lerp(o, a, x * 2));
            Voice("cry3", .34f, x => Mathf.Lerp(400, 620, x), x => Vector3.Lerp(a, e, x * 2));
            Voice("huh", .26f, x => 260 + 260 * x * x, x => e, .6f);
            Voice("yell", 1.0f, x => 300 + 170 * Mathf.Sin(x * 2.6f), x => Vector3.Lerp(o, a, x * 3), .8f);
            Voice("sigh", .9f, x => Mathf.Lerp(240, 120, x), x => Vector3.Lerp(a, u, x * 1.4f), .55f);

            float p1 = 0, p2 = 0;
            Make("tap", .16f, t => Sin(660 * t) * Env(t, .002f, .04f) + Sin(1320 * t) * Env(t, .002f, .02f) * .5f, .6f);
            Make("warn", .3f, t => { float f = t < .13f ? 880 : 1175; float q = t < .13f ? t : t - .13f; return (Sin(f * t) + .4f * Sin(f * 2 * t)) * Env(q, .004f, .06f); }, .5f);
            float lp = 0; Make("dash", .42f, t => { float k = .05f + .35f * Mathf.Sin(Mathf.Clamp01(t / .42f) * Mathf.PI); lp += (N() - lp) * k; return lp * Mathf.Sin(Mathf.Clamp01(t / .42f) * Mathf.PI); }, .45f);
            Make("near", .36f, t => (Sin(784 * t) + .5f * Sin(784 * 2.01f * t) + .22f * Sin(784 * 4.1f * t)) * Env(t, .002f, .09f), .7f);
            lp = 0; Make("paper", .6f, t => { float hp = N(); float y = hp - lp; lp = hp; return y * .22f * Env(t, .01f, .05f) + (Sin(2093 * t) + .6f * Sin(3136 * t) + .4f * Sin(4186 * t)) * .4f * Env(t, .002f, .16f); }, .65f);
            p1 = 0; Make("slip", .42f, t => { p1 += (500 + 1500 * t / .42f + 40 * Sin(22 * t)) / SR; return Sin(p1) * Mathf.Clamp01(t * 40) * Mathf.Clamp01((.42f - t) * 12); }, .4f);
            for (int v = 0; v < 4; v++)
            {
                float f = new[] { 420f, 560f, 330f, 690f }[v]; p2 = 0;
                Make("bonk" + v, .26f, t => { p2 += f * (1 + 1.4f * Mathf.Exp(-t * 55)) / SR; return Sin(p2) * Env(t, .001f, .055f) + N() * .5f * Env(t, .001f, .012f) + .3f * Sin(p2 * 2.7f) * Env(t, .001f, .025f); }, .75f);
            }
            p1 = 0; lp = 0; Make("slam", .6f, t => { p1 += (60 + 190 * Mathf.Exp(-t * 22)) / SR; lp += (N() - lp) * .3f; return Sin(p1) * Env(t, .001f, .16f) * 1.4f + lp * Env(t, .001f, .06f) * 1.6f; }, .95f);
            p2 = 0; Make("boing", .5f, t => { p2 += (150 + 130 * Mathf.Exp(-t * 5) * (1 + .5f * Sin(13 * t))) / SR; return (Sin(p2) + .4f * Sin(p2 * 3)) * Env(t, .003f, .15f); }, .6f);
            lp = 0; Make("burst", .6f, t => { lp += (N() - lp) * .5f; float s = 0; for (int k = 0; k < 7; k++) { float q = t - k * .045f; if (q > 0) s += Sin((300 + k * 70) * q * (1 + Mathf.Exp(-q * 40))) * Env(q, .001f, .03f); } return s * .6f + lp * Env(t, .001f, .05f); }, .75f);
            Make("bell", .55f, t => { float q = t % .13f; return t > .4f ? 0 : (Sin(2350 * t) + .7f * Sin(3120 * t) + .3f * Sin(5400 * t)) * Env(q, .001f, .07f); }, .4f);
            p1 = 0; Make("bark", .3f, t => { float q = t < .15f ? t : t - .15f; if (q < .001f) p1 = 0; p1 += (750 - 2600 * q) / SR; float s = p1 - Mathf.Floor(p1) - .5f; return (s + N() * .35f) * Env(q, .006f, .03f); }, .6f);
            p1 = 0; Make("stomp", .4f, t => { p1 += (45 + 70 * Mathf.Exp(-t * 25)) / SR; return Sin(p1) * Env(t, .002f, .12f); }, .9f);
            p1 = 0; Make("piyo", .9f, t => { float q = t % .3f; float f = t < .3f ? 2300 - 900 * q / .12f : 2000 + 700 * Mathf.Sin(q * 20); p1 += f / SR; return q < .16f ? Sin(p1) * Env(q, .006f, .06f) : 0; }, .45f);
            lp = 0; Make("crowd", 1.6f, t => { lp += (N() - lp) * .08f; float s = Mathf.Sin(Mathf.Clamp01(t / 1.6f) * Mathf.PI); float st = Mathf.Max(0, Sin(9 * t)); return lp * s * (1 + 2 * st * st); }, .8f);
            lp = 0; Make("rail", 1.5f, t => { lp += (N() - lp) * .06f; float s = lp * .5f; foreach (float k in new[] { .1f, .27f, .85f, 1.02f }) { float q = t - k; if (q > 0) s += (Sin(62 * q + 1.2f * (1 - Mathf.Exp(-q * 40))) * Env(q, .002f, .05f) * .9f + N() * .18f * Env(q, .001f, .02f)); } return s; }, .7f);
            p1 = 0; Make("brake", 1.1f, t => { p1 += (1900 - 700 * t + 25 * Sin(31 * t)) / SR; return (Sin(p1) + .6f * Sin(p1 * 1.49f) + N() * .5f) * Mathf.Clamp01(t * 12) * Mathf.Exp(-t * 2.2f); }, .4f);
            Make("ding", .9f, t => { float q = t < .28f ? t : t - .28f; float f = t < .28f ? 988 : 784; return (Sin(f * t) + .3f * Sin(f * 2 * t)) * Env(q, .004f, .2f); }, .5f);
            Make("door", .9f, t => { float s = 0; for (int k = 0; k < 3; k++) { float q = t - k * .2f; if (q > 0) s += Sin((k % 2 == 0 ? 1319 : 1047) * q) * Env(q, .004f, .12f); } return s; }, .5f);
            lp = 0; Make("swing", .45f, t => { float k = Mathf.Sin(Mathf.Clamp01(t / .45f) * Mathf.PI); lp += (N() - lp) * (.03f + .2f * k * k); return lp * k * (1 + .6f * Sin(6 * t)); }, .85f);
            float[] chime = { 659.3f, 523.3f, 587.3f, 392f, 392f, 587.3f, 659.3f, 523.3f }; // 学校のチャイム(ウェストミンスターの鐘・公有)
            Make("chime", 4.2f, t => { float s = 0; for (int k = 0; k < 8; k++) { float q = t - k * .42f - (k > 3 ? .25f : 0); if (q > 0) s += (Sin(chime[k] * q) + .35f * Sin(chime[k] * 2.76f * q) * Mathf.Exp(-q * 5) + .3f * Sin(chime[k] * 2 * q)) * Env(q, .004f, .4f); } return s; }, .6f);
            Make("fan", 1.1f, t => { float s = 0; float[] f = { 523, 659, 784, 1047 }; for (int k = 0; k < 4; k++) { float q = t - k * .09f; if (q > 0) { float ph = f[k] * q; s += (2 * (ph - Mathf.Floor(ph)) - 1) * .3f * Env(q, .01f, k == 3 ? .3f : .1f) + Sin(ph) * .6f * Env(q, .01f, .25f); } } return s; }, .5f);
            lp = 0; Make("roll", .8f, t => { lp += (N() - lp) * .25f; return lp * (.5f + .5f * Mathf.Abs(Sin(17 * t))) * Mathf.Clamp01(t * 8) * Mathf.Clamp01((.8f - t) * 4); }, .5f); // 椅子のキャスター
            lp = 0; Make("splash", .5f, t => { lp += (N() - lp) * (.1f + .5f * Mathf.Exp(-t * 9)); float s = lp * Env(t, .004f, .11f) * 1.4f; foreach (float k in new[] { .1f, .19f, .27f }) { float q = t - k; if (q > 0) s += Sin((500 + 1400 * q) * q) * Env(q, .002f, .03f) * .4f; } return s; }, .75f);
            lp = 0; Make("gust", 1.9f, t => { float k = Mathf.Sin(Mathf.Clamp01(t / 1.9f) * Mathf.PI); lp += (N() - lp) * (.025f + .11f * k * (1 + .4f * Sin(1.7f * t))); return lp * k; }, .95f);
            p1 = 0; Make("meow", .5f, t => { p1 += (620 + 330 * Mathf.Sin(Mathf.Clamp01(t / .5f) * 2.6f)) / SR; float s = p1 - Mathf.Floor(p1) - .5f; return (s * .6f + Sin(p1 * 2) * .5f) * Mathf.Clamp01(t * 25) * Mathf.Clamp01((.5f - t) * 8); }, .45f);
            Make("tick", .08f, t => Sin(1250 * t) * Env(t, .001f, .014f), .5f);
            p1 = 0; Make("stamp", .35f, t => { p1 += (70 + 120 * Mathf.Exp(-t * 40)) / SR; return Sin(p1) * Env(t, .001f, .07f) + N() * .4f * Env(t, .001f, .015f); }, .95f);
        }

        // ---- BGM: 8小節のとぼけたループを3層に分けて作り、場の荒れ具合で重ねる ----
        AudioClip Music(int layer, int tune)
        {
            const float bpm = 144; float e8 = 30f / bpm; int bars = 8; int L = (int)(bars * 8 * e8 * SR); var d = new float[L];
            void Note(float at, float f, float len, float g, int kind)
            {
                int s = (int)(at * e8 * SR), n = (int)(len * SR); float lo = 0;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SR, x;
                    if (kind == 0) { float ph = f * t; x = (Sin(ph) + .45f * Sin(ph * 2) * Mathf.Exp(-t * 9) + .25f * Sin(ph * 3) * Mathf.Exp(-t * 16)) * Env(t, .004f, .13f); }       // つま弾くベース
                    else if (kind == 1) x = (Sin(f * t) + .35f * Sin(f * 3.93f * t) * Mathf.Exp(-t * 22) + .15f * Sin(f * 9.2f * t) * Mathf.Exp(-t * 60)) * Env(t, .002f, .16f);          // 木琴
                    else if (kind == 2) { float ph = f * t; float w = 2 * (ph - Mathf.Floor(ph)) - 1; lo += (w - lo) * .22f; x = lo * Env(t, .012f, .09f); }                            // 合いの手
                    else if (kind == 3) x = Sin(48 * t + 2.2f * (1 - Mathf.Exp(-t * 38))) * Env(t, .001f, .11f);                                                                        // キック
                    else if (kind == 4) { float w = N(); float y = w - lo; lo = w; x = y * .6f * Env(t, .001f, .05f) + Sin(190 * t) * .5f * Env(t, .001f, .04f); }                      // スネア
                    else if (kind == 5) { float w = N(); float y = w - lo; lo = w; x = y * Env(t, .001f, .018f); }                                                                      // ハット
                    else x = Sin(f * t) * Env(t, .001f, .02f);                                                                                                                         // 木魚
                    d[(s + i) % L] += x * g * Mathf.Clamp01((n - i) / 100f);
                }
            }
            float Hz(int m) => 440 * Mathf.Pow(2, (m - 69) / 12f);
            int[][] ch = { new[] { 48, 52, 55 }, new[] { 45, 49, 55 }, new[] { 50, 53, 57 }, new[] { 43, 53, 59 }, new[] { 48, 52, 55 }, new[] { 45, 49, 55 }, new[] { 50, 54, 60 }, new[] { 48, 52, 55 } };
            int[] mel = {
                76,0,79,0,76,72,0,67,  69,0,73,76,0,79,76,0,  77,0,74,0,69,74,77,0,  74,71,0,67,71,74,77,0,
                76,0,79,0,84,79,0,76,  73,76,79,0,81,0,79,76,  78,0,81,78,74,0,77,74,  72,0,67,0,72,0,0,0 };
            if (tune == 1)
            {   // 満員電車: 短調で、刻みの細かい追い立てられる曲
                ch = new[] { new[] { 45, 48, 52 }, new[] { 45, 48, 52 }, new[] { 41, 45, 48 }, new[] { 40, 44, 50 }, new[] { 45, 48, 52 }, new[] { 50, 53, 57 }, new[] { 40, 44, 50 }, new[] { 45, 48, 52 } };
                mel = new[] {
                    69,69,0,72,0,71,69,0,  76,0,74,72,71,0,69,0,  77,77,0,76,0,72,69,0,  71,0,68,0,71,74,76,0,
                    81,0,80,81,0,76,72,0,  77,0,76,77,81,0,77,0,  76,74,71,0,68,71,74,0,  69,0,76,0,69,0,0,0 };
            }
            if (tune == 2)
            {   // 職場: 同じ音型を淡々と繰り返す、事務的な曲
                ch = new[] { new[] { 50, 53, 57 }, new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 45, 49, 55 }, new[] { 50, 53, 57 }, new[] { 43, 46, 50 }, new[] { 45, 49, 55 }, new[] { 50, 53, 57 } };
                mel = new[] {
                    74,0,74,77,0,74,0,69,  74,0,77,0,81,0,77,74,  70,0,74,0,77,74,0,70,  73,0,76,0,79,76,73,0,
                    74,0,74,77,0,81,0,77,  79,77,74,0,70,0,74,0,  73,76,79,0,76,0,73,0,  74,0,69,0,74,0,0,0 };
            }
            if (tune == 3)
            {   // 昼休み: のんびり始まるが、だんだん前のめりになる曲
                ch = new[] { new[] { 41, 45, 48 }, new[] { 50, 53, 57 }, new[] { 43, 46, 50 }, new[] { 48, 52, 58 }, new[] { 41, 45, 48 }, new[] { 50, 54, 60 }, new[] { 43, 46, 50 }, new[] { 41, 45, 48 } };
                mel = new[] {
                    77,0,0,81,0,77,72,0,  74,0,77,0,74,72,69,0,  70,0,74,0,79,0,77,74,  76,0,72,0,70,0,67,0,
                    77,0,81,0,84,0,81,77,  78,0,74,0,81,78,74,0,  79,77,74,70,72,0,76,0,  77,0,72,0,77,0,0,0 };
            }
            if (tune == 4)
            {   // スーパー: 店内放送のように明るく、落ち着きがない
                ch = new[] { new[] { 48, 52, 55 }, new[] { 41, 45, 48 }, new[] { 48, 52, 55 }, new[] { 43, 47, 53 }, new[] { 48, 52, 55 }, new[] { 41, 45, 48 }, new[] { 43, 47, 53 }, new[] { 48, 52, 55 } };
                mel = new[] {
                    72,76,79,76,84,0,79,0,  77,0,81,77,72,0,0,77,  76,0,79,76,72,0,76,0,  74,0,71,74,79,0,0,0,
                    72,76,79,76,84,0,88,0,  86,84,81,0,77,81,84,0,  83,0,79,0,77,74,71,0,  72,0,79,0,84,0,0,0 };
            }
            if (tune == 5)
            {   // 帰宅: 風に煽られる短調
                ch = new[] { new[] { 40, 43, 47 }, new[] { 48, 52, 55 }, new[] { 45, 48, 52 }, new[] { 47, 51, 57 }, new[] { 40, 43, 47 }, new[] { 43, 47, 50 }, new[] { 47, 51, 57 }, new[] { 40, 43, 47 } };
                mel = new[] {
                    76,0,79,83,0,79,76,0,  79,0,76,72,0,76,79,0,  81,0,84,81,0,76,72,0,  75,0,78,0,83,0,81,78,
                    76,79,83,88,0,83,79,0,  86,0,83,79,0,74,79,0,  78,81,83,0,75,0,78,0,  76,0,71,0,76,0,0,0 };
            }
            if (tune == 6)
            {   // 自宅: 朝の通勤の曲が、少しくつろいで帰ってくる
                mel = new[] {
                    76,0,79,0,76,72,0,67,  69,0,73,76,0,79,76,0,  81,0,77,0,74,0,77,0,  79,77,74,71,0,74,67,0,
                    84,0,79,0,76,79,0,84,  85,0,81,79,0,76,73,0,  74,78,81,0,84,81,78,0,  79,0,76,0,72,0,0,0 };
            }
            for (int b = 0; b < bars; b++)
            {
                int o = b * 8; var c = ch[b];
                if (layer == 0)
                {
                    Note(o, Hz(c[0] - 12), .3f, .55f, 0); Note(o + 4, Hz(c[0] - 5), .3f, .5f, 0); if (tune == 1) { Note(o + 2, Hz(c[0]), .2f, .4f, 0); Note(o + 6, Hz(c[0]), .2f, .4f, 0); } else if (b % 2 == 1) Note(o + 7, Hz(c[0] - 3), .2f, .35f, 0);
                    foreach (int k in new[] { 2, 6 }) foreach (int n in c) Note(o + k, Hz(n + 12), .16f, .11f, 2);
                    for (int k = 0; k < 8; k++) if (k % 2 == 1 || k == 4) Note(o + k, k == 4 ? 900 : 1250, .06f, .10f, 6);
                }
                if (layer == 1) for (int k = 0; k < 8; k++) if (mel[o + k] > 0) { Note(o + k, Hz(mel[o + k]), .5f, .34f, 1); if (k % 4 == 0) Note(o + k, Hz(mel[o + k] - 12), .4f, .13f, 1); }
                if (layer == 2)
                {
                    for (int k = 0; k < 8; k++) { if (k % 2 == 0) Note(o + k, 0, .3f, .62f, 3); else Note(o + k, 0, .16f, .30f, 4); Note(o + k + .5f, 0, .06f, .16f, 5); Note(o + k, 0, .06f, .12f, 5); }
                    foreach (float k in new[] { 0f, 1.5f, 3f, 4f, 5.5f, 7f }) { Note(o + k, Hz(c[1] + 24), .2f, .13f, 2); Note(o + k, Hz(c[2] + 24), .2f, .13f, 2); }
                }
            }
            for (int i = 0; i < L; i++) d[i] = (float)Math.Tanh(d[i] * .9f);
            return Clip("bgm" + tune + layer, d);
        }
    }
}
