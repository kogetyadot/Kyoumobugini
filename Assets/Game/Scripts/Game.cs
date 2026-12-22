using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Bujini
{
    /// <summary>進行・入力・カメラ・HUD。ルールは Sim、絵は View が受け持つ。</summary>
    public partial class Game : MonoBehaviour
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

        Camera cam; Batch world, city, back; Stage stage; StageInfo Info => StageInfo.All[(int)stage];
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
            gl.Warm("画質軽い標準きれいひとやすみつづけるもう一度最初からやりすタイトルへ次は満員電車きょうの日記晴れときどき急停車揺れますつかまる所は、ない急ブレーキ!全員滑る急発進!全員戻ってくるまもなく無事ヶ丘停車の揺れに注意発車しますまた揺れますカーブです体幹が試されるドアが開きます閉まります駆け込みが来ますかばんは挟まりました非常事態です運転士も急いでいる終点!降りた。正確には押し出された。赤い人が、滑ってくる。転職するなら今日その椅子空きません急停車寝過ごし一日の合計自スト更新き込み0123456789,.+-×!?%:/ 今日も無事に。朝の通勤スコア最高連鎖紙一重ギリギリニアミス止まれ通学路不動産喫茶どっかーんえっあわぁすみせ遅刻する待ってワンきほぼ大変では信号が青になりした引つけかタプクースで出矢印画面をラグ");
            var mat = new Material(Resources.Load<Shader>("Bujini")); mat.SetTexture("_MainTex", at.tex); mat.SetTexture("_GlyphTex", gl.tex);
            back = new Batch(at, gl, mat, "Back", -1); city = new Batch(at, gl, mat, "City", 0); world = new Batch(at, gl, mat, "World", 1);
            view = new View();
            sfx = new Sfx(gameObject);
            var url = Application.absoluteURL ?? ""; int k = url.IndexOf("bot="); if (k >= 0 && k + 4 < url.Length) bot = url[k + 4] - '0'; showFps = url.Contains("fps");
            seed = System.Environment.TickCount & 0xffff;
            LoadQuality(); Title(); BujiniReady();
        }

        void Title() { mode = Mode.Title; modeT = 0; SetStage(0); NewSim(); }
        void SetStage(int i)
        {
            stage = (Stage)i;
            switch (stage)
            {
                case Stage.Commute: view.City(city); break;
                case Stage.Train: view.Car(city); return; // 車窓の外(back)は走行に合わせて毎フレーム描く
                case Stage.Office: view.Office(city); break;
                case Stage.Lunch: view.Lunch(city); break;
                case Stage.Market: view.Market(city); break;
                case Stage.Storm: view.Street(city); break;
                case Stage.Home: view.Home(city); break;
            }
            back.Begin(); back.End();
        }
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
        int Next => (int)stage + 1 < StageInfo.All.Length ? (int)stage + 1 : SummaryId;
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
                int hit = Pressed(); var kb = Keyboard.current; if (kb != null) { if (kb.rKey.wasPressedThisFrame) hit = (int)stage; if (kb.tKey.wasPressedThisFrame) hit = TitleId; } if (pressed) hit = ResumeId;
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
                int hit = Pressed(); var kb = Keyboard.current; if (kb != null && kb.rKey.wasPressedThisFrame) hit = (int)stage; if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.tKey.wasPressedThisFrame)) hit = TitleId; if (pressed) hit = Next;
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
            sfx.Rail(stage == Stage.Train && (mode == Mode.Play || mode == Mode.Ready) ? sim.trainV : 0, real);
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

        void Finish()
        {
            mode = Mode.Finish; modeT = 0; sfx.Play("chime", .9f); newBest = (sim.score > Info.Best || !Info.Played) && bot < 0;
            if (newBest) Info.Best = sim.score;
            rank = Info.Rank(sim.score); diary = Info.Diary(sim);
        }

        // ==== カメラ ====
        void Layout()
        {
            float asp = Mathf.Max(.3f, Screen.width / (float)Mathf.Max(1, Screen.height));
            float h = Mathf.Max(13.4f, 13.3f / asp); half = new Vector2(h * asp, h) / 2;
            // 縦画面では、画面の外で構える走者(±7.3)や車両の端まで映るように世界だけ引く
            zoom = mode == Mode.Title ? 1 : Mathf.Max(1, Info.span / asp / h); view2 = half * zoom; h *= zoom;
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
            if (stage == Stage.Train) view.Outside(back, sim); buttons.Clear();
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
                Button(b, 0, -.95f, 7.4f, 1.5f, "最初からもう一度", Touch ? "" : "R", C("e9dcc6"), (int)stage, .62f);
                Button(b, 0, -2.9f, 7.4f, 1.5f, "タイトルへ", Touch ? "" : "T", C("e9dcc6"), TitleId, .62f);
                QualityButton(b, -5.0f, 5.6f, 1.3f, .56f);
            }
            if (showFps) T(b, Mathf.RoundToInt(fps) + " / " + b.Quads, 0, half.y - .4f, .4f, Color.white);
            gl.Flush(); b.End();
        }
    }
}
