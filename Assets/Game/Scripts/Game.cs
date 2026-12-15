using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Bujini
{
    /// <summary>進行・入力・カメラ・HUD。ルールは Sim、絵は View が受け持つ。</summary>
    public class Game : MonoBehaviour
    {
        enum Mode { Title, Ready, Play, Finish, Result, Summary }
        static Color C(string h) => Atlas.C(h);
        static Color A(Color c, float a) { c.a *= a; return c; }
        static readonly Color Ink = Atlas.Ink, Red = C("ff4056"), Yellow = C("ffd84a"), Cyan = C("7df0ff"), Paper = C("fff6e2"), Clear = new Color(0, 0, 0, 0);

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float BujiniSafe(int i);
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float BujiniHeight();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void BujiniReady();
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float BujiniTap(int i);
        const bool WebTap = true;
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float BujiniDpr(float v);
#else
        static float BujiniSafe(int i) => 0; static float BujiniHeight() => 800; static void BujiniReady() { } static float BujiniTap(int i) => 0; static float BujiniDpr(float v) => 1;
        static readonly bool WebTap = false;
#endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (FindAnyObjectByType<Game>() == null) new GameObject("Game").AddComponent<Game>(); }

        Camera cam; Batch world, city, back; int stage; StageInfo Info => StageInfo.All[stage];
        readonly List<(Rect r, int id)> buttons = new List<(Rect, int)>(); const int PauseId = 100, ResumeId = 101, TitleId = 102, QualityId = 103, SummaryId = 104; bool tap; Vector2 tapPos; float taps; // 画面上のボタン(id: 0以上=そのステージへ)
        View view; Sfx sfx; Glyphs gl; Sim sim;
        Mode mode; float modeT, slow, slowScale = 1, shake, punch, hudPop, shownScore, banner; string bannerText = "", bannerSub = ""; Color bannerCol;
        int seed, lastTick; bool newBest, paused, taught; List<string> diary = new List<string>(); string rank = "";
        Vector2 half, view2, camPos, mem, botInput; int botFrame; public int bot = -1;
        // タッチ
        bool held; Vector2 origin, now; bool pressed; bool touchUsed;
        float zoom = 1;                             // 世界はHUDよりこの倍率だけ広く映す
        float fps = 60; bool showFps;

        void Start()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1;
            cam = Camera.main; if (cam == null) { cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>(); }
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = C("aaa4c6"); cam.allowHDR = false; cam.allowMSAA = false;
            if (FindAnyObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
            var at = new Atlas(); at.Build(); gl = new Glyphs();
            gl.Warm("画質軽い標準きれいひとやすみつづけるもう一度最初からやり直すタイトルへ次は満員電車きょうの日記晴れときどき急停車揺れますつかまる所は、ない急ブレーキ!全員滑る急発進!全員戻ってくるまもなく無事ヶ丘停車の揺れに注意発車しますまた揺れますカーブです体幹が試されるドアが開きます閉まります駆け込みが来ますかばんは挟まりました非常事態です運転士も急いでいる終点!降りた。正確には押し出された。赤い人が、滑ってくる。転職するなら今日その椅子空きません急停車寝過ごし一日の合計自己ベスト更新巻き込み0123456789,.+-×!?%:/ 今日も無事に。朝の通勤スコア最高連鎖紙一重ギリギリニアミス止まれ通学路不動産喫茶どっかーんえっあわぁすみせ遅刻する待ってワン歩きホほぼ大変では者級信号が青になりした引つけかタプクースで出矢印画面をラグ");
            var mat = new Material(Resources.Load<Shader>("Bujini")); mat.SetTexture("_MainTex", at.tex); mat.SetTexture("_GlyphTex", gl.tex);
            back = new Batch(at, gl, mat, "Back", -1); city = new Batch(at, gl, mat, "City", 0); world = new Batch(at, gl, mat, "World", 1);
            view = new View();
            sfx = new Sfx(gameObject);
            var url = Application.absoluteURL ?? ""; int k = url.IndexOf("bot="); if (k >= 0 && k + 4 < url.Length) bot = url[k + 4] - '0'; showFps = url.Contains("fps");
            seed = System.Environment.TickCount & 0xffff;
            LoadQuality(); Title(); BujiniReady();
        }

        void Title() { mode = Mode.Title; modeT = 0; SetStage(0); NewSim(); }
        void SetStage(int i) { stage = i; if (i == 1) { view.Car(city); return; } if (i == 2) view.Office(city); else if (i == 3) view.Lunch(city); else if (i == 4) view.Market(city); else if (i == 5) view.Street(city); else if (i == 6) view.Home(city); else view.City(city); back.Begin(); back.End(); }
        void NewSim() { sim = new Sim(++seed, stage); view.Clear(); shownScore = 0; banner = 0; slow = 0; shake = 0; lastTick = 99; taught = false; }
        void Begin(int st) { SetStage(st); NewSim(); mode = Mode.Ready; modeT = 0; sfx.StartMusic(st); sfx.Play("tap"); sfx.pitch = 1; }

        // ==== 入力 ====
        /// <summary>押されたボタンの番号。なければ -1。</summary>
        int Pressed() { if (tap) { var p = ToHud(tapPos); foreach (var q in buttons) if (q.r.Contains(p)) return q.id; } return -1; }
        Vector2 ReadInput()
        {
            var v = Vector2.zero; var kb = Keyboard.current; pressed = tap = false;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) v.x--; if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) v.x++;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v.y--; if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v.y++;
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) pressed = true;
                if (kb.mKey.wasPressedThisFrame) sfx.SetMuted(!sfx.muted);
                if (kb.escapeKey.wasPressedThisFrame && mode == Mode.Play) paused = !paused;
                if (v != Vector2.zero) touchUsed = false;
            }
            bool down = false; Vector2 pos = now; var ts = Touchscreen.current; var ms = Mouse.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasPressedThisFrame)) { down = true; pos = ts.primaryTouch.position.ReadValue(); touchUsed = true; }
            else if (ms != null && (ms.leftButton.isPressed || ms.leftButton.wasPressedThisFrame)) { down = true; pos = ms.position.ReadValue(); }
            if (down && !held)
            {
                origin = pos; held = true;
                if (!WebTap) { tap = true; tapPos = pos; }
            }
            float n = BujiniTap(0); if (n != taps) { taps = n; tap = true; tapPos = new Vector2(BujiniTap(1) * Screen.width, BujiniTap(2) * Screen.height); }
            if (tap && Vector2.Distance(ToHud(tapPos), MutePos()) < .8f) { tap = false; sfx.SetMuted(!sfx.muted); sfx.Play("tap"); }
            if (!down) held = false;
            now = pos;
            if (held)
            {   // 触れた場所が原点になるスティック。指が離れすぎたら原点がついてくる
                float R = StickR(); var d = now - origin; if (d.magnitude > R) { origin = now - d.normalized * R; d = now - origin; }
                float k = d.magnitude / R; if (k > .14f) v = d.normalized * Mathf.Clamp01((k - .14f) / .5f);
            }
            return Vector2.ClampMagnitude(v, 1);
        }
        float StickR() => Screen.height / Mathf.Max(BujiniHeight(), 1) * 46f;
        Vector2 MutePos() => new Vector2(half.x - .85f - SafeX(3), half.y - .85f - SafeTop());
        float SafeTop() => BujiniSafe(0) / BujiniHeight() * half.y * 2;
        float SafeX(int i) => BujiniSafe(i) / BujiniHeight() * half.y * 2;
        int Next => stage + 1 < StageInfo.All.Length ? stage + 1 : SummaryId;
        void Summary() { mode = Mode.Summary; modeT = 0; sfx.Play("fan", .7f); }
        static int DigitKey(Keyboard kb) { for (int i = 0; i < StageInfo.All.Length; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) return i; return -1; }
        bool Touch => touchUsed || Application.isMobilePlatform;
        bool Wide => half.x / half.y > 1.42f;

        void OnApplicationFocus(bool f) { if (!f && mode == Mode.Play && !Application.isEditor && bot < 0) paused = true; }

        // ==== 画質 ====
        // 描画の細かさの上限。本人が選んだ時だけ変わり、自動では変えない。
        static readonly float[] Sharp = { 1.5f, 2, 3 }; static readonly string[] SharpName = { "軽い", "標準", "きれい" };
        int quality = 1, levels = 1;             // levels: この端末で差が出る段階の数(1なら選択肢を出さない)
        void LoadQuality()
        {
            float native = BujiniDpr(0); levels = native > 2.05f ? 3 : native > 1.55f ? 2 : 1;
            quality = Mathf.Clamp(PlayerPrefs.GetInt("quality", 1), 0, Mathf.Max(1, levels - 1)); BujiniDpr(Sharp[quality]);
        }
        void NextQuality() { quality = (quality + 1) % levels; PlayerPrefs.SetInt("quality", quality); PlayerPrefs.Save(); BujiniDpr(Sharp[quality]); sfx.Play("tap"); }
        void QualityButton(Batch b, float y, float w, float h, float size, float x = 0) { if (levels > 1) Button(b, x, y, w, h, "画質: " + SharpName[quality], "", C("cfe6ff"), QualityId, size); }

        // ==== 毎フレーム ====
        void Update()
        {
            float real = Mathf.Min(Time.unscaledDeltaTime, .05f); fps = Mathf.Lerp(fps, 1 / Mathf.Max(Time.unscaledDeltaTime, .001f), .05f);
            Layout(); var input = ReadInput();
            if (paused)
            {
                int hit = Pressed(); var kb = Keyboard.current; if (kb != null) { if (kb.rKey.wasPressedThisFrame) hit = stage; if (kb.tKey.wasPressedThisFrame) hit = TitleId; } if (pressed) hit = ResumeId;
                if (hit == QualityId) { NextQuality(); hit = -1; }
                if (hit < 0) { sfx.Mix(0, 0, 0, real); sfx.Rail(0, real); Render(0); return; }
                paused = pressed = tap = false;
                if (hit == TitleId) { sfx.Play("tap"); Title(); } else if (hit != ResumeId) Begin(hit); else { slow = .7f; slowScale = .25f; } // 指を戻す間だけゆっくり再開する
            }
            modeT += real; float scale = 1;
            if (slow > 0) { slow -= real; scale = slowScale; }
            float dt = real * scale;

            if (mode == Mode.Title)
            {
                if (sim.over || sim.time > 30) NewSim();
                StepSim(dt, 3);
                int hit = Pressed(); var kb = Keyboard.current; if (kb != null) { int d = DigitKey(kb); if (d >= 0) hit = d; }
                if (hit == QualityId) NextQuality(); else if (hit == SummaryId) Summary(); else if (hit >= 0 && modeT > .2f) Begin(hit); else if (pressed && modeT > .2f) Begin(0);
            }
            else if (mode == Mode.Ready) { sim.player.age += dt; if (modeT > 1.5f) { mode = Mode.Play; modeT = 0; } }
            else if (mode == Mode.Play)
            {
                if (Pressed() == PauseId) { paused = true; sfx.Play("tap"); Render(0); return; }
                StepSim(dt, bot, input);
                int left = Mathf.CeilToInt(sim.Left); if (left <= 5 && left < lastTick && left > 0) { lastTick = left; sfx.Play("tick", .9f, 1 + (5 - left) * .08f); hudPop = 1; }
                if (sim.over) Finish();
            }
            else if (mode == Mode.Finish) { if (modeT > 2.3f) { mode = Mode.Result; modeT = 0; } }
            else if (mode == Mode.Result)
            {
                float was = modeT - real; if (was < 1.5f && modeT >= 1.5f) { sfx.Play("stamp"); shake = .25f; if (newBest) sfx.Play("fan", .8f); }
                int hit = Pressed(); var kb = Keyboard.current; if (kb != null && kb.rKey.wasPressedThisFrame) hit = stage; if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame)) hit = TitleId; if (pressed) hit = Next;
                if (hit >= 0 && modeT > 1.0f) { if (hit == TitleId) { sfx.Play("tap"); Title(); } else if (hit == SummaryId) Summary(); else Begin(hit); }
            }
            else if (mode == Mode.Summary)
            {
                int hit = Pressed(); var kb = Keyboard.current; if (pressed || kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame)) hit = TitleId;
                if (hit >= 0 && modeT > .5f) { sfx.Play("tap"); if (hit == TitleId) Title(); else Begin(hit); }
            }

            view.Tick(dt);
            bool play = mode == Mode.Play; float heat = play ? Mathf.Clamp01((sim.combo - 4) / 5f) : 0; if (play && sim.finale) heat = 1;
            sfx.pitch = Mathf.MoveTowards(sfx.pitch, play && sim.finale ? 1.12f : 1, real * .3f);
            sfx.Mix(mode == Mode.Finish ? 0 : 1, play ? 1 : mode == Mode.Result ? .6f : 0, heat, real);
            sfx.Rail(stage == 1 && (mode == Mode.Play || mode == Mode.Ready) ? sim.trainV : 0, real);
            shake = Mathf.MoveTowards(shake, 0, real * 1.6f); punch = Mathf.MoveTowards(punch, 0, real * 3); hudPop = Mathf.MoveTowards(hudPop, 0, real * 5); banner -= real;
            shownScore = Mathf.MoveTowards(shownScore, sim.score, Mathf.Max(400, Mathf.Abs(sim.score - shownScore) * 8) * real);
            Render(real);
        }

        void StepSim(float dt, int botMode, Vector2 input = default)
        {
            if (botMode >= 0) { if (botFrame++ % 4 == 0) botInput = Bot.Think(sim, botMode, ref mem); input = botInput; }
            int n = Mathf.Max(1, Mathf.CeilToInt(dt * 90)); for (int i = 0; i < n; i++) sim.Step(dt / n, input);
            foreach (var e in sim.events) React(e, mode == Mode.Title); sim.events.Clear();
        }

        static readonly string[] Cries = { "うわぁ!", "ぎゃっ", "なんで!?", "あーれー", "ひえっ", "すみません!", "えっ?", "私のせい?" };
        static readonly string[] Trips = { "おっとっと", "あわわ", "と、止まれ", "どいてー!" };
        static readonly string[] BossSays = { "これ、今日中ね", "ちょっといい?", "簡単な仕事だから", "急ぎなんだけど" }, ChairSays = { "止まらない!", "いくぞー!", "あ、どいて" }, TraySays = { "熱いの通ります", "こぼれるこぼれる", "ラーメンが先!" }, HungrySays = { "席とって!", "売り切れる!" }, CartSays = { "通りまーす", "曲がれません", "特売どこ!?" }, DrunkSays = { "まっすぐですよ", "もう一軒!", "ういー" }, StarSays = { "来ちゃった", "ここ、駅ですか?", "おじゃまします", "また会ったね" };
        static T Pick<T>(T[] a) => a[Random.Range(0, a.Length)];

        // ==== 出来事 → 演出 ====
        void React(Event e, bool quiet)
        {
            float v = quiet ? 0 : 1; var a = e.a;
            switch (e.type)
            {
                case Ev.Lurch:
                    {
                        string[,] t = { { "揺れます", "つかまる所はない" }, { "急ブレーキ!", "全員、滑る" }, { "急発進!", "全員、戻ってくる" }, { "まもなく無事ヶ丘", "停車の揺れに注意" }, { "発車します", "また揺れます" }, { "カーブです", "体幹が試される" } };
                        sfx.Play(e.n == 1 || e.n == 2 ? "warn" : "ding", .8f * v); if (quiet) break;
                        banner = 1.5f; bannerText = t[e.n, 0]; bannerSub = t[e.n, 1]; bannerCol = e.n == 1 || e.n == 2 ? Red : C("ff9a3d"); break;
                    }
                case Ev.LurchGo: sfx.Play("brake", (e.n == 1 ? .8f : .35f) * v, e.n == 1 ? 1 : 1.3f); sfx.Play("stomp", .8f * v); sfx.Play("crowd", .5f * v, 1.3f, .2f); if (!quiet) shake = Mathf.Max(shake, e.n == 1 ? .45f : .22f); break;
                case Ev.Doors: sfx.Play("door", .8f * v); if (!quiet) { banner = 1.7f; bannerText = e.n == 1 ? "ドアが開きます" : "ドアが閉まります"; bannerSub = e.n == 1 ? "駆け込み客が来ます" : "かばんは挟まりました"; bannerCol = C("3fd08a"); } break;
                case Ev.WindUp: sfx.Play("warn", .5f * v, .8f); view.Say(a, Pick(new[] { "降ります!", "あ、すみません", "後ろですか?" }), 1.0f); break;
                case Ev.Swing: sfx.Play("swing", v); view.Ring(a.p + Vector2.up * .4f, 1.8f, Color.white, .3f); if (!quiet) shake = Mathf.Max(shake, .2f); break;
                case Ev.Wall: sfx.Play("bonk2", .6f * v, Random.Range(.6f, .8f), .05f); view.Dust(a.p, 4, 2, Color.white, .35f); if (Random.value < .3f) view.PopText("ドンッ", a.p + Vector2.up * 1.5f, .5f, Color.white, .5f, Random.Range(-12, 12)); break;
                case Ev.Mark:
                    if (e.n == 0) { if (!quiet) view.PopText("定価に戻った", e.pos + Vector2.up * 2.6f, .6f, Color.white, 1f); break; }
                    sfx.Play("door", .8f * v); if (!quiet && !sim.finale) { banner = 1.9f; bannerText = "本日の目玉商品"; bannerSub = taught ? "またあなたです" : "あなたが半額です"; bannerCol = Red; taught = true; } break;
                case Ev.Lunge: sfx.Play("cry3", .5f * v, Random.Range(.8f, 1.1f), .12f); if (Random.value < .55f) view.Say(a, Pick(new[] { "半額!", "安い!", "それください!", "私のよ!" }), .7f); break;
                case Ev.Gust:
                    sfx.Play("warn", .6f * v, .8f); if (!quiet) { banner = 1.2f; bannerText = "突風です"; bannerSub = "体が" + (e.pos.x > 0 ? "右" : e.pos.x < 0 ? "左" : e.pos.y > 0 ? "上" : "下") + "へ流される"; bannerCol = C("7df0ff"); } break;
                case Ev.GustGo: sfx.Play("gust", v, Random.Range(.9f, 1.1f)); if (!quiet) shake = Mathf.Max(shake, .25f); break;
                case Ev.Leap:
                    sfx.Play("boing", .6f * v, 1.5f); view.Dust(a.p, 4, 2, Color.white, .35f); view.Say(a, Pick(new[] { "とうっ!", "あそぼ!", "だっこ!", "おかえり!" }), .8f);
                    if (!quiet && !taught) { taught = true; banner = 1.9f; bannerText = "子どもが飛んでくる"; bannerSub = "赤い円の外へ逃げる"; bannerCol = C("ff9a3d"); } break;
                case Ev.Bounce: sfx.Play("boing", .55f * v, Random.Range(1.1f, 1.5f)); sfx.Play("bonk1", .35f * v, .7f); view.Ring(a.p + Vector2.up * .3f, 1.1f, Yellow, .25f); view.Dust(a.p, 4, 2.5f, Color.white, .4f); if (!quiet) shake = Mathf.Max(shake, .12f); break;
                case Ev.Throw: sfx.Play("swing", .6f * v, 1.5f); break;
                case Ev.Papers: sfx.Play("dash", .35f * v, 1.7f); view.Bits("sheet", a.p, .7f, 6, 4.5f, Color.white, 1f); break;
                case Ev.Poof: view.Dust(a.p, 6, 2, Color.white, .5f); break;
                case Ev.Queue: sfx.Play("ding", .6f * v, 1.2f); if (!quiet) view.PopText("隣が空いた!", e.pos, .62f, Yellow, 1.1f); break;
                case Ev.Pudding: sfx.Play("ding", .8f * v, 1.4f); sfx.Play("yell", .7f * v, Random.Range(.95f, 1.15f)); if (!quiet) view.PopText("プリン、残り1個!", e.pos + Vector2.up * 2.8f, .75f, Yellow, 1.3f); break;
                case Ev.Spill:
                    sfx.Play("splash", .7f * v); view.Ring(e.pos, 1.3f, C("ffcf7a"), .3f, true);
                    if (!quiet && e.n == 1 && !taught) { taught = true; banner = 1.9f; bannerText = "汁がこぼれた"; bannerSub = "走る人が滑る"; bannerCol = Yellow; } break;
                case Ev.Warn:
                    if (a.kind == Kind.Boss || a.kind == Kind.Chair || a.kind == Kind.Tray || stage >= 2)
                    {
                        if (e.n == 1) { sfx.Play("dash", .35f * v, 1.3f); break; } // 風で飛ぶ物は静かに知らせる
                        if (a.kind == Kind.Cat) { sfx.Play("meow", .8f * v, Random.Range(.9f, 1.2f)); view.Say(a, "にゃっ", .8f); break; }
                        if (a.kind == Kind.Bike) sfx.Play("bell", .6f * v);
                        sfx.Play("warn", .45f * v); sfx.Play(a.kind == Kind.Chair ? "roll" : "huh", .6f * v, a.kind == Kind.Boss ? .7f : 1.1f);
                        view.Say(a, Pick(a.kind == Kind.Boss ? BossSays : a.kind == Kind.Chair ? ChairSays : a.kind == Kind.Tray ? TraySays : a.kind == Kind.Trolley ? CartSays : a.kind == Kind.Drunk ? DrunkSays : stage == 6 ? StarSays : HungrySays), 1.1f);
                        if (a.kind == Kind.Chair && !quiet && !taught) { taught = true; banner = 1.9f; bannerText = "椅子レース開催中"; bannerSub = "赤い線のとおりに跳ね返る"; bannerCol = C("ff9a3d"); }
                        break;
                    }
                    sfx.Play("warn", .5f * v); if (a.kind == Kind.Bike) sfx.Play("bell", .6f * v); if (a.kind == Kind.Dog) sfx.Play("bark", .6f * v); if (a.kind == Kind.Big) sfx.Play("stomp", .9f * v);
                    view.Dust(a.p, 5, 2, Color.white);
                    if (Mathf.Abs(a.p.x) < half.x && half.x < 8) view.Say(a, a.kind == Kind.Student ? "遅刻する!" : a.kind == Kind.Bike ? "チリンチリン" : a.kind == Kind.Dog ? "ワン!" : "むんっ");
                    break;
                case Ev.Dash:
                    sfx.Play("dash", .7f * v, a.kind == Kind.Big ? .7f : Random.Range(.9f, 1.15f)); view.Dust(a.p, 7, 3, Color.white, .5f);
                    if (a.link != null) view.Say(a.link, "待ってぇ!", 1.6f); break;
                case Ev.NearMiss:
                    {
                        string[] t = { "ニアミス", "ギリギリ!", "紙一重!!" }; Color[] c = { Color.white, Yellow, Cyan };
                        var p = sim.player.p + new Vector2(0, 2.0f); view.PopText(t[e.tier], p, .62f + .2f * e.tier, c[e.tier], .85f, Random.Range(-7f, 7f)); view.PopText("+" + e.pts, p + new Vector2(0, -.68f), .5f, c[e.tier], .8f);
                        view.Ring(sim.player.p + Vector2.up * .6f, 1.5f + e.tier * .5f, c[e.tier], .3f); var d = a.v.normalized;
                        view.Flash("slash", e.pos + Vector2.up * .6f, 1.1f + e.tier * .35f, Color.white, .2f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 1.2f);
                        for (int i = 0; i <= e.tier; i++) view.AddGhost(sim.player);
                        int[] sc = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 }; float pt = Mathf.Pow(2, sc[Mathf.Min(e.n - 1, 10)] / 12f);
                        sfx.Play("near", .75f * v, pt); if (e.tier == 2) sfx.Play("paper", .7f * v);
                        if (!quiet) { slow = e.tier == 2 ? .16f : e.tier == 1 ? .07f : 0; slowScale = e.tier == 2 ? .16f : .35f; punch = Mathf.Max(punch, .3f + .35f * e.tier); hudPop = 1; }
                        sim.player.squash = .35f; view.smug = .5f; break;
                    }
                case Ev.Stumble: sfx.Play("slip", .5f * v, Random.Range(.9f, 1.1f)); if (!a.Prop) view.Say(a, Pick(Trips), .9f, .4f); break;
                case Ev.Slip: if (a.Prop) break; sfx.Play("slip", .45f * v, 1.25f); sfx.Play("cry" + Random.Range(0, 4), .45f * v, Random.Range(.9f, 1.2f), .09f); view.Dust(a.p, 3, 1.5f, Color.white); break;
                case Ev.Impact:
                    {
                        bool mine = e.chain.byPlayer; float k = mine ? 1 : .45f; var p = e.pos + Vector2.up * .6f;
                        if (Mathf.Abs(p.x - camPos.x) > half.x + 1 || Mathf.Abs(p.y - camPos.y) > half.y + 1) k *= .3f;
                        sfx.Play("bonk" + Random.Range(0, 4), .75f * k * v, mine ? 1 + Mathf.Min(e.n, 14) * .05f : .9f); if (!a.Prop) sfx.Play("cry" + Random.Range(0, 4), .55f * k * v, Random.Range(.85f, 1.3f), .07f);
                        view.Flash("burst", p, mine ? .75f : .5f, mine ? Yellow : Color.white, .13f, Random.Range(0, 60), .5f); view.Bits("star", p, .3f, mine ? 4 : 2, 4, Color.white, .3f);
                        if (mine)
                        {
                            view.PopText(e.n + "", p + new Vector2(0, .9f), .6f + Mathf.Min(e.n, 12) * .05f, Yellow, .55f, Random.Range(-15, 15));
                            if (!quiet) { shake = Mathf.Max(shake, .10f + .012f * Mathf.Min(e.n, 12)); if (slow <= 0) { slow = .025f; slowScale = .1f; } hudPop = 1; }
                        }
                        if (!a.Prop && Random.value < .35f) view.Say(a, Pick(Cries)); break;
                    }
                case Ev.Burst: sfx.Play("burst", .9f * v); view.Bits(stage == 4 ? "can" : "orange", a.p, .6f, 7, 6, Color.white, .6f); view.PopText(stage == 4 ? "缶が!!" : "みかんが!!", a.p + Vector2.up * 1.6f, .7f, C("ffb347"), 1f, -6); break;
                case Ev.Land: if (a.kind != Kind.Player) view.Dust(a.p, 3, 1.4f, Color.white, .3f); else { sfx.Play("boing", .7f * v); view.Dust(a.p, 6, 2.5f, Color.white); } break;
                case Ev.ChainEnd:
                    if (quiet) break;
                    if (e.n >= 5) { banner = 1.5f; bannerText = e.n + "連鎖!"; bannerSub = e.n >= 16 ? "歴史に残る日" : e.n >= 11 ? "もはや災害" : e.n >= 8 ? "大惨事" : "玉突き事故"; bannerCol = e.n >= 11 ? Red : Yellow; sfx.Play("fan", .6f, e.n >= 11 ? 1.2f : 1); }
                    break;
                case Ev.PlayerHit:
                    sfx.Play("slam", v); sfx.Play("cry2", .9f * v, 1.15f); view.Flash("burst", e.pos + Vector2.up * .7f, 1.5f, Color.white, .18f, 20, .6f); view.Flash("burst", e.pos + Vector2.up * .7f, 1.1f, Red, .2f, 50, .5f);
                    view.Bits("star", e.pos, .5f, 9, 6, Color.white, .5f); view.PopText(Pick(new[] { "ぐえっ", "無事じゃない!", "なぜ私が", "ぶべらっ" }), e.pos + Vector2.up * 2.2f, .85f, Red, 1.1f, 8);
                    if (!quiet) { slow = .13f; slowScale = .06f; shake = .5f; sfx.duck = .6f; } break;
                case Ev.PlayerUp: view.Say(a, Pick(new[] { "無事です", "大丈夫です", "まだいける" }), .9f); break;
                case Ev.FinaleSign: sfx.Play("piyo", v); sfx.Play("crowd", .8f * v, 1, .2f); if (!quiet) { banner = 1.9f; bannerText = new[] { "信号が青に!", "非常事態です", "昼休みまで、あと少し", "プリンが残り1個", "閉店のお知らせ", "台風、上陸", "ピンポーン" }[stage]; bannerSub = new[] { "全員、急いでいる", "運転士も急いでいる", "上司が仕事を押し付けに来る", "全員、あなたの足元へ走る", "あなたがさらに半額", "傘はもう凶器です", "今日会った人が次々と来る" }[stage]; bannerCol = C("3fd08a"); } break;
                case Ev.Wave: sfx.Play("crowd", v, 1.15f, .2f); sfx.Play("yell", .6f * v, Random.Range(.9f, 1.1f), .3f); break;
            }
        }

        void Finish()
        {
            mode = Mode.Finish; modeT = 0; sfx.Play("chime", .9f); newBest = (sim.score > Info.Best || !Info.Played) && bot < 0;
            if (newBest) Info.Best = sim.score;
            rank = Info.Rank(sim.score); diary = Info.Diary(sim);
        }

        // ==== カメラ ====
        static readonly float[] Span = { 16.2f, 14.3f, 14.3f, 16.2f, 16.2f, 16.2f, 13.4f }; // 縦画面で映す横幅
        void Layout()
        {
            float asp = Mathf.Max(.3f, Screen.width / (float)Mathf.Max(1, Screen.height));
            float h = Mathf.Max(13.4f, 13.3f / asp); half = new Vector2(h * asp, h) / 2;
            // 縦画面では、画面の外で構える走者(±7.3)や車両の端まで映るように世界だけ引く
            zoom = mode == Mode.Title ? 1 : Mathf.Max(1, Span[stage] / asp / h); view2 = half * zoom; h *= zoom;
            float spare = h - 12.4f; // 縦長なら上にHUD、下に親指の場所を空ける
            float top = asp > 1.42f ? .75f : Mathf.Clamp(spare * .36f, 2.2f, 4.6f * zoom) + SafeTop() * zoom;
            camPos = new Vector2(0, Sim.HY + 1.2f + top - view2.y);
        }

        void Render(float dt)
        {
            var sh = new Vector2(Mathf.PerlinNoise(view.clock * 31, 0) - .5f, Mathf.PerlinNoise(0, view.clock * 31) - .5f) * shake * 1.1f;
            float z = 1 - punch * .035f; cam.orthographicSize = view2.y * z;
            var c = camPos + sh; if (sim != null) c += (sim.player.p - camPos) * (1 - z) * .6f;
            cam.transform.position = new Vector3(c.x, c.y, -10);
            if (stage == 1) view.Outside(back, sim); buttons.Clear();
            var b = world; b.Begin(); view.World(b, sim, view2, camPos);
            // HUDは揺らさない
            hud = M2.T(c.x - 0, c.y); k = z * zoom;
            if (mode == Mode.Title) DrawTitle(b); else if (mode == Mode.Result) DrawResult(b); else if (mode == Mode.Summary) DrawSummary(b); else DrawPlay(b);
            float mx = X(half.x - .85f - SafeX(3)), my = Y(half.y - .85f - SafeTop()); b.D("dot", mx, my, 1.15f * k, 1.15f * k, A(Ink, .75f)); b.D(sfx.muted ? "spkOff" : "spkOn", mx, my, .85f * k, .85f * k, Color.white);
            if (mode == Mode.Play && !paused)
            {
                float px = half.x - 2.25f - SafeX(3), py = half.y - .85f - SafeTop(); b.D("dot", X(px), Y(py), 1.15f * k, 1.15f * k, A(Ink, .75f)); b.D("pause", X(px), Y(py), 1.1f * k, 1.1f * k, Color.white);
                buttons.Add((new Rect(px - .7f, py - .85f, 1.4f, 1.7f), PauseId));
            }
            if (paused)
            {
                b.Rect(X(0), Y(0), half.x * 2.2f * k, half.y * 2.2f * k, A(Ink, .72f)); T(b, "ひとやすみ", 0, 3.6f, 1.5f, Color.white);
                Button(b, 0, 1.2f, 7.4f, 1.7f, "つづける", Touch ? "" : "スペース", Yellow, ResumeId, .8f);
                Button(b, 0, -.95f, 7.4f, 1.5f, "最初からもう一度", Touch ? "" : "R", C("e9dcc6"), stage, .62f);
                Button(b, 0, -2.9f, 7.4f, 1.5f, "タイトルへ", Touch ? "" : "T", C("e9dcc6"), TitleId, .62f);
                QualityButton(b, -5.0f, 5.6f, 1.3f, .56f);
            }
            if (showFps) T(b, Mathf.RoundToInt(fps) + " / " + b.Quads, 0, half.y - .4f, .4f, Color.white);
            gl.Flush(); b.End();
        }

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
                float life = banner, inn = Mathf.Clamp01((1.9f - life) * 9), al = Mathf.Clamp01(life * 5), by = FieldY() + (Wide ? 6.15f : -7.0f) / zoom, s1 = .82f, s2 = .5f;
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
                Button(b, x0 + w1 + g + w2 / 2, y, w2, 1.35f, "もう一度", Touch ? "" : "R", C("e9dcc6"), stage, .54f * sc);
                Button(b, x0 + w1 + w2 + g * 2 + w3 / 2, y, w3 * p, 1.35f * p, Next == SummaryId ? "一日のまとめへ" : "次は、" + StageInfo.All[Next].name, Touch ? "" : "スペース", Yellow, Next, .56f * sc);
            }
        }
    }
}
