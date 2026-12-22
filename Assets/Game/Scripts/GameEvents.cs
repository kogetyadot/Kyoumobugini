using UnityEngine;

namespace Bujini
{
    /// <summary>Sim の出来事を、音・文字・画面の揺れに変える。</summary>
    public partial class Game
    {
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
                    if (a.kind == Kind.Boss || a.kind == Kind.Chair || a.kind == Kind.Tray || stage >= Stage.Office)
                    {
                        if (e.n == 1) { sfx.Play("dash", .35f * v, 1.3f); break; } // 風で飛ぶ物は静かに知らせる
                        if (a.kind == Kind.Cat) { sfx.Play("meow", .8f * v, Random.Range(.9f, 1.2f)); view.Say(a, "にゃっ", .8f); break; }
                        if (a.kind == Kind.Bike) sfx.Play("bell", .6f * v);
                        sfx.Play("warn", .45f * v); sfx.Play(a.kind == Kind.Chair ? "roll" : "huh", .6f * v, a.kind == Kind.Boss ? .7f : 1.1f);
                        view.Say(a, Pick(a.kind == Kind.Boss ? BossSays : a.kind == Kind.Chair ? ChairSays : a.kind == Kind.Tray ? TraySays : a.kind == Kind.Trolley ? CartSays : a.kind == Kind.Drunk ? DrunkSays : stage == Stage.Home ? StarSays : HungrySays), 1.1f);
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
                case Ev.Burst: sfx.Play("burst", .9f * v); view.Bits(stage == Stage.Market ? "can" : "orange", a.p, .6f, 7, 6, Color.white, .6f); view.PopText(stage == Stage.Market ? "缶が!!" : "みかんが!!", a.p + Vector2.up * 1.6f, .7f, C("ffb347"), 1f, -6); break;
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
                case Ev.FinaleSign: sfx.Play("piyo", v); sfx.Play("crowd", .8f * v, 1, .2f); if (!quiet) { banner = 1.9f; bannerText = Info.finaleTitle; bannerSub = Info.finaleSub; bannerCol = C("3fd08a"); } break;
                case Ev.Wave: sfx.Play("crowd", v, 1.15f, .2f); sfx.Play("yell", .6f * v, Random.Range(.9f, 1.1f), .3f); break;
            }
        }
    }
}
